# (2271) 腕 Z の宣言 --rewritten-tables slotcmp_s@この台本：線 fi (2269) が slotcmp_s を書く年を prodcap_s と同じ年へ揃えた事だけを通す。
#   python -I -X utf8 chk_slotcmp.py <基準の slotcmp_s*.tsv> <腕の slotcmp_s*.tsv>   ＝ 0 で合格
# 見る事：①列の名と並びが同じ ②腕の年の集合が腕の prodcap_s と同じ ③基準と腕の両方に在る年の行はバイトで一致（順も）
#   ④腕だけの年の行は、同じ四半期・州・持ち主・財・作り方の基準の prodcap_s の行と生産性と能力がバイトで一致（当たる行が 99% 以上・当たった行は全て一致。基準の 1784 年どうしは当たり 99.7%・一致 100%）
import sys, os
def rows(p):
    with open(p, 'rb') as f:
        h = f.readline().rstrip(b'\r\n').split(b'\t')
        for l in f: yield h, l.rstrip(b'\r\n')
def head(p):
    with open(p, 'rb') as f: return f.readline().rstrip(b'\r\n').split(b'\t')
b, a = sys.argv[1], sys.argv[2]
pc = lambda p: os.path.join(os.path.dirname(p), os.path.basename(p).replace('slotcmp_', 'prodcap_'))
hb, ha = head(b), head(a); bad = []
if ha != hb: print('不合格：列の名か並びが違う'); sys.exit(1)
def split(p):
    d = {}
    for _, l in rows(p): d.setdefault(l.split(b'\t', 1)[0], []).append(l)
    return d
B, A = split(b), split(a)
kh = head(pc(b)); ki = [kh.index(x) for x in (b'year', b'q', b'region', b'ownerNation', b'good', b'recipe')]; vi = [kh.index(x) for x in (b'productivity', b'capacity')]
PY = set(); new = set(A) - set(B); PC = {}
for _, l in rows(pc(b)):
    y = l.split(b'\t', 1)[0]; PY.add(y)
    if y in new:
        x = l.split(b'\t'); PC[tuple(x[i] for i in ki)] = tuple(x[i] for i in vi)
apc = pc(a)
if os.path.isfile(apc):
    AY = set(); [AY.add(l.split(b'\t', 1)[0]) for _, l in rows(apc)]
    if AY != PY: bad.append('腕と基準の prodcap_s の年が違う')
if set(A) != PY: bad.append(f'年の集合が prodcap_s と違う 腕 {sorted(set(A) ^ PY)[:6]}')
common = sorted(set(A) & set(B))
if not common: bad.append('両方に在る年が 0（空の比べ）')
for y in common:
    if A[y] != B[y]: bad.append(f'{y.decode()} 年の行が違う（基 {len(B[y])}・腕 {len(A[y])}）')
si = [ha.index(x) for x in (b'year', b'q', b'region', b'nation', b'good', b'recipe')]; sv = [ha.index(x) for x in (b'productivity', b'actualCapacity')]
n = hit = eq = 0
for y in new:
    for l in A[y]:
        x = l.split(b'\t'); n += 1; o = PC.get(tuple(x[i] for i in si))
        if o is None: continue
        hit += 1; eq += o == tuple(x[i] for i in sv)
if n == 0: bad.append('腕だけの年の行が 0（空の比べ）')
elif hit < 0.99 * n or eq != hit: bad.append(f'新しい年の行が prodcap_s と合わない 行 {n}・当たり {hit}・一致 {eq}')
s = f'同じ年 {",".join(y.decode() for y in common)} の {sum(len(A[y]) for y in common)} 行がバイト一致・年の集合は prodcap_s と同じ {len(A)} 年・新しい年の行 {n}＝当たり {hit}・一致 {eq}'
print(('不合格：' + '／'.join(bad[:4]) + '｜') if bad else '合格：', s); sys.exit(1 if bad else 0)
