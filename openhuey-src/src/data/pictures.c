/* PNGs decoded, the last ones kept: see pictures.h. */
#include "pictures.h"

#include <stdlib.h>
#include <string.h>

#include <SDL3/SDL.h>

#include "../third_party/stb_image.h"

#define KEPT 4096                       /* the most pictures, whatever their size (more: not kept) */
#define MOST ((size_t)1 << 30)

typedef struct Picture {
    uint64_t hash;                      /* of the file's bytes, with `size` */
    size_t size;
    uint8_t *rgba;                      /* (NULL: a free place) */
    int w, h;
    int users;                          /* being copied from: not to be dropped */
    uint64_t used;                      /* when last, by P.clock */
} Picture;

static struct {
    SDL_InitState init;
    SDL_Mutex *lock;
    size_t limit, kept;
    uint64_t clock;
    Picture pictures[KEPT];
} P;

static int start(void) {
    if (SDL_ShouldInit(&P.init)) {
        P.lock = SDL_CreateMutex();
        P.limit = (size_t)SDL_GetSystemRAM() / 16 << 20;
        P.limit = P.limit > MOST ? MOST : P.limit;
        SDL_SetInitialized(&P.init, true);
    }
    return P.lock != NULL;
}

static size_t bytes(const Picture *p) { return (size_t)p->w * p->h * 4; }

static uint64_t hash_of(const uint8_t *data, size_t size) {   /* 8 bytes at a time */
    uint64_t h = size * 0x9E3779B97F4A7C15u, v;
    size_t i;

    for (i = 0; i + 8 <= size; i += 8) {
        memcpy(&v, data + i, 8);
        h = (h ^ v) * 0x9E3779B97F4A7C15u;
        h ^= h >> 32;
    }
    for (; i < size; i++) {
        h = (h ^ data[i]) * 0x100000001B3u;
    }
    return h ^ h >> 29;
}

/* ---- with the lock held ---- */

static Picture *find(uint64_t hash, size_t size) {
    int i;

    for (i = 0; i < KEPT; i++) {
        Picture *p = &P.pictures[i];

        if (p->rgba != NULL && p->hash == hash && p->size == size) {
            p->used = ++P.clock;
            return p;
        }
    }
    return NULL;
}

static void drop(Picture *p) {
    P.kept -= bytes(p);
    free(p->rgba);
    p->rgba = NULL;
}

/* the longest unused dropped until `more` bytes fit under the limit: 0 if they can't */
static int make_room(size_t more) {
    while (P.kept + more > P.limit) {
        Picture *old = NULL;
        int i;

        for (i = 0; i < KEPT; i++) {
            Picture *p = &P.pictures[i];

            if (p->rgba != NULL && p->users == 0 && (old == NULL || p->used < old->used)) {
                old = p;
            }
        }
        if (old == NULL) {
            return 0;
        }
        drop(old);
    }
    return 1;
}

static Picture *place(size_t more) {   /* a free place for a picture of `more` bytes, NULL if there is none */
    int i;

    if (more > P.limit || !make_room(more)) {
        return NULL;
    }
    for (i = 0; i < KEPT && P.pictures[i].rgba != NULL; i++) {
    }
    return i < KEPT ? &P.pictures[i] : NULL;
}

/* ---- */

/* the picture, `users` one more; or NULL with it decoded in `rgba` (the caller's: not kept) */
static Picture *get(const uint8_t *png, size_t size, uint8_t **rgba, int *w, int *h) {
    uint64_t hash = hash_of(png, size);
    Picture *p;
    int ch;

    *rgba = NULL;
    SDL_LockMutex(P.lock);
    p = find(hash, size);
    if (p == NULL) {
        SDL_UnlockMutex(P.lock);
        *rgba = stbi_load_from_memory(png, (int)size, w, h, &ch, 4);
        if (*rgba == NULL) {
            return NULL;
        }
        SDL_LockMutex(P.lock);
        p = find(hash, size);   /* (another thread's meanwhile) */
        if (p != NULL) {
            stbi_image_free(*rgba);
            *rgba = NULL;
        } else if ((p = place((size_t)*w * *h * 4)) != NULL) {
            *p = (Picture){hash, size, *rgba, *w, *h, 0, ++P.clock};
            P.kept += bytes(p);
            *rgba = NULL;
        }
    }
    if (p != NULL) {
        p->users++;
    }
    SDL_UnlockMutex(P.lock);
    return p;
}

static void done(Picture *p) {
    SDL_LockMutex(P.lock);
    p->users--;
    SDL_UnlockMutex(P.lock);
}

uint8_t *pictures_decode(const uint8_t *png, size_t size, int *w, int *h) {
    uint8_t *rgba;
    Picture *p;
    int ch;

    if (!start()) {
        return stbi_load_from_memory(png, (int)size, w, h, &ch, 4);
    }
    if ((p = get(png, size, &rgba, w, h)) == NULL) {
        return rgba;
    }
    *w = p->w;
    *h = p->h;
    if ((rgba = malloc(bytes(p))) != NULL) {
        memcpy(rgba, p->rgba, bytes(p));
    }
    done(p);
    return rgba;
}

void pictures_ahead(const uint8_t *png, size_t size) {
    uint8_t *rgba;
    Picture *p;
    int w, h;

    if (!start()) {
        return;
    }
    if ((p = get(png, size, &rgba, &w, &h)) != NULL) {
        done(p);
    } else {
        stbi_image_free(rgba);
    }
}

void pictures_limit(size_t limit) {
    if (start()) {
        SDL_LockMutex(P.lock);
        P.limit = limit;
        make_room(0);
        SDL_UnlockMutex(P.lock);
    }
}

size_t pictures_kept(void) {
    size_t n = 0;

    if (start()) {
        SDL_LockMutex(P.lock);
        n = P.kept;
        SDL_UnlockMutex(P.lock);
    }
    return n;
}
