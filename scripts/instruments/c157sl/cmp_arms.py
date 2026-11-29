# (1458) c157sl 腕 B の 1 回目と 2 回目（形の変え直しの後）を全行バイトで比べる（成績表は名乗り行 SOURCE-HASH を除く・計器の表は全ファイル）
# 使い方: python cmp_arms.py <成績表1> <成績表2> <ins1> <ins2>
import os, sys, hashlib
c1, c2, i1, i2 = sys.argv[1:5]
def card(p):
    return [l for l in open(p, 'rb').read().split(b'\n') if b'SOURCE-HASH' not in l]
a, b = card(c1), card(c2)
nd = sum(1 for x, y in zip(a, b) if x != y) + abs(len(a) - len(b))
print(f"成績表：行 {len(a)} と {len(b)}・違う行 {nd}")
f1, f2 = sorted(os.listdir(i1)), sorted(os.listdir(i2))
print(f"計器の表：{len(f1)} と {len(f2)}・片側だけ {sorted(set(f1) ^ set(f2))}")
diff = []
for f in sorted(set(f1) & set(f2)):
    h = [hashlib.sha256(open(os.path.join(d, f), 'rb').read()).hexdigest() for d in (i1, i2)]
    if h[0] != h[1]:
        diff.append(f)
print(f"計器の表の違うファイル {len(diff)}：{diff[:20]}")
print("判定: 全行一致" if nd == 0 and not diff and f1 == f2 else "判定: 違いあり")
