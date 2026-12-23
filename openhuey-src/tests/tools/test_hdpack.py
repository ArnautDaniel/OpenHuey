"""tools/hdpack.py's hashes and its reading of a texture bank, without the game's data:
  python3 openhuey-src/tests/tools/test_hdpack.py        (needs numpy and Pillow, as the tool does)"""
import os
import struct
import sys
import unittest

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'tools'))
import hdpack


def counting(n):
    return bytes(i * 7 & 0xFF for i in range(n))


class Hashes(unittest.TestCase):
    def test_xxh3(self):
        """as xxHash's own library gives them: a 16-colour palette, a 256-colour one, a texture"""
        got = hdpack.hashes([counting(64), counting(1024), counting(65536), bytes(64), bytes(65536)])
        self.assertEqual(got, [0x6EFB76FF16F37561,
                               0xDC5ACF0B043C445B,
                               0x0563D19D53652969,
                               0x2FFB6918C12C256E,
                               0x33B202D302B65CAA])

    def test_blocks(self):
        """each pixel of a block has a place of its own"""
        for _across, order in hdpack.IN_BLOCK.values():
            self.assertEqual(sorted(order), list(range(len(order))))


class Grain(unittest.TestCase):
    def test_put_back(self):
        """a rough texture wiped flat gets its own detail back; one that kept it isn't touched"""
        rough = np.random.default_rng(1).integers(60, 180, (64, 64, 3), np.uint8)
        original = hdpack.Image.fromarray(rough)
        flat = hdpack.Image.fromarray(np.full((256, 256, 3), 120, np.uint8))
        sharp = original.resize((256, 256), hdpack.Image.NEAREST)
        self.assertGreater(np.asarray(hdpack.with_grain(flat, original), np.float32).std(), 15)
        self.assertEqual(hdpack.with_grain(sharp, original).tobytes(), sharp.tobytes())


class Bank(unittest.TestCase):
    def test_textures(self):
        """a bank of one 32 x 16 texture of 256 colours, its palette in the PS2's order"""
        pixels = bytes(range(256)) * 2
        colours = np.arange(256, dtype='<u4')
        b = struct.pack('<I12x', 1) + struct.pack('<BB2xHHHHi', hdpack.T8, 0, 32, 16, 32, 64, 16) + pixels + colours.tobytes()
        (i, psm, w, h, index, pals), = hdpack.bank_textures(b)
        self.assertEqual((i, psm, w, h, index.tobytes()), (0, hdpack.T8, 32, 16, pixels))
        self.assertEqual([int(pals[0][k]) for k in (0, 7, 8, 16, 24, 32)], [0, 7, 16, 8, 24, 32])

    def test_european_names(self):
        self.assertEqual(hdpack.library_name('EURO/SUB_BK_F.TEX', True), 'SUBSCR/SUBBACK.fr')
        self.assertEqual(hdpack.library_name('EURO/TITLE_E.TEX', True), 'SYSTEM/TITLE')
        self.assertEqual(hdpack.library_name('SYSTEM/TITLE.TEX', False), 'SYSTEM/TITLE')


if __name__ == '__main__':
    unittest.main()
