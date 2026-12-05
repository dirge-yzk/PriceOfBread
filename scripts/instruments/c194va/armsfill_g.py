# (1646) c194va §0：列強を属国にした講和（peaceva_s の G の行）の敗者の、講和の前後 2 年の兵・兵の暮らしの充足・装備の充足・即応度を armsfill_s から並べる（読むだけ）。
#   python -I -X utf8 armsfill_g.py <peaceva_s の生> <armsfill_s の生> [種の起点=1] [種の数=5]
#   armsfill_s は計器の国（既定 9 国）だけ＝載らない敗者は〈表に無い〉と書く。
import os, sys
pv, af = sys.argv[1], sys.argv[2]; s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1; ns = int(sys.argv[4]) if len(sys.argv) > 4 else 5
def rd(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        return [dict(zip(h, l.rstrip('\n').split('\t'))) for l in f if l.strip()]
print('種\t敗者\t年\t四半期\t兵K\t兵の暮らしの充足\t装備の充足\t即応度\t兵K×装備の充足')
for s in range(s0, s0 + ns):
    p = os.path.join(pv, 'peaceva_s%d.tsv' % s)
    if not os.path.exists(p): continue
    G = [r for r in rd(p) if r['path'] == 'peace' and r['vassalMade'] == '1' and r['loseGreat'] == '1']
    if not G: continue
    A = rd(os.path.join(af, 'armsfill_s%d.tsv' % s))
    for r in G:
        y = int(r['year']); hit = [a for a in A if a['nation'] == r['loser'] and y - 1 <= int(a['year']) <= y]
        if not hit: print('%d\t%s\t%d\t表に無い' % (s, r['loser'], y)); continue
        for a in hit:
            k, e = float(a['soldierK']), float(a['engineEquipFillShare'])
            print('%d\t%s\t%s\t%s\t%.4g\t%.3g\t%.3g\t%.3g\t%.4g' % (s, r['loser'], a['year'], a['quarter'], k, float(a['soldierWelfareShare']), e, float(a['readinessShare']), k * e))
