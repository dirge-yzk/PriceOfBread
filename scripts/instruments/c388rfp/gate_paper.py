# (2431) c388rfp 参照をしきいの分母に使う読み手の点検（基線の生・記録だけ）：財ごとに、値段÷(参照×物価) の国の中央（pband の lnPriceOverRefPlP50Priced）を旧と新の参照で読み、
#   国営の着工の門（SelfPlay.FacilityBuildScore の値段の比−1＞0.05 の国内の側）が開く国×年の割合と、国の調達の値段の門 1÷(1＋(比÷2.5)^4) の平均を並べる。値段は基線のまま＝この線の後の値段の動きは入らない。
# 使い方: python -I -X utf8 gate_paper.py <参照の表> <生 M> <生 S11> [生の重み old|new（既定 old）]
#   (2433) 生の重み＝その生を書いた木の参照の値段（m2429＝old・この線の入った腕＝new）。表の lnPriceOverRefPl… はその木の参照で割ってあるので、new の時は読んだ値がそのまま〈新〉・×比が〈旧〉。
import csv, math, sys, collections
sys.stdout.reconfigure(newline='\n'); WT = sys.argv[4] if len(sys.argv) > 4 else 'old'; assert WT in ('old', 'new')
P = [r for r in csv.DictReader(open(sys.argv[1], encoding='utf-8', newline=''), delimiter='\t') if abs(float(r['ratio']) - 1) > 5e-4]
rat = {r['good']: float(r['ratio']) for r in P}; E = (('1790-1800', 1790, 1800), ('1810-1840', 1810, 1840), ('1850-1880', 1850, 1880), ('1890-1950', 1890, 1950))
A = collections.defaultdict(lambda: [0, 0, 0, 0.0, 0.0])
for d, ss in ((sys.argv[2], range(1, 11)), (sys.argv[3], range(11, 21))):
    for s in ss:
        with open(f'{d}/pband_s{s}.tsv', encoding='utf-8-sig', newline='') as f:
            for r in csv.DictReader(f, delimiter='\t'):
                if r['good'] not in rat: continue
                try: v = math.exp(float(r['lnPriceOverRefPlP50Priced']))
                except (ValueError, OverflowError): continue
                if not math.isfinite(v): continue
                for n, a, b in E:
                    if a <= int(r['year']) <= b:
                        k = A[r['good'], n]; w = v / rat[r['good']] if WT == 'old' else v; v = v if WT == 'old' else v * rat[r['good']]; k[0] += 1; k[1] += v > 1.05; k[2] += w > 1.05
                        k[3] += 1 / (1 + (v / 2.5) ** 4); k[4] += 1 / (1 + (w / 2.5) ** 4)
print('財', '新÷旧', '期間', '国×年', '着工の門が開く 旧', '同 新', '調達の門 旧', '同 新', sep='\t')
for g in rat:
    for n, _, _ in E:
        k = A.get((g, n))
        if k: print(g, f'{rat[g]:.3f}', n, k[0], f'{k[1] / k[0]:.3f}', f'{k[2] / k[0]:.3f}', f'{k[3] / k[0]:.3f}', f'{k[4] / k[0]:.3f}', sep='\t')
