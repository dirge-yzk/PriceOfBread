# (1799) 合流の記録だけの読み（門にしない・表を読むだけ・エンジンの関数を呼ばない）。c237sq の反証役 v・v2 の中と低への答え（結果の前に書いた）。
#   gdp  : 名目 GDP が正でない人口 10 千人以上の国が 4 四半期以上続く区間（m808/gdp_zero10.py と同じ数え方・系列の最初の 4 行を除く）を、
#          全ての区間について始まりの年 <=1785 と >=1786 に分けて数える（gdp_zero10.py は上位 8 本だけ年を出す）。
#   pband: pband_s の最初の年（10 年ごとの表＝1790）と最後の年で、lnPriceOverRefPlP50 < ln 0.1（値段が参照の 1/10 未満）の財×国の行を数える。
#   使い方: python -X utf8 -I rec_split.py gdp 名前=ins ... / python -X utf8 -I rec_split.py pband 名前=ins ...
import csv, sys, glob, os, math
sys.stdout.reconfigure(encoding='utf-8')
mode = sys.argv[1]
for arg in sys.argv[2:]:
    k, d = arg.split('=', 1)
    if mode == 'gdp':
        early = late = 0
        for f in sorted(glob.glob(os.path.join(d, 'nation_s*.tsv'))):
            r = csv.reader(open(f, encoding='utf-8'), delimiter='\t'); h = next(r)
            iy, inn, ig, ip = h.index('year'), h.index('nation'), h.index('nominalGdpPerYear'), h.index('populationK')
            seq = {}
            for row in r:
                seq.setdefault(row[inn], []).append(row)
            for nm, rs in seq.items():
                cur = []
                runs = []
                for i, row in enumerate(rs):
                    try: g = float(row[ig]); p = float(row[ip])
                    except ValueError: g, p = float('nan'), 0.0
                    if i >= 4 and p >= 10 and not (g > 0): cur.append(row)
                    else:
                        if len(cur) >= 4: runs.append(cur[0][iy])
                        cur = []
                if len(cur) >= 4: runs.append(cur[0][iy])
                for y in runs:
                    if float(y) < 1786: early += 1
                    else: late += 1
        print(f'{k}: 区間 {early + late}・始まり<=1785 {early}・始まり>=1786 {late}')
    elif mode == 'pband':
        lo = math.log(0.1); first = last = 0; nf = nl = 0
        for f in sorted(glob.glob(os.path.join(d, 'pband_s*.tsv'))):
            r = csv.reader(open(f, encoding='utf-8'), delimiter='\t'); h = next(r)
            iy, ip = h.index('year'), h.index('lnPriceOverRefPlP50')
            rows = list(r)
            ys = sorted({float(x[iy]) for x in rows})
            y0, y1 = ys[0], ys[-1]
            for x in rows:
                y = float(x[iy])
                try: v = float(x[ip])
                except ValueError: continue
                if y == y0:
                    nf += 1; first += v < lo
                if y == y1:
                    nl += 1; last += v < lo
        print(f'{k}: 1790（最初の年）参照の1/10未満 {first}／{nf} 行・最後の年 {last}／{nl} 行')
