# (1873) c258dg 財 88 クロムと 117 ダイナマイトを消し、89〜116 を 1 つ・118 以上を 2 つ詰める（バイトで読み書き＝CRLF と BOM を保つ・c252mp の型）。
# 使い方：python -I -X utf8 renumber_dg.py <リポジトリの根>
import re, sys
R = sys.argv[1]
GONE = {88: 'クロム', 117: 'ダイナマイト'}


def nid(n):
    assert n not in GONE, n
    return n - sum(1 for g in GONE if n > g)


# goods.json（2 本）：消す財の項（{ ... } の 1 つ）を消し、id と goodId を詰める
for p in ('goods.json', 'PriceOfBread.SimCore/goods.json'):
    b = open(f'{R}/{p}', 'rb').read()
    for gid, name in GONE.items():
        pat = re.compile(rb'  \{\r?\n    "id": ' + str(gid).encode() + rb',\r?\n.*?\r?\n  \},\r?\n', re.S)
        m = pat.search(b)
        assert m and f'"name": "{name}"'.encode() in m.group(0) and m.group(0).count(b'"id"') == 1, (p, gid)
        b = b[:m.start()] + b[m.end():]
    for g in GONE:
        assert not re.search(rb'"goodId": ' + str(g).encode() + rb'\b', b), (p, g)
    b = re.sub(rb'("id": )(\d+)', lambda x: x.group(1) + str(nid(int(x.group(2)))).encode(), b)
    b = re.sub(rb'("goodId": )(\d+)', lambda x: x.group(1) + str(nid(int(x.group(2)))).encode(), b)
    open(f'{R}/{p}', 'wb').write(b)
# world.json：resources の配列の中の数だけ（クロムの項は消す）
p = f'{R}/PriceOfBread.SimCore/world.json'
b = open(p, 'rb').read()
cnt = {'drop': 0, 'shift': 0}


def fix(m):
    inner = m.group(2)
    if not inner.strip():
        return m.group(0)
    parts = inner.split(b',')
    last = parts[-1]
    tail = last[len(last.rstrip()):]
    parts[-1] = last.rstrip()
    out = []
    for q in parts:
        lead = q[:len(q) - len(q.lstrip())]
        n = int(q.strip())
        assert n != 117, 'ダイナマイトが賦存にある'
        if n == 88:
            cnt['drop'] += 1
            continue
        k = nid(n)
        if k != n:
            cnt['shift'] += 1
        out.append(lead + str(k).encode())
    return m.group(1) + b','.join(out) + tail + m.group(3)


b = re.sub(rb'("resources": \[)([^\]]*)(\])', fix, b)
open(p, 'wb').write(b)
print('world.json resources：消したクロム', cnt['drop'], '詰めた数', cnt['shift'])
# Catalog.cs：const（ChromeId と DynamiteId の行は手で消した後）
p = f'{R}/PriceOfBread.SimCore/Catalog.cs'
b = open(p, 'rb').read()
assert b'ChromeId' not in b and b'DynamiteId' not in b
b, n = re.subn(rb'(public const int \w+Id = )(\d+)(;)', lambda x: x.group(1) + str(nid(int(x.group(2)))).encode() + x.group(3), b)
open(p, 'wb').write(b)
print('const', n)
