# (2429) 恒等の線 c387pu の 2 列の中身を行ごとに見る足しの検算（反証役の〈中〉：chk_dcont.py の幅は徴兵の項が落ちても通る）。腕 Z の計器つきの種の dcont_s を読む。記録だけ・判定は ident.sh。
#   python -I -X utf8 chk_dcont_rows.py <dcont_s の道...>
# 見る事：milLossMeanShare ≧ 0.5×foreignRuleMassShare＋4×conscriptNewMassShare（同じ時の盤面を計器が自分で数えた列。差は少数派の項）−丸めの幅 1e-6。破れた行の数と、徴兵の項が正の行の数。
import sys
for p in sys.argv[1:]:
    L = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig') if l.strip()]; h = L[0]
    i, f, c = (h.index(x) for x in ('milLossMeanShare', 'foreignRuleMassShare', 'conscriptNewMassShare')); n = bad = pos = 0; w = 0.0; ex = ''
    for r in L[1:]:
        a, b, d = (float(r[k]) for k in (i, f, c)); n += 1; pos += d > 0; g = .5 * b + 4 * d - a
        if g > 1e-6: bad += 1; ex = ex or '・'.join(r[:4])
        w = max(w, g)
    print(p.rsplit('/', 1)[-1], f'行 {n}・徴兵の項が正 {pos}・破れ {bad}・最大の不足 {w:.3g}', ex)
