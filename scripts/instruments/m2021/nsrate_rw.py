# (2021) 合流（波291）の検算の台本：腕 Z の --rewritten-tables nsrate_s@scripts/instruments/m2021/nsrate_rw.py。
# c291ns（(2020)）は計器 nsrate_s の V1 に投入の充足 LastInputFill を掛けた＝変わってよいのは V1 に依る 4 列（vB・vBar・oldRate・newRate）と、
# 書く行の集合（書く条件 oldRate>0 || newRate>0 || fallback が率に依る＝c291ns の反証役 v 低 1）だけ。世界の軌道は変わらない。
# 見る物（基準の生・腕の生の 1 ファイルずつ）：
#  [1] 見出しの行が文字で一致。
#  [2] fallback=1 の行（率に依らず必ず書く）の並びが、V1 に依らない 15 列で文字ごと一致（順も同じ）。
#  [3] 鍵（quarter・year・nationUid・region・good・rgo）が両側にある行は、V1 に依らない 15 列の並びが、少ない側の行の全てが多い側に含まれる。
#  [4] 全ての行が書く条件（oldRate>0 か newRate>0 か fallback=1）を満たす（両側）。
# 全て満たせば 0、外れれば 1（最初の行に理由）。
import sys
from collections import defaultdict
DEP = {14, 15, 17, 18}
def load(p):
    ls = open(p, 'rb').read().decode('utf-8').replace('\r', '').split('\n')
    return ls[0], [l.split('\t') for l in ls[1:] if l]
def f(x):
    try: return float(x)
    except ValueError: return float('nan')
def ind(r): return tuple(x for i, x in enumerate(r) if i not in DEP)
def main(pb, pa):
    hb, rb = load(pb); ha, ra = load(pa)
    if hb != ha: print('[1] 見出しが違う'); return 1
    for nm, rs in (('基準', rb), ('腕', ra)):
        for r in rs:
            if len(r) != 19: print(f'[4] 列の数が 19 でない行（{nm}）'); return 1
            if not (f(r[17]) > 0 or f(r[18]) > 0 or r[16] == '1'): print(f'[4] 書く条件を満たさない行（{nm}）: ' + '\t'.join(r[:6])); return 1
    fb_b = [ind(r) for r in rb if r[16] == '1']; fb_a = [ind(r) for r in ra if r[16] == '1']
    if fb_b != fb_a:
        k = next((i for i, (x, y) in enumerate(zip(fb_b, fb_a)) if x != y), min(len(fb_b), len(fb_a)))
        print(f'[2] fallback=1 の行が違う（基準 {len(fb_b)}・腕 {len(fb_a)}・最初の違い {k} 行目）'); return 1
    gb = defaultdict(list); ga = defaultdict(list)
    for r in rb: gb[(r[0], r[1], r[2], r[4], r[5], r[6])].append(ind(r))
    for r in ra: ga[(r[0], r[1], r[2], r[4], r[5], r[6])].append(ind(r))
    both = 0; diffcnt = 0
    for k in gb.keys() & ga.keys():
        x, y = gb[k], ga[k]
        small, big = (x, y) if len(x) <= len(y) else (y, x)
        rest = list(big)
        for t in small:
            if t in rest: rest.remove(t)
            else: print('[3] 両側にある鍵で V1 に依らない列が違う: ' + '\t'.join(k)); return 1
        both += len(small)
        if len(x) != len(y): diffcnt += 1
    vchg = sum(1 for r in ra if r[16] != '1')
    print(f'OK 基準 {len(rb)} 行・腕 {len(ra)} 行・fallback 行 {len(fb_b)} 一致・両側の鍵で突き合わせた行 {both}・行の数が違う鍵 {diffcnt}・片側だけの鍵 基準 {len(gb.keys()-ga.keys())} 腕 {len(ga.keys()-gb.keys())}')
    return 0
if __name__ == '__main__':
    sys.exit(main(sys.argv[1], sys.argv[2]))
