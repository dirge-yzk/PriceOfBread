# (1790) popclose_s の影の列の読み手（記録の予言 P1・P2）。使い方：python -I -X utf8 read_k9.py <ins の出力フォルダ> [...]
# P1：1783 年（quarter 0〜3 のうち year==1783 の行）の世界の（影の基礎の死＋影の飢えの死）×4÷人口×1000 の種ごとの値。
# P2：影の飢えの死の上位 10% の州（国×州）の、飢えの四半期（影の飢えの死が基礎の死の 1% 超）が全体の半分以上の割合。
import sys, glob, os, csv
for d in sys.argv[1:]:
    for f in sorted(glob.glob(os.path.join(d, '**', 'popclose_s*.tsv'), recursive=True)):
        rows = list(csv.reader(open(f, encoding='utf-8'), delimiter='\t'))
        h = rows[0]; ix = {k: i for i, k in enumerate(h)}
        if 'shL' not in ix: print(f, '影の列なし'); continue
        g = lambda r, k: float(r[ix[k]]) if r[ix[k]] not in ('nan', '') else 0.0
        y83 = [r for r in rows[1:] if r[ix['year']] == '1783']
        qs = sorted({r[ix['quarter']] for r in y83}, key=int)
        pop = {}; dead = {}
        for r in y83:
            q = r[ix['quarter']]
            pop[q] = pop.get(q, 0) + g(r, 'populationK'); dead[q] = dead.get(q, 0) + g(r, 'shBaseDeathK') + g(r, 'shFamineDeathK')
        p1 = (sum(dead.values()) / max(len(qs), 1)) * 4 / (sum(pop.values()) / max(len(qs), 1)) * 1000 if qs else float('nan')
        fam = {}; cnt = {}
        for r in rows[1:]:
            k = (r[ix['nation']], r[ix['region']])
            fam[k] = fam.get(k, 0) + g(r, 'shFamineDeathK'); cnt[k] = cnt.get(k, 0) + 1
        top = sorted(fam, key=fam.get, reverse=True)[:max(1, len(fam) // 10)]
        print(os.path.basename(f), 'P1 影の死‰/年(1783)=%.1f' % p1, 'P2 上位州(%d)の飢え合計 %.1f 全体 %.1f' % (len(top), sum(fam[k] for k in top), sum(fam.values())))
