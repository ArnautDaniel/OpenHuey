/* PNGs decoded, the last ones kept: decoding is most of what a room's loading takes (an HD texture
 * pack's are 16 times the original's pixels), and the same pictures are asked for each time a room
 * is entered. Known by their files' bytes, so a mod turned on or off, or a file changed, is simply
 * another picture. From any thread. */
#ifndef PICTURES_H
#define PICTURES_H

#include <stddef.h>
#include <stdint.h>

/* the PNG as RGBA8 at its own size, malloc'd (free it); NULL if it isn't one */
uint8_t *pictures_decode(const uint8_t *png, size_t size, int *w, int *h);
/* ... decoded now for later (platform/readahead.h), or used again so it isn't the next dropped */
void pictures_ahead(const uint8_t *png, size_t size);

/* the most bytes kept, over which the longest unused go (at first: a 16th of the computer's memory,
 * at most 1 GB); 0 keeps none. And how much is kept now */
void pictures_limit(size_t bytes);
size_t pictures_kept(void);

#endif
