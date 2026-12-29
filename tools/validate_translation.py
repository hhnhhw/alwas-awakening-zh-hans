from pathlib import Path
import re
root = Path(__file__).resolve().parents[1]
translation = (root / 'text' / 'zh-Hans.txt').read_text(encoding='utf-8')
entries = []
for line in translation.splitlines():
    if line and not line.startswith('#') and '=' in line:
        key, value = line.split('=', 1)
        entries.append((key.strip(), value))
if len(entries) != 200 or len({key for key, _ in entries}) != 200:
    raise SystemExit('Expected 200 unique translation keys.')
if any(not value for _, value in entries):
    raise SystemExit('Empty translation found.')
for token in ('BAG', 'STE', 'VOLD'):
    if token not in translation:
        raise SystemExit(f'Puzzle token missing: {token}')
font_paths = (root / 'fonts' / 'misaki_gothic_2nd.bdf', root / 'fonts' / 'zh-Hans-extra.bdf')
covered = set()
for path in font_paths:
    covered.update(int(cp) for cp in re.findall(r'^ENCODING (-?\d+)$', path.read_text(encoding='ascii'), re.M) if int(cp) >= 0)
used = {ord(char) for _, value in entries for char in value if char not in '*|£'}
missing = used - covered
if missing:
    raise SystemExit('Missing font glyphs: ' + ''.join(map(chr, sorted(missing))))
print(f'PASS: {len(entries)} unique keys; all {len(used)} used characters have glyphs.')
