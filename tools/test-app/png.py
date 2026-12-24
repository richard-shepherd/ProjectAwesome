"""Turns the raw pictures that Dancer.cs saves into PNG files. Needs nothing but Python itself."""
import glob, os, re, struct, sys, zlib
from concurrent.futures import ThreadPoolExecutor


def chunk(kind, data):
    return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))


def convert(path):
    width, height = map(int, re.search(r'_(\d+)x(\d+)\.raw$', path).groups())
    with open(path, 'rb') as f:
        data = f.read()
    row = width * 3
    # Unity's rows run from the bottom up. Each row of a PNG starts with a 0, for "no filter".
    lines = b''.join(b'\0' + data[y * row:(y + 1) * row] for y in range(height - 1, -1, -1))
    with open(re.sub(r'_\d+x\d+\.raw$', '.png', path), 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 2, 0, 0, 0))
                + chunk(b'IDAT', zlib.compress(lines, 3)) + chunk(b'IEND', b''))
    os.remove(path)


with ThreadPoolExecutor(4) as pool:
    list(pool.map(convert, glob.glob(os.path.join(sys.argv[1], '*.raw'))))
