# (2427) 腕 Z の検算の台本（--rewritten-tables dcont_s@scripts/instruments/c387pu/chk_dcont.py）：線 c387pu の宣言〈闘争度の目標の内訳の 2 列は、政治の歩の時の欄でなく
#   読む時の盤面で出す。変わってよいのは dcont の milLossMeanShare と milFamineMeanShare だけ〉を確かめる。
#   python -I -X utf8 chk_dcont.py <基準の dcont_s> <腕の dcont_s>    合えば 0（1 行の要約）・合わなければ 1
#   python -I -X utf8 chk_dcont.py --selftest                           手の小さな表で自分を確かめる
# 検算：見出しと行の数が同じ・2 列のほかは字で一致・2 列は有限・腕の行ごとに milLossMeanShare ≧ 0.5×foreignRuleMassShare＋4×conscriptNewMassShare−丸めの幅 1e-6・
#   2 列ごとの和の比（腕÷基準）が 0.25〜4 倍。基準の和が 0 の列は腕の和も 0 でなければ外れ（比が作れない＝落ちる側）。
#   （行ごとの下限が徴兵の項の落ちを、和の比が喪失の列の桁の違いと飢えの列の消えを受け持つ。(2435) は和の比を下限へ替えたので、後の 2 つが通っていた。(2440) で戻した）。
import sys, math
def rd(p):
    L = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig') if l.strip()]; return L[0], L[1:]
def die(m): print('外れ：' + m); sys.exit(1)
def selftest():
    import os, subprocess, tempfile
    head = 'quarter nation x milLossMeanShare milFamineMeanShare foreignRuleMassShare conscriptNewMassShare'.split()
    base = [['1', 'A', 'k', '0.6', '0.3', '0.2', '0.1'], ['1', 'B', 'k', '0.2', '0.1', '0', '0']]
    def col(rows, j, f): return [r[:j] + ['%g' % f(float(r[j]), r)] + r[j + 1:] for r in rows]
    zero = col(base, 4, lambda v, r: 0)
    cases = [('そのまま', base, base, 0, '行ごとの下限の破れ 0'),
             ('喪失の列 10 倍', base, col(base, 3, lambda v, r: 10 * v), 1, 'milLossMeanShare の和の比'),
             ('飢えの列 0', base, zero, 1, 'milFamineMeanShare の和の比'),
             ('徴兵の項を落とす', base, col(base, 3, lambda v, r: v - 4 * float(r[6])), 1, '足りない'),
             ('基準の和 0・腕が正', zero, base, 1, '基準の和が 0'),
             ('基準の和 0・腕も 0', zero, zero, 0, '行ごとの下限の破れ 0')]
    bad = 0
    with tempfile.TemporaryDirectory() as d:
        for name, b, a, want, msg in cases:
            ps = []
            for i, rows in enumerate((b, a)):
                ps.append(os.path.join(d, f'{i}.tsv'))
                with open(ps[i], 'w', encoding='utf-8', newline='\n') as o: o.write(''.join('\t'.join(r) + '\n' for r in [head] + rows))
            p = subprocess.run([sys.executable, '-I', '-X', 'utf8', os.path.abspath(__file__)] + ps, capture_output=True, text=True, encoding='utf-8')
            ok = p.returncode == want and msg in p.stdout; bad += not ok
            print(('通る' if ok else '失敗'), name, f'終了 {p.returncode}（待ち {want}）', p.stdout.strip())
    sys.exit(1 if bad else 0)
if sys.argv[1:] == ['--selftest']: selftest()
(h, b), (k, a) = rd(sys.argv[1]), rd(sys.argv[2])
if h != k: die('見出し')
if len(b) != len(a): die(f'行の数 {len(b)}→{len(a)}')
cols = [h.index('milLossMeanShare'), h.index('milFamineMeanShare')]
il, fr, cn = (h.index(c) for c in ('milLossMeanShare', 'foreignRuleMassShare', 'conscriptNewMassShare'))
chg = 0; pos = 0
for x, y in zip(b, a):
    if len(x) != len(h) or len(y) != len(h): die('列の数 ' + '・'.join(x[:3]))
    for i in range(len(h)):
        if i in cols: continue
        if x[i] != y[i]: die(f'{h[i]} が違う ' + '・'.join(x[:3]))
    for i in cols:
        v = float(y[i])
        if not math.isfinite(v): die(f'{h[i]} が有限でない ' + '・'.join(x[:3]))
    chg += any(x[i] != y[i] for i in cols)
    d = float(y[cn]); pos += d > 0
    g = .5 * float(y[fr]) + 4 * d - float(y[il])
    if not g <= 1e-6: die(f'milLossMeanShare が外国の支配と徴兵の項の和に {g:.4g} 足りない ' + '・'.join(x[:3]))
ratios = []
for i in cols:
    sb, sa = (math.fsum(float(r[i]) for r in t) for t in (b, a))
    if sb == 0:
        if sa != 0: die(f'{h[i]} の基準の和が 0 なのに腕の和が {sa:.6g}')
        ratios.append(f'{h[i]} 和 0'); continue
    r = sa / sb
    if not .25 <= r <= 4: die(f'{h[i]} の和の比 {r:.4g} が 0.25〜4 倍の外')
    ratios.append(f'{h[i]} 和の比 {r:.4g}')
print(f'行 {len(b)}・2 列のほかは字で一致・2 列が変わった行 {chg}・徴兵の項が正の行 {pos}・行ごとの下限の破れ 0・' + '・'.join(ratios))
