# (1850) c252mp 財 88 兵力を消して 89 以上を 1 つ詰める（バイトで読み書き＝CRLF と BOM を保つ）。使い方：python -I -X utf8 renumber_mp.py <リポジトリの根>
import re, sys
R = sys.argv[1]
def dec(m, grp=1):
    n = int(m.group(grp)); return n - 1 if n >= 89 else n
# goods.json（2 本）：88 の項（{ ... } の 1 つ）を消し、id と goodId の 89 以上を 1 減らす
for p in ('goods.json', 'PriceOfBread.SimCore/goods.json'):
    b = open(f'{R}/{p}', 'rb').read()
    pat = re.compile(rb'  \{\r\n    "id": 88,\r\n.*?\r\n  \},\r\n', re.S)
    m = pat.search(b)
    assert m and b'"name": "\xe5\x85\xb5\xe5\x8a\x9b"' in m.group(0) and m.group(0).count(b'"id"') == 1, p
    b = b[:m.start()] + b[m.end():]
    b = re.sub(rb'("id": )(\d+)', lambda x: x.group(1) + str(int(x.group(2)) - (1 if int(x.group(2)) >= 89 else 0)).encode(), b)
    b = re.sub(rb'("goodId": )(\d+)', lambda x: x.group(1) + str(int(x.group(2)) - (1 if int(x.group(2)) >= 89 else 0)).encode(), b)
    assert not re.search(rb'"goodId": 88\b', b)
    open(f'{R}/{p}', 'wb').write(b)
# world.json：resources の配列の中の数だけ
p = f'{R}/PriceOfBread.SimCore/world.json'
b = open(p, 'rb').read()
cnt = [0]
def fix(m):
    body = re.sub(rb'(\d+)', lambda x: (cnt.__setitem__(0, cnt[0] + (1 if int(x.group(1)) >= 89 else 0)) or str(int(x.group(1)) - (1 if int(x.group(1)) >= 89 else 0)).encode()), m.group(2))
    return m.group(1) + body + m.group(3)
b = re.sub(rb'("resources": \[)([^\]]*)(\])', fix, b)
open(p, 'wb').write(b)
print('world.json resources の詰めた数', cnt[0])
# Catalog.cs：const と財の行
p = f'{R}/PriceOfBread.SimCore/Catalog.cs'
b = open(p, 'rb').read()
b, n = re.subn(rb'(public const int \w+Id = )(\d+)(;)', lambda x: x.group(1) + str(int(x.group(2)) - (1 if int(x.group(2)) >= 89 else 0)).encode() + x.group(3), b)
print('const', n)
b, k = re.subn(rb'\r?\n[^\r\n]*public const int MilitaryPowerId = 88;', b'', b); assert k == 1
b, k = re.subn(rb'[^\r\n]*new\(MilitaryPowerId, [^\r\n]*\r?\n', b'', b); assert k == 1
b, k = re.subn(rb'LaborId or MilitaryPowerId or FarmLaborId', b'LaborId or FarmLaborId', b); assert k == 1
open(p, 'wb').write(b)
