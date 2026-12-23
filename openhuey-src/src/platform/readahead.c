/* The data's files read ahead: see readahead.h. */
#include "readahead.h"

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include <SDL3/SDL.h>

#include "../core/files.h"
#include "../data/pictures.h"
#include "disc.h"

#define ASKED 256                   /* the paths waiting, and the last ones asked for */
#define PATH_SIZE 1200
#define FILE_MOST (16 * 1024 * 1024)   /* (of a long file, a movie's: its start - it is streamed) */

static struct {
    SDL_Thread *thread;
    SDL_Mutex *lock;
    SDL_Condition *more;
    char asked[ASKED][PATH_SIZE];   /* a ring: [next, end) not read yet, those before it read */
    unsigned next, end;
    SDL_AtomicInt stop;
} A;

static void read_through(const char *path) {
    static char buf[1 << 16];   /* (the thread's alone) */
    FILE *f = fopen(path, "rb");
    size_t total = 0, n;

    if (f == NULL) {
        return;
    }
    setvbuf(f, NULL, _IONBF, 0);
    while (total < FILE_MOST && !SDL_GetAtomicInt(&A.stop) && (n = fread(buf, 1, sizeof(buf), f)) > 0) {
        total += n;
    }
    fclose(f);
}

static void read_picture(const char *path) {   /* a PNG: decoded too, for the room's loading to find */
    size_t size = 0;
    uint8_t *png = SDL_LoadFile(path, &size);

    if (png != NULL && size <= FILE_MOST) {
        pictures_ahead(png, size);
    }
    SDL_free(png);
}

static int ends_with(const char *path, const char *end) {
    size_t n = strlen(path), m = strlen(end);

    return n >= m && SDL_strcasecmp(path + n - m, end) == 0;
}

static void read_path(const char *path, int depth);

static SDL_EnumerationResult SDLCALL each(void *user, const char *dir, const char *name) {
    char path[1300];

    snprintf(path, sizeof(path), "%s%s", dir, name);   /* (dir ends with its separator) */
    read_path(path, *(int *)user);
    return SDL_GetAtomicInt(&A.stop) ? SDL_ENUM_SUCCESS : SDL_ENUM_CONTINUE;
}

static void read_path(const char *path, int depth) {
    SDL_PathInfo info;

    if (!SDL_GetPathInfo(path, &info)) {
        return;
    }
    if (info.type == SDL_PATHTYPE_FILE) {
        if (ends_with(path, ".png")) {
            read_picture(path);
        } else {
            read_through(path);
        }
    } else if (info.type == SDL_PATHTYPE_DIRECTORY && depth > 0) {   /* (a .room's textures.texbank/ is a folder in it) */
        depth--;
        SDL_EnumerateDirectory(path, each, &depth);
    }
}

static int SDLCALL reading(void *unused) {
    char path[1300];

    (void)unused;
    SDL_SetCurrentThreadPriority(SDL_THREAD_PRIORITY_LOW);
    SDL_LockMutex(A.lock);
    while (!SDL_GetAtomicInt(&A.stop)) {
        if (A.next == A.end) {
            SDL_WaitCondition(A.more, A.lock);
            continue;
        }
        snprintf(path, sizeof(path), "%s", A.asked[A.next++ % ASKED]);
        SDL_UnlockMutex(A.lock);
        read_path(path, 3);
        SDL_LockMutex(A.lock);
    }
    SDL_UnlockMutex(A.lock);
    return 0;
}

static void stop(void) {   /* (at the exit: the thread over before what it uses goes) */
    SDL_LockMutex(A.lock);
    SDL_SetAtomicInt(&A.stop, 1);
    SDL_SignalCondition(A.more);
    SDL_UnlockMutex(A.lock);
    SDL_WaitThread(A.thread, NULL);
}

static int start(void) {
    if (A.lock == NULL) {
        A.lock = SDL_CreateMutex();
        A.more = SDL_CreateCondition();
        A.thread = A.lock != NULL && A.more != NULL ? SDL_CreateThread(reading, "read ahead", NULL) : NULL;
        if (A.thread != NULL) {
            atexit(stop);
        }
    }
    return A.thread != NULL;
}

static void ask(const char *path) {
    unsigned i;
    char *c;

    SDL_LockMutex(A.lock);
    i = A.end > ASKED ? A.end - ASKED : 0;
    if (ends_with(path, ".room") || ends_with(path, ".texbank")) {   /* (its pictures may have been dropped since: only if it is waiting already) */
        i = A.next;
    }
    for (; i < A.end && strcmp(A.asked[i % ASKED], path) != 0; i++) {
    }
    if (i == A.end && A.end - A.next < ASKED) {   /* (too many waiting: this one read when it is needed) */
        c = A.asked[A.end++ % ASKED];
        snprintf(c, PATH_SIZE, "%s", path);
        SDL_SignalCondition(A.more);
    }
    SDL_UnlockMutex(A.lock);
}

void readahead(const char *path) {
    char full[PATH_SIZE];
    int i, there;

    if (path[0] == 0 || disc_folder()[0] == 0 || !start()) {
        return;
    }
    for (i = 0; (there = files_layer_path(i, path, full, sizeof(full))) >= 0; i++) {   /* (the mods' of it) */
        if (there) {
            ask(full);
        }
    }
    snprintf(full, sizeof(full), "%s/%s", disc_folder(), path);
    ask(full);
}

void readahead_room(int room) {
    static const char *const parts[] = {"ST_%03X.PAC", "ST_%03X.room", "ST1_%03X.HD", "ST1_%03X.SDT", "ST1_%03X.samples"};
    char path[96];
    size_t i;
    int n;

    if (room < 0) {
        return;
    }
    for (i = 0; i < sizeof(parts) / sizeof(parts[0]); i++) {
        n = snprintf(path, sizeof(path), "ST_%03X/", room & ~7);
        snprintf(path + n, sizeof(path) - (size_t)n, parts[i], room);
        readahead(path);
    }
}
