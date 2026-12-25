"""(2281) 国の札と内戦の記録（門でない・採否に使わない）。python -I -X utf8 rare_ck.py <基線の生> <新しい生> <最初の種> <最後の種>
札＝labeltier_s の powerCulture の国ごとの四半期の数と変わり。内戦＝cwend_s の 1 件ずつ（verdictCode・首都発の印 capitalRisingFlag・分離独立の印 secessionFlag）。"""
import collections, csv, os, sys
B, A, S0, S1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
for nm, d in (('基線', B), ('腕', A)):
    lab = collections.Counter(); seeds = collections.defaultdict(set); ev = []
    for s in range(S0, S1 + 1):
        for r in csv.DictReader(open(f'{d}/labeltier_s{s}.tsv', encoding='utf-8'), delimiter='\t'):
            if r['nation'] in ('オスマン', 'デンマーク', 'アフガニスタン'): lab[r['nation'], r['powerCulture']] += 1; seeds[r['nation'], r['powerCulture']].add(s)
        p = f'{d}/cwend_s{s}.tsv'
        if os.path.exists(p):
            ev += [(s, r['year'], r['parentName'], r['rebelName'], '勝敗' + r['verdictCode'], '首都発' + r['capitalRisingFlag'], '分離' + r['secessionFlag'], 'つぶれ' + r['collapseFlag']) for r in csv.DictReader(open(p, encoding='utf-8'), delimiter='\t')]
    print(f'## {nm} 種 {S0}〜{S1}'); print('札の四半期（国・札・行・種の数）', [(k[0], k[1], v, len(seeds[k])) for k, v in lab.most_common()])
    print('内戦の終わり', len(ev), '件・首都発', sum(e[5] == '首都発1' for e in ev), '件')
    for e in ev: print('  ', *e, sep='\t')
