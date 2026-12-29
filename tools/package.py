"""Build an installable ZIP from the patch-only allowlist."""
import argparse
from pathlib import Path
import re
import struct
import zipfile
from files import FILES

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('version', help='Version such as 1.0.0')
parser.add_argument('--dll', type=Path, default=root / 'build/version.dll')
args = parser.parse_args()
if not re.fullmatch(r'\d+\.\d+\.\d+', args.version):
    parser.error('Expected a numeric major.minor.patch version')
dll = args.dll.read_bytes()
if len(dll) < 64 or dll[:2] != b'MZ':
    parser.error('Expected a PE DLL')
header = struct.unpack_from('<I', dll, 0x3c)[0]
if dll[header:header + 6] != b'PE\0\0\x4c\x01' or not struct.unpack_from('<H', dll, header + 22)[0] & 0x2000:
    parser.error('Expected an x86 PE DLL')
if b'AlwasAwakeningZH' not in dll:
    parser.error('Expected the Chinese patch DLL')
entries = {entry: dll if entry == 'payload/version.dll' else (root / source).read_bytes() for entry, source in FILES.items()}
dist = root / 'dist'
dist.mkdir(exist_ok=True)
path = dist / f'AlwasAwakening_ZH-Hans_v{args.version}.zip'
with zipfile.ZipFile(path, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
    for name, contents in entries.items():
        archive.writestr(zipfile.ZipInfo(name), contents, compress_type=zipfile.ZIP_DEFLATED, compresslevel=9)
with zipfile.ZipFile(path) as archive:
    assert archive.testzip() is None and set(archive.namelist()) == set(entries)
print(path)
