# (2001) c288sk goods.json 2 本の書き直し：財 58〈ビール〉を〈酒〉へ（必要 0.17・弾力 0.67・傷み 0.044）、財 92〈蒸留酒〉を消し、
# 末尾の財 123〈金鶏樹皮〉を 92 の位置へ移して番号を 92 に（"goodId": 123 も 92 へ）。バイトで読み書き＝CRLF と BOM を保つ（c258dg の型）。
# 使い方：python -I -X utf8 renumber_sk.py <リポジトリの根>
import re, sys
R = sys.argv[1]


def item(b, gid):
    pat = re.compile(rb'  \{\r?\n    "id": ' + str(gid).encode() + rb',\r?\n.*?\r?\n  \}(,)?\r?\n', re.S)
    m = pat.search(b)
    assert m and m.group(0).count(b'"id"') == 1, gid
    return m


for p in ('goods.json', 'PriceOfBread.SimCore/goods.json'):
    b = open(f'{R}/{p}', 'rb').read()
    nl = b'\r\n' if b'\r\n' in b else b'\n'
    # 58：ビール→酒
    m = item(b, 58)
    s = m.group(0)
    assert '"name": "ビール"'.encode() in s
    for old, new in (('"name": "ビール"'.encode(), '"name": "酒"'.encode()),
                     (rb'"baseNeed": 0.12,', b'"baseNeed": 0.17,'),
                     (rb'"elasticity": 0.7,', b'"elasticity": 0.67,'),
                     (rb'"wearRatePerMonth": 0.06,', b'"wearRatePerMonth": 0.044,')):
        assert s.count(old) == 1, (p, old)
        s = s.replace(old, new)
    b = b[:m.start()] + s + b[m.end():]
    # 123：金鶏樹皮（末尾）を取り出す
    m = item(b, 123)
    bark = m.group(0)
    assert '"name": "金鶏樹皮"'.encode() in bark and m.group(1) is None   # 末尾＝後ろにカンマが無い
    b = b[:m.start()] + b[m.end():]
    # 前の項（122）の後ろのカンマを消す
    b = re.sub(rb'\},(\r?\n)\]', rb'}\1]', b)
    bark = bark.replace(b'"id": 123,', b'"id": 92,')
    bark = bark.rstrip(b'\r\n') + b',' + nl
    # 92：蒸留酒を金鶏樹皮で置き換える
    m = item(b, 92)
    assert '"name": "蒸留酒"'.encode() in m.group(0) and m.group(1) == b','
    b = b[:m.start()] + bark + b[m.end():]
    k = len(re.findall(rb'"goodId": 123\b', b))
    assert not re.search(rb'"goodId": (92)\b', b)
    b = re.sub(rb'"goodId": 123\b', b'"goodId": 92', b)
    ids = [int(x) for x in re.findall(rb'\n    "id": (\d+),', b)]
    assert ids == list(range(len(ids))), p
    open(f'{R}/{p}', 'wb').write(b)
    print(p, '財', len(ids), 'goodId 123→92', k)
# world.json：resources の配列の中の 123（金鶏樹皮の賦存 5 か所）を 92 へ（58・92 は賦存に無い＝確かめる）
p = f'{R}/PriceOfBread.SimCore/world.json'
b = open(p, 'rb').read()
cnt = {'shift': 0}


def fix(m):
    inner = m.group(2)
    nums = re.findall(rb'\d+', inner)
    assert b'58' not in nums and b'92' not in nums, nums

    def one(x):
        if x.group(0) == b'123':
            cnt['shift'] += 1
            return b'92'
        return x.group(0)
    return m.group(1) + re.sub(rb'\d+', one, inner) + m.group(3)


b = re.sub(rb'("resources": \[)([^\]]*)(\])', fix, b)
assert cnt['shift'] == 5, cnt
open(p, 'wb').write(b)
print('world.json resources 123→92', cnt['shift'])
