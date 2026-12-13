# (1845) c251ik の紙の台本（腕の前・エンジンの関数を呼ばない＝式を事前登録の文から独立に書き直した物）。
# 呼び方：python -I -X utf8 scripts/instruments/c251ik/paper_ik.py <goods.json> <world.json> [N=4]
# 休眠の探しの順番の札（BilateralMarket.cs の hh の行）を、3 つの形で全ての（州×財）について計算する：
#   (a) 今の互換：財の項 = (g>=125 ? g+1 : g)   (b) 番号 g   (c) 財の名の FNV-1a（州の鍵と同じ式）
# 出す物：①番号を 1 つずらした時に番の位相（何四半期目に番か）が変わらない組の割合（G1/G3 の旗 0＝(a)(b) で落ちることの確かめ）
#         ②形どうしで位相が同じ組の割合（並べ替えの量）③各四半期に番の組の割合（飛ばしの割合の予言＝(N−1)/N）④財の鍵の重なり（G2）
import json, sys
sys.stdout.reconfigure(newline='\n')   # LF
M32 = 0xFFFFFFFF
def fnv(s):
    h = 2166136261
    b = s.encode('utf-16-le')
    for i in range(0, len(b), 2):
        h = ((h ^ (b[i] | (b[i + 1] << 8))) * 16777619) & M32
    return h
def phase(rk, term, N):
    hh = rk ^ ((term * 0x9E3779B1) & M32)
    hh ^= hh >> 15; hh = (hh * 0x2C1B3C6D) & M32; hh ^= hh >> 12
    return (-hh) % N   # (hh + q) % N == 0 となる q の剰余
goods = json.load(open(sys.argv[1], encoding='utf-8-sig'))
world = json.load(open(sys.argv[2], encoding='utf-8-sig'))
N = int(sys.argv[3]) if len(sys.argv) > 3 else 4
gn = {g['id']: g['name'] for g in goods}
ids = sorted(gn)
regs = [p.get('name', p.get('city')) for n in world['nations'] for p in n.get('provinces', [])]
rk = [fnv(r) for r in regs]
gk = {g: fnv(gn[g]) for g in ids}
form = {'a': lambda g: g + 1 if g >= 125 else g, 'b': lambda g: g, 'c': lambda g: gk[g]}
print(f'goods={len(ids)} provinces={len(regs)} N={N}')
# ① 番号を 1 つずらす（同じ名の財が g→g+1）：位相が同じ組の割合
for f in 'abc':
    same = tot = 0
    for r in rk:
        for g in ids:
            t0 = form[f](g)
            t1 = (form[f](g + 1) if f != 'c' else gk[g])   # (c) は名が同じなら鍵も同じ（番号に依らない）
            same += phase(r, t0, N) == phase(r, t1, N); tot += 1
    print(f'shift1_samePhase[{f}]\t{same / tot:.4f}\t({same}/{tot})')
# ② 形どうしの位相の一致
for x, y in (('a', 'b'), ('a', 'c'), ('b', 'c')):
    same = sum(phase(r, form[x](g), N) == phase(r, form[y](g), N) for r in rk for g in ids)
    print(f'samePhase[{x}~{y}]\t{same / (len(rk) * len(ids)):.4f}')
# ③ 各四半期に番の組の割合（飛ばしの割合＝1−これ）
for f in 'abc':
    cnt = [0] * N
    for r in rk:
        for g in ids: cnt[phase(r, form[f](g), N)] += 1
    tot = len(rk) * len(ids)
    print(f'turnShareByPhase[{f}]\t' + '\t'.join(f'{c / tot:.4f}' for c in cnt))
# ④ 財の鍵の重なり（G2）と州の鍵との重なり（記録）
vals = list(gk.values())
print(f'goodKeyCollisions\t{len(vals) - len(set(vals))}')
print(f'goodKeyVsProvinceKeyOverlap\t{len(set(vals) & set(rk))}')
print(f'provinceKeyCollisions\t{len(rk) - len(set(rk))}')
