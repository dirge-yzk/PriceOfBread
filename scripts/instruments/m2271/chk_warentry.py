# (2271) 腕 Z の宣言 --rewritten-tables warentry_s@この台本：線 fi (2269) が AI の侵略の門〈従属中〉を World.CanInvade へ移した事だけを通す。
#   python -I -X utf8 chk_warentry.py <基準の warentry_s*.tsv> <腕の warentry_s*.tsv>   ＝ 0 で合格
# 見る事：①列の違いは r_suzerainOf・sh_suzerainOf が消え r_selfDep・sh_selfDep が在る事だけ ②行の数と（四半期・年・国）の並びが同じ ③基準の消えた 2 列は全て 0
#   ④従属中の行（腕の r_selfDep が正）は、基準では AI が門の前で戻っていた行（calls 0）＝評価の途中の列だけが違ってよい（1 回目の突き合わせで tgtRankMissing を足した＝評価ごとの数えの 4 つ目で、calls 0 の行では必ず 0・InstrumentsWar.cs:333）。侵略できた数 r_ok・実の侵略 allyInvades と影の列（sh_*）は同じ
#   ⑤ほかの行は、残りの全ての列が字まで同じ
import sys, csv
b, a = sys.argv[1], sys.argv[2]
OK = {'calls', 'evals', 'tgtNonMinor', 'tgtRankMissing', 'r_self', 'rCalls', 'scLessCalls', 'tauPos', 'tauPosWeak', 'newOk', 'oldOk', 'newOnly', 'allyOldOk'}
fb, fa = open(b, encoding='utf-8', newline=''), open(a, encoding='utf-8', newline='')
rb, ra = csv.reader(fb, delimiter='\t'), csv.reader(fa, delimiter='\t')
hb, ha = next(rb), next(ra); bad = []
if set(hb) - set(ha) != {'r_suzerainOf', 'sh_suzerainOf'} or set(ha) - set(hb) != {'r_selfDep', 'sh_selfDep'}: print('不合格：列の違いが宣言と違う'); sys.exit(1)
sh = [(c, hb.index(c), ha.index(c)) for c in hb if c in ha]; zb = [hb.index('r_suzerainOf'), hb.index('sh_suzerainOf')]; sd, ss = ha.index('r_selfDep'), ha.index('sh_selfDep'); cb = hb.index('calls')
n = dep = chg = 0; rows = 0
for x in rb:
    y = next(ra, None); rows += 1
    if y is None: bad.append('腕の行が足りない'); break
    if any(x[i] != '0' for i in zb): bad.append(f'基準の suzerainOf が 0 でない {x[0]} {x[2]}')
    d = [c for c, i, j in sh if x[i] != y[j]]
    if y[sd] != '0':
        dep += 1; chg += bool(d)
        w = [c for c in d if c not in OK and not c.startswith('sum')]
        if w or x[cb] != '0' or y[ss] != '0': bad.append(f'従属中の行の宣言の外 {x[0]} {x[2]} {w[:5]} 基準の calls={x[cb]}')
    elif d or y[ss] != '0': n += 1; bad.append(f'従属中でない行の違い {x[0]} {x[2]} {d[:5]}')
if next(ra, None) is not None: bad.append('腕の行が多い')
if rows == 0: bad.append('0 行（空の比べ）')
print(('不合格：%d 件 ' % len(bad) + '／'.join(bad[:4]) + '｜') if bad else '合格：', f'{rows} 行・従属中の行 {dep}（中身が違う {chg}）・ほかの行の違い {n}'); sys.exit(1 if bad else 0)
