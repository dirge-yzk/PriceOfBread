# (1585) 合流の記録の台本（hr の v2 の中＝外資の残高の史実の桁を腕の前に置く）：nation_s の capitalAbroad÷nominalGdpPerYear と foreignCapitalIn÷nominalGdpPerYear を
#   年ごと・国ごとの種の中央値で、基準の生と腕の生を並べて出す（その年の 4 四半期の行を全て使う＝ca.py〔v2 の scratch〕と同じ数え方）。記録だけ（門にしない）。
#   使い方: python -I -X utf8 cap_abroad.py <基準の生> <腕の生 か -> <種の起点> <種の数>
import sys, csv, statistics as st
base, arm, sb, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
names = ['イギリス', 'フランス', 'プロイセン', 'ドイツ', 'アメリカ', 'ロシア', '日本', '清']
years = (1820, 1850, 1880, 1913)
def read(d):
    res = {}
    for s in range(sb, sb + n):
        try: f = open(f"{d}/nation_s{s}.tsv", encoding='utf-8')
        except OSError: continue
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        per = {}
        for row in r:
            try: y = int(float(row[ix['year']]))
            except (ValueError, IndexError): continue
            if y not in years or row[ix['nation']] not in names: continue
            g = float(row[ix['nominalGdpPerYear']])
            if g > 0: per.setdefault((row[ix['nation']], y), []).append((float(row[ix['capitalAbroad']]) / g, float(row[ix['foreignCapitalIn']]) / g))
        for k, v in per.items():   # 種ごとにその年の平均 → 種の中央値
            res.setdefault(k, []).append((sum(a for a, _ in v) / len(v), sum(b for _, b in v) / len(v)))
    return res
B = read(base); A = read(arm) if arm != '-' else {}
print('nation\tyear\tnB\tabroadB\tinB\tnA\tabroadA\tinA\tabroadA/B\tinA/B')
def med(v, j): return st.median(x[j] for x in v) if v else float('nan')
for k in sorted(set(B) | set(A), key=lambda k: (names.index(k[0]), k[1])):
    b, a = B.get(k, []), A.get(k, [])
    ab, ib, aa, ia = med(b, 0), med(b, 1), med(a, 0), med(a, 1)
    r1 = aa / ab if b and a and ab != 0 else float('nan'); r2 = ia / ib if b and a and ib != 0 else float('nan')
    print(f"{k[0]}\t{k[1]}\t{len(b)}\t{ab:.3f}\t{ib:.3f}\t{len(a)}\t{aa:.3f}\t{ia:.3f}\t{r1:.3f}\t{r2:.3f}")
