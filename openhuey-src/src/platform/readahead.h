/* The data's files read ahead of time, on a thread of their own: a file read once is in the
 * system's cache (and past its virus scanner), so the game's own read of it - in the middle of a
 * frame - is quick. The bytes are thrown away, but for the pictures': those are kept decoded
 * (data/pictures.h). Nothing changes but the time the game's loading takes.
 * A library's or a data folder's files, and the mods' folders' over them (an HD texture pack's are
 * far bigger); a disc image's and a zipped mod's are read as before. */
#ifndef READAHEAD_H
#define READAHEAD_H

/* the file `path` of the data ("ST_020/ST_021.PAC"), or every file in it if it is a folder; what
 * isn't there is passed over, and what was asked for lately isn't read again (a room's folder and
 * a .texbank are: their pictures may have been dropped) */
void readahead(const char *path);
void readahead_room(int room);   /* a room's: its PAC, its .room folder, its sounds */

#endif
