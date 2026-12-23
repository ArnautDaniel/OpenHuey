#!/usr/bin/env python3
"""A PCSX2 texture-replacement pack (SLUS-21075/replacements/...) into an OpenHuey mod, each
picture put on the very texture it was made for (docs/modding.md: textures).

PCSX2 names a replacement <texture hash>-<palette hash>-<bits>.<ext>: XXH3 of the texture's bytes
as they lie in the PS2's video memory, XXH3 of its palette (32-bit colours), and the GS's TEX0
bits - the pixel format (low 6 bits), the width and height as powers of two (the next 4 bits
each). The disc's texture banks have those bytes and palettes, so the same two hashes are worked
out here for every texture of the disc, and a picture is the texture's with both. No guessing by
what the pictures show: rooms share much of their stone and wood, and a look-alike's pieces came
out as patches of other textures.

A picture whose palette is on the disc but not its texture was made from another disc's (the
USA's words, the European's): left out. Only where the PS2 read more memory than the texture (its
TEX0 bigger, so the hash is of what lay around it too) is the picture compared with the texture,
and used if it is the same all over. A picture with part of it missing (one flat colour where the
texture isn't) is left out too, and any named with --leave.

Every bank that has the texture gets the picture whole, as <bank>.texbank/<i>.png (<i>-<k>.png:
palette picture k); the same one again is a link to the first, where the disk can.

Alpha: PCSX2's pictures keep the PS2's (0..128 opaque), but a pack's editors often saved theirs
0..255 or opaque throughout. Each picture's alpha is compared with the texture's, at both scales:
the nearer is used, and when neither is near, the texture's own, enlarged.

Grain: upscalers take gravel, grass and rough plaster for noise and wipe it off. In the rooms'
textures, where a picture has lost the texture's fine detail, what it lost is put back over it -
as sharp there as the original, no more. The models' are left as the pack has them (a face made
smooth on purpose looks the same to this).

usage: hdpack.py <disc> <library> <pack folder> <mod folder> [--max N] [--leave NAME ...] [--no-grain]
  disc         the disc image (.iso) the library was imported from, or its DATA.CVM
  library      OpenHuey's library (the folder holding data/), its textures converted
  pack folder  the pack's (searched for .dds / .png under it; nothing in it is run)
  mod folder   written: <mod>/mod.fs, <mod>/library/data/... and <mod>/hdpack-report.txt (the
               folder's name is the mod's). Not there yet, or empty
  --max N      the largest a texture is written, a side (default 2048: 8x a 256 texture)
  --leave NAME a picture not to use, by the start of its file's name (one an upscaler spoiled:
               hdpack-report.txt has each texture's); again for each
  --no-grain   the rooms' textures as the pack has them too

Needs Pillow and numpy (pip install pillow numpy). Run it with python3 -I."""
import os
import re
import struct
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from PIL import Image

Image.MAX_IMAGE_PIXELS = None
T8, T4 = 0x13, 0x14          # the banks' pixel formats: 256 and 16 colours
CT16 = 0x02                  # a palette of 16-bit colours (else 32)
PALETTES = 32                # a 16-colour texture's (the GS's CSA)
TILE = 16                    # compared by squares of this many of the original's pixels a side ...
SAME = 25                    # ... none further off than this (mean difference per channel, 0..255)
MISSING = 0.05               # the most of a picture's squares that may be missing

# ---- XXH3, 64 bits, no seed (github.com/Cyan4973/xxHash) - of many inputs of one length at once ----

SECRET = bytes.fromhex(
    'b8fe6c3923a44bbe7c01812cf721ad1cded46de9839097db7240a4a4b7b3671fcb79e64eccc0e578825ad07dccff7221'
    'b8084674f743248ee03590e6813a264c3c2852bb91c300cb88d0658b1b532ea371644897a20df94e3819ef46a9deacd8'
    'a8fa763fe39c343ff9dcbbc7c70b4f1d8a51e04bcdb45931c89f7ec9d9787364eac5ac8334d3ebc3c581a0fffa1363eb'
    '170ddd51b7f0da49d316552629d4689e2b16be587d47a1fc8ff8b8d17ad031ce45cb3a8f95160428afd7fbcabb4b407e')
P32_1, P32_2, P32_3 = 0x9E3779B1, 0x85EBCA77, 0xC2B2AE3D
P64_1, P64_2, P64_3 = 0x9E3779B185EBCA87, 0xC2B2AE3D27D4EB4F, 0x165667B19E3779F9
P64_4, P64_5 = 0x85EBCA77C2B2AE63, 0x27D4EB2F165667C5
M64 = (1 << 64) - 1


def secret64(at, n):
    return struct.unpack_from('<%dQ' % n, SECRET, at)


def fold(a, b):
    p = a * b
    return (p & M64) ^ (p >> 64)


def avalanche(h):
    h &= M64
    h = (h ^ (h >> 37)) * 0x165667919E3779F9 & M64
    return h ^ (h >> 32)


def xxh3_64(b):
    """of 64 bytes (a 16-colour palette)"""
    def mix(at, s):
        lo, hi = struct.unpack_from('<2Q', b, at)
        k0, k1 = secret64(s, 2)
        return fold(lo ^ k0, hi ^ k1)
    return avalanche(64 * P64_1 + mix(16, 32) + mix(32, 48) + mix(0, 0) + mix(48, 16))


def xxh3_long(inputs):
    """of each row of `inputs` (uint8, N x a multiple of 64 bytes, more than 240)"""
    n, size = inputs.shape
    words = np.ascontiguousarray(inputs).view('<u8').reshape(n, size // 64, 8)
    acc = np.tile(np.array([P32_3, P64_1, P64_2, P64_3, P64_4, P32_2, P64_5, P32_1], np.uint64), (n, 1))
    low, by32, by47 = np.uint64(0xFFFFFFFF), np.uint64(32), np.uint64(47)
    swap = [1, 0, 3, 2, 5, 4, 7, 6]

    def stripe(data, at):
        keyed = data ^ np.array(secret64(at, 8), np.uint64)
        np.add(acc, data[:, swap], out=acc)
        np.add(acc, (keyed & low) * (keyed >> by32), out=acc)

    whole = (size - 1) // 1024            # blocks of 16 stripes, the accumulators scrambled after each
    for s in range((size - 1) // 64):
        stripe(words[:, s], (s % 16) * 8)
        if s % 16 == 15 and s // 16 < whole:
            acc[:] = (acc ^ (acc >> by47) ^ np.array(secret64(128, 8), np.uint64)) * np.uint64(P32_1)
    stripe(words[:, -1], 121)
    keys = secret64(11, 8)
    return [avalanche(size * P64_1 + sum(fold(int(a[2 * i]) ^ keys[2 * i], int(a[2 * i + 1]) ^ keys[2 * i + 1])
                                         for i in range(4))) for a in acc]


def hashes(inputs):
    """of a list of bytes, any lengths: 64, or a multiple of 64 over 240"""
    out, by_size = [0] * len(inputs), {}
    for i, b in enumerate(inputs):
        by_size.setdefault(len(b), []).append(i)
    for size, at in by_size.items():
        for k in range(0, len(at), 256):
            some = at[k:k + 256]
            if size == 64:
                got = [xxh3_64(inputs[i]) for i in some]
            else:
                got = xxh3_long(np.frombuffer(b''.join(inputs[i] for i in some), np.uint8).reshape(len(some), size))
            for i, h in zip(some, got):
                out[i] = h
    return out


# ---- a texture as it lies in the PS2's memory: in blocks of 256 bytes, their pixels interleaved ----

def block_t8():
    """where in its block each pixel of 16 x 16 is, 8 bits each"""
    a = np.array([0, 4, 16, 20, 32, 36, 48, 52, 2, 6, 18, 22, 34, 38, 50, 54])
    b = np.concatenate([a[4:8], a[:4], a[12:], a[8:12]])
    c = np.stack([a, a + 8, b + 1, b + 9])
    d = np.stack([b, b + 8, a + 1, a + 9]) + 64
    return np.concatenate([c, d, c + 128, d + 128]).ravel()


def block_t4():
    """... of 32 x 16, 4 bits each"""
    def row(a):
        return np.concatenate([a, a + 2, a + 4, a + 6])
    a = np.array([0, 8, 32, 40, 64, 72, 96, 104])
    b = np.concatenate([a[4:], a[:4]])
    c = np.stack([row(a), row(a) + 16, row(b) + 1, row(b) + 17])
    d = np.stack([row(b), row(b) + 16, row(a) + 1, row(a) + 17]) + 128
    return np.concatenate([c, d, c + 256, d + 256]).ravel()


IN_BLOCK = {T8: (16, block_t8()), T4: (32, block_t4())}


def in_memory(psm, index):
    """the bytes PCSX2 hashes of a texture's colour numbers (h, w)"""
    h, w = index.shape
    across, order = IN_BLOCK[psm]
    a = index.reshape(h // 16, 16, w // across, across).transpose(0, 2, 1, 3).reshape(-1, 16 * across)
    out = np.empty_like(a)
    out[:, order] = a
    if psm == T4:
        out = out[:, ::2] | out[:, 1::2] << 4
    return out.tobytes()


# ---- the disc ----

SECTOR = 2048
CVM_HEADER = 0x1800          # DATA.CVM: this much, then an ISO 9660 image of the game's folders
ROOM_BANKS = ((9, 'textures'), (11, 'effects'))   # a room's .PAC: its sections that are banks


def iso_files(f, base):
    """(path, where, size) of each file of the ISO 9660 image at `base`"""
    def folder(at, size, path):
        f.seek(at)
        d = f.read(size)
        i = 0
        while i < len(d):
            if d[i] == 0:                 # (no entry crosses a sector)
                i = (i // SECTOR + 1) * SECTOR
                continue
            e = d[i:i + d[i]]
            i += d[i]
            name = e[33:33 + e[32]]
            if name in (b'\0', b'\1'):    # (itself, the one above)
                continue
            name = path + name.decode('latin1').split(';')[0]
            where, size_ = base + struct.unpack_from('<I', e, 2)[0] * SECTOR, struct.unpack_from('<I', e, 10)[0]
            if e[25] & 2:
                yield from folder(where, size_, name + '/')
            else:
                yield name, where, size_
    f.seek(base + 16 * SECTOR)
    head = f.read(SECTOR)
    if head[1:6] != b'CD001':
        sys.exit('the disc is neither a disc image (.iso) nor a DATA.CVM')
    yield from folder(base + struct.unpack_from('<I', head, 158)[0] * SECTOR, struct.unpack_from('<I', head, 166)[0], '')


# a European disc's pictures with words, a language each: their names in the library (src/platform/library.c
# european_name)
EUROPEAN = {'EURO/TITLE_': 'SYSTEM/TITLE', 'EURO/AVOID_': 'SYSTEM/AVOID', 'EURO/SUBSV_': 'SUBSCR/SUBSAVE',
            'EURO/SUB_BK_': 'SUBSCR/SUBBACK', 'SUBSCR/SUBMG_': 'SUBSCR/SUBMG', 'EURO/MSG_B_': 'SUBSCR/MSG_BASE'}
LANGUAGES = {'E': '', 'F': '.fr', 'D': '.de', 'I': '.it', 'S': '.es'}


def library_name(path, european):
    stem = path[:-4]
    if european:
        if stem == 'EURO/GAME_FIX':
            return 'GAME_FIX'
        if stem[:-1] in EUROPEAN and stem[-1] in LANGUAGES:
            return EUROPEAN[stem[:-1]] + LANGUAGES[stem[-1]]
    return stem


def disc_banks(disc):
    """(its folder in the library, less ".texbank"; its bytes) of each texture bank"""
    with open(disc, 'rb') as f:
        base = 0
        if f.read(4) != b'CVMH':
            base = next((at for name, at, _ in iso_files(f, 0) if name.upper() == 'DATA.CVM'), None)
            if base is None:
                sys.exit('%s is not a disc of Haunting Ground (no DATA.CVM)' % disc)
        files = list(iso_files(f, base + CVM_HEADER))
        european = any(name == 'EURO/GAME_FIX.TEX' for name, _, _ in files)
        for name, at, size in files:
            if name.endswith(('.TEX', '.PAC')):
                f.seek(at)
                b = f.read(size)
            if name.endswith('.TEX'):
                yield library_name(name, european), b
            elif name.endswith('.PAC') and size >= 17 * 4:
                starts = struct.unpack_from('<17I', b)
                for section, bank in ROOM_BANKS:
                    s = starts[section]
                    if 0 < s < size:
                        yield '%s.room/%s' % (name[:-4], bank), b[s:min([o for o in starts if o > s] + [size])]


def bank_textures(b):
    """(i, format, w, h, colour numbers (h, w), {palette number: its colours (uint32)}) of each of a
    bank's indexed textures (src/data/tex.h)"""
    n = struct.unpack_from('<I', b)[0] if len(b) >= 16 else 0
    if not 0 < n <= 256 or 16 + 16 * n > len(b):
        return
    for i in range(n):
        psm, cpsm, w, h, image, clut, data = struct.unpack_from('<BB2xHHHHi', b, 16 + 16 * i)
        at = 16 + 16 * i + data
        mid, end = at + image * 16, at + (image + clut) * 16
        if data <= 0 or end > len(b) or psm not in IN_BLOCK or w * h == 0 or w % 32 or h % 16:
            continue
        index = np.frombuffer(b[at:mid], np.uint8)
        if psm == T4:
            index = np.stack([index & 15, index >> 4], 1).ravel()
        if len(index) < w * h:
            continue
        colours = np.frombuffer(b[mid:end], '<u2' if cpsm == CT16 else '<u4').astype(np.uint32)
        if cpsm == CT16:
            c = colours
            colours = (c & 31) << 3 | (c >> 5 & 31) << 11 | (c >> 10 & 31) << 19 | (c >> 15) << 31
        yield i, psm, w, h, index[:w * h].reshape(h, w), dict(palettes(psm, colours))


def palettes(psm, colours):
    if psm == T8:
        k = np.arange(256)
        k = k & ~0x18 | (k & 8) << 1 | (k & 16) >> 1          # (stored in the GS's CSM1 order)
        if len(colours) >= 256:
            yield 0, colours[k]
        return
    k = np.arange(16)
    for csa in range(PALETTES):
        at = (k & 7) + (csa & 1) * 8 + ((k >> 3) + (csa >> 1) * 2) * 16   # an 8 x 2 block of a 16-wide image ...
        if at.max() >= len(colours):
            at = k + csa * 16                                              # ... or stored on their own
        if at.max() < len(colours):
            yield csa, colours[at]


# ---- the pack ----

NAME = re.compile(r'^([0-9a-f]{1,16})-([0-9a-f]{1,16})-([0-9a-f]{8})(?:\.[a-z]+)*\.(dds|png)$', re.I)


def pack_pictures(pack):
    """[(path, texture hash, palette hash, format, w, h)]; and the names that can't be a bank's
    texture's (no palette: a picture of the screen, a movie's)"""
    out, others = [], []
    for top, dirs, files in os.walk(pack):
        dirs.sort()
        for f in sorted(files):
            m = NAME.match(f)
            if m:
                b = int(m.group(3), 16)
                out.append((os.path.join(top, f), int(m.group(1), 16), int(m.group(2), 16),
                            b & 0x3F, 1 << (b >> 6 & 0xF), 1 << (b >> 10 & 0xF)))
            elif f.lower().endswith(('.dds', '.png')):
                others.append(os.path.join(top, f))
    return out, others


# ---- which picture is which texture's ----

def library_images(lib, bank):
    """{(texture, palette number): its PNG's name} by a library bank's bank.txt; None if there is none"""
    path = os.path.join(lib, 'data', bank + '.texbank', 'bank.txt')
    if not os.path.exists(path):
        return None
    images, maps = {}, {}
    for line in open(path):
        f = line.split()
        if f[0] == 'texture':
            images[int(f[1])] = int(f[5])
        elif f[0] == 'palettes':
            maps[int(f[1])] = [int(k) for k in f[2:]]
    out = {}
    for i, n in images.items():
        for csa in range(PALETTES):
            k = maps[i][csa] if i in maps else 0
            if k < n:
                out[i, csa] = '%d.png' % i if k == 0 else '%d-%d.png' % (i, k)
    return out


def find(disc, lib, pictures):
    """{(bank, PNG name): (picture, w, h, sure)} - sure, both hashes the texture's - how many banks the
    library has not converted, and the pictures of a texture that has another (the same dumped twice)"""
    by_palette = {}
    for p, (_, _, palette, *_rest) in enumerate(pictures):
        by_palette.setdefault(palette, []).append(p)
    found, unconverted, spare = {}, 0, set()
    waiting = []          # (hashed many at once)

    def settle():
        nonlocal waiting
        owners = [(w, csa) for w in waiting for csa in w[-1]]
        keys = hashes([w[-1][csa].astype('<u4').tobytes() for w, csa in owners])
        wanted = {}
        for (w, csa), key in zip(owners, keys):
            if key in by_palette:
                wanted.setdefault(id(w), (w, []))[1].append((csa, by_palette[key]))
        wanted = list(wanted.values())
        blocks = hashes([in_memory(w[2], w[5]) for w, _ in wanted])
        rows = hashes([w[5].tobytes() for w, _ in wanted])       # (a T8H texture is hashed by its rows)
        for (w, picks), block, row in zip(wanted, blocks, rows):
            bank, i, _psm, tw, th, _index, images, _pals = w
            for csa, ps in picks:
                name = images.get((i, csa))
                if name is None:
                    continue
                for p in ps:
                    _, texture, _, _, pw, ph = pictures[p]
                    sure = (pw, ph) == (tw, th) and texture in (block, row)
                    if not sure and ((pw, ph) == (tw, th) or pw < tw or ph < th):
                        continue
                    had = found.get((bank, name))
                    if had is None or sure and not had[3]:
                        found[bank, name] = (p, tw, th, sure)
                    spare.add(p)
        waiting = []

    for bank, b in disc_banks(disc):
        images = library_images(lib, bank)
        if images is None:
            unconverted += 1
            continue
        for i, psm, w, h, index, pals in bank_textures(b):
            waiting.append((bank, i, psm, w, h, index, images, pals))
        if len(waiting) >= 256:
            settle()
    settle()
    return found, unconverted, spare


# ---- the mod's files ----

def alpha_for(hd, original):
    """the HD picture's alpha in OpenHuey's 0..255 (doubled or not), or None: use the original's"""
    o = np.asarray(original.getchannel('A'), dtype=np.float32)
    a = hd.getchannel('A')
    s = np.asarray(a.resize(original.size, Image.BOX), dtype=np.float32)
    as_is = np.abs(s - o).mean()
    doubled = np.abs(np.minimum(s * 255 / 128, 255) - o).mean()
    if min(as_is, doubled) > 16:
        return None
    return a if as_is <= doubled else a.point(lambda x: min(255, x * 255 // 128))


def difference(hd, original):
    """each square's mean difference, at the original's size"""
    w, h = original.size
    a = np.asarray(original.convert('RGB'), np.int16)
    b = np.asarray(hd.convert('RGB').resize((w, h), Image.BOX), np.int16)
    return np.abs(a - b).mean(axis=2).reshape(h // TILE, TILE, w // TILE, TILE).mean(axis=(1, 3))


def missing(hd, original):
    """the share of its squares that are one flat colour far from the texture's, which isn't flat there (a
    picture that failed, whole or in part, as the pack was made)"""
    w, h = original.size

    def squares(im):
        return np.asarray(im.convert('RGB'), np.float32).reshape(h // TILE, TILE, w // TILE, TILE, 3)
    flat = squares(hd.resize((w, h), Image.BOX)).std(axis=(1, 3)).max(axis=-1) < 1
    detail = squares(original).std(axis=(1, 3)).max(axis=-1) > 4
    return (flat & detail & (difference(hd, original) > SAME)).mean()


def around(a, r):
    """each point's mean over the 2r + 1 squared round it (its edges' own values past them)"""
    for axis in (0, 1):
        n = a.shape[axis]
        sums = np.pad(a, [(r + 1, r) if i == axis else (0, 0) for i in range(a.ndim)], mode='edge').cumsum(axis, dtype=np.float64)
        a = (np.take(sums, range(2 * r + 1, 2 * r + 1 + n), axis) - np.take(sums, range(n), axis)) / (2 * r + 1)
    return a


def with_grain(hd, original):
    """the picture (its RGB) with the texture's fine detail back where it has lost it"""
    def detail(a):                # how much a point's surroundings vary, finely
        return np.sqrt(np.maximum(around((a - around(a, 3)) ** 2, 4).mean(axis=2), 0))
    had = np.asarray(original.convert('RGB'), np.float32)
    has = np.asarray(hd.convert('RGB').resize(original.size, Image.BOX), np.float32)
    of = detail(had)
    kept = detail(has) / np.maximum(of, 1)
    # all of it back where under 0.3 of the detail is kept, none over 0.75, nor where there was none
    back = around(np.clip((0.75 - kept) / 0.45, 0, 1) * (of > 4), 3)
    lost = ((had - has) * back[..., None]).astype(np.float32)
    lost = np.stack([np.asarray(Image.fromarray(lost[..., c]).resize(hd.size, Image.BICUBIC)) for c in range(3)], axis=2)
    return Image.fromarray(np.clip(np.asarray(hd.convert('RGB'), np.float32) + lost + 0.5, 0, 255).astype(np.uint8))


def write_one(job):
    """the picture written for the first of `places`, the others linked: (scale, '') or (0, why not)"""
    lib, mod, (path, pw, ph), biggest, w, h, sure, grain, places = job
    paths = [os.path.join('data', bank + '.texbank', name) for bank, name in places]
    original = Image.open(os.path.join(lib, paths[0])).convert('RGBA')
    try:
        im = Image.open(path).convert('RGBA')
    except Exception as e:
        return 0, 'unreadable: %s' % e
    if (pw, ph) != (w, h):        # (a texture smaller than its TEX0 is at its top left)
        im = im.crop((0, 0, round(im.width * w / pw), round(im.height * h / ph)))
    if missing(im, original) > MISSING:
        return 0, 'part of it missing'
    if not sure and difference(im, original).max() > SAME:
        return 0, "not this disc's"
    scale = max(1, min(im.width // w, im.height // h, biggest // max(w, h)))
    if im.size != (w * scale, h * scale):
        im = im.resize((w * scale, h * scale), Image.LANCZOS)
    alpha = alpha_for(im, original)
    if grain:
        im = with_grain(im, original)
    im.putalpha(alpha if alpha is not None else original.getchannel('A').resize(im.size, Image.LANCZOS))
    out = [os.path.join(mod, 'library', p) for p in paths]
    for p in out:
        os.makedirs(os.path.dirname(p), exist_ok=True)
    im.save(out[0], compress_level=6)
    for p in out[1:]:
        try:
            os.link(out[0], p)
        except OSError:
            im.save(p, compress_level=6)
    return scale, ''


def main(argv):
    args, biggest, leave, grain = [], 2048, [], True
    it = iter(argv)
    for a in it:
        if a == '--max':
            biggest = int(next(it))
        elif a == '--leave':
            leave.append(next(it).lower())
        elif a == '--no-grain':
            grain = False
        else:
            args.append(a)
    if len(args) != 4:
        sys.exit(__doc__)
    disc, lib, pack, mod = args
    if os.path.isdir(mod) and os.listdir(mod):
        sys.exit('%s is there already: move it away, or name another folder' % mod)

    pictures, others = pack_pictures(pack)
    left = [p for p in pictures if os.path.basename(p[0]).lower().startswith(tuple(leave))] if leave else []
    pictures = [p for p in pictures if p not in left]
    print('%d pictures; looking for their textures on the disc ...' % len(pictures), flush=True)
    found, unconverted, spare = find(disc, lib, pictures)
    if not found:
        sys.exit("none of the pack's pictures is of a texture of this disc%s" %
                 (' (the library has no converted textures: import the disc again)' if unconverted else ''))

    # a job a different picture and original (their alpha and size with it): the places it goes to
    groups = {}
    for (bank, name), (p, w, h, sure) in sorted(found.items()):
        groups.setdefault((p, w, h, sure, grain and '.room/' in bank), []).append((bank, name))
    order = list(groups)
    print('writing %d textures ...' % len(found), flush=True)
    os.makedirs(mod, exist_ok=True)
    with ProcessPoolExecutor() as pool:
        results = list(pool.map(write_one, [(lib, mod, (pictures[p][0], pictures[p][4], pictures[p][5]), biggest, *key[1:],
                                             groups[key]) for key in order for p in key[:1]], chunksize=4))
    name = re.sub(r'[^a-z0-9-]+', '-', os.path.basename(os.path.abspath(mod)).lower()).strip('-') or 'hd-textures'
    with open(os.path.join(mod, 'mod.fs'), 'w') as f:
        f.write('\\ an HD texture pack, made by openhuey-src/tools/hdpack.py (hdpack-report.txt: what it matched)\n'
                'mod: %s\nversion: 1 0\nrequires: openhuey 1 0\n' % name)

    lines, used, refused = [], set(), {}
    for key, (scale, why) in zip(order, results):
        if scale:
            used.add(key[0])
            lines += ['  %s/%s  %dx  %s' % (bank, n, scale, os.path.relpath(pictures[key[0]][0], pack)) for bank, n in groups[key]]
        else:
            refused[key[0]] = why
    with open(os.path.join(mod, 'hdpack-report.txt'), 'w') as r:
        r.write('%d textures given %d of the %d pictures\n\ntextures (bank/picture, scale, from):\n' %
                (len(lines), len(used), len(pictures) + len(left) + len(others)))
        r.write('\n'.join(sorted(lines)) + '\n\npictures not used:\n')
        for p, (path, *_rest) in enumerate(pictures):
            if p not in used:
                r.write('  %s  %s\n' % (os.path.relpath(path, pack), 
                                             refused.get(p, 'its texture has another picture' if p in spare else
                                                         "not a texture of this disc's")))
        for path, *_rest in left:
            r.write('  %s  --leave\n' % os.path.relpath(path, pack))
        for path in others:
            r.write('  %s  no palette: not a texture of the banks\n' % os.path.relpath(path, pack))
    print('%d textures from %d of %d pictures; report in %s' %
          (len(lines), len(used), len(pictures) + len(left) + len(others), os.path.join(mod, 'hdpack-report.txt')))


if __name__ == '__main__':
    main(sys.argv[1:])
