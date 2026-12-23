/* The pictures kept decoded (src/data/pictures.h): the same pixels from the store as decoded, the
 * caller's copy its own, the longest unused dropped at the limit, and threads at once. */
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include <SDL3/SDL.h>

#include "../src/data/pictures.h"
#include "../src/third_party/stb_image_write.h"

#define N 8
#define SIDE 32
#define BYTES (SIDE * SIDE * 4)

static uint8_t *sPng[N], sPixels[N][BYTES];
static int sSize[N], sFailed;

static void check(int ok, const char *what) {
    if (!ok) {
        fprintf(stderr, "pictures-check: %s\n", what);
        sFailed = 1;
    }
}

static void written(void *user, void *data, int n) {
    int i = *(int *)user;

    sPng[i] = realloc(sPng[i], (size_t)(sSize[i] + n));
    memcpy(sPng[i] + sSize[i], data, (size_t)n);
    sSize[i] += n;
}

static int same(int i, int spoil) {
    int w = 0, h = 0, ok;
    uint8_t *px = pictures_decode(sPng[i], (size_t)sSize[i], &w, &h);

    ok = px != NULL && w == SIDE && h == SIDE && memcmp(px, sPixels[i], BYTES) == 0;
    if (px != NULL && spoil) {
        memset(px, 0, BYTES);
    }
    free(px);
    return ok;
}

static int SDLCALL many(void *unused) {
    int i, ok = 1;

    (void)unused;
    for (i = 0; i < 400; i++) {
        if (i % 3 == 0) {
            pictures_ahead(sPng[i * 5 % N], (size_t)sSize[i * 5 % N]);
        }
        ok = same(i * 7 % N, 1) && ok;
    }
    return ok;
}

int main(void) {
    static const uint8_t junk[] = "not a picture";
    SDL_Thread *t[4];
    int i, k, w, h, ok;

    for (i = 0; i < N; i++) {
        for (k = 0; k < BYTES; k++) {
            sPixels[i][k] = (uint8_t)(k * (i + 3) + (k >> 7) * 11);
        }
        stbi_write_png_to_func(written, &i, SIDE, SIDE, 4, sPixels[i], SIDE * 4);
    }
    pictures_limit(3 * BYTES);
    check(same(0, 1) && same(0, 1), "a picture asked for again isn't the same (or the caller's copy is the store's)");
    check(pictures_kept() == BYTES, "one picture isn't kept once");
    for (i = 1; i < N; i++) {
        pictures_ahead(sPng[i], (size_t)sSize[i]);
        check(pictures_kept() <= 3 * BYTES, "more kept than the limit");
    }
    check(pictures_kept() == 3 * BYTES, "the limit isn't used");
    for (i = 0; i < N; i++) {
        check(same(i, 0), "a picture dropped or kept isn't the same");
    }
    check(pictures_decode(junk, sizeof(junk), &w, &h) == NULL, "junk decoded");
    pictures_ahead(junk, sizeof(junk));
    for (i = 0; i < 4; i++) {
        t[i] = SDL_CreateThread(many, "pictures", NULL);
    }
    for (i = 0; i < 4; i++) {
        ok = 0;
        SDL_WaitThread(t[i], &ok);
        check(ok, "threads at once: a wrong picture");
    }
    check(pictures_kept() <= 3 * BYTES, "threads at once: more kept than the limit");
    pictures_limit(0);
    check(pictures_kept() == 0 && same(2, 0) && pictures_kept() == 0, "with no limit left, something is kept");
    if (!sFailed) {
        printf("pictures-check: ok\n");
    }
    return sFailed;
}
