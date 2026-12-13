# (1849) c252al 削除の束 α の読み手（事前登録の予言と合流の記録の読み）。
# 使い方: python -I -X utf8 read_al.py <腕の生 ins> <基線の生 ins> <種の起点 1 か 11>
#   腕と基線を同じ数え方で並べる（記録だけ・採否の門にしない）。表や列が無いときは〈表なし〉〈列なし〉と書く（例外にしない）。
#   数える物：阿片の産出と需要（nationgood_s・全行の和）・清の阿片の輸入量とイギリスの阿片の輸出量（nationgood_s の crossImportQty・crossExportQty）・
#   緊張の理由 Opium が正の行（tensionwhy_s）・阿片の法の段が 0 でない行（monlaw_s の OpiumPossession・OpiumExport）・阿片の法の段の動き（lawstep_s の axis）・
#   罷業の州がある行と強さの和（dcont_s の strikeRegions・strikeIntensitySum）・窃盗÷所得（region_s の theftPoolPerMonth の和÷earnedPerMonth の和）と窃盗が正の行の割合・
#   表 habitlg_s の行数。
import os, sys

def rows(path):
    with open(path, 'rb') as f:
        h = f.readline().decode('utf-8').rstrip('\r\n').split('\t')
        for ln in f:
            yield h, ln.decode('utf-8').rstrip('\r\n').split('\t')

def fnum(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except ValueError:
        return 0.0

def read(d, sb):
    out = {}
    seeds = range(sb, sb + 10)
    def files(t):
        return [os.path.join(d, '%s_s%d.tsv' % (t, s)) for s in seeds if os.path.exists(os.path.join(d, '%s_s%d.tsv' % (t, s)))]
    # nationgood_s
    fs = files('nationgood')
    if not fs: out['nationgood'] = '表なし'
    else:
        prod = dem = chImp = ukExp = 0.0; n = 0
        for p in fs:
            for h, r in rows(p):
                ix = {c: i for i, c in enumerate(h)}
                if r[ix['good']] != 'アヘン': continue
                n += 1; prod += fnum(r[ix['producedQty']]); dem += fnum(r[ix['demandQty']])
                if r[ix['nation']] == '清': chImp += fnum(r[ix['crossImportQty']])
                if r[ix['nation']] == 'イギリス': ukExp += fnum(r[ix['crossExportQty']])
        out['nationgood'] = 'files=%d opiumRows=%d producedQty=%.6g demandQty=%.6g qingImportQty=%.6g ukExportQty=%.6g' % (len(fs), n, prod, dem, chImp, ukExp)
    # tensionwhy_s
    fs = files('tensionwhy')
    if not fs: out['tensionwhy'] = '表なし'
    else:
        tot = pos = 0; has = True
        for p in fs:
            for h, r in rows(p):
                tot += 1
                if 'Opium' not in h: has = False; continue
                if fnum(r[h.index('Opium')]) > 0: pos += 1
        out['tensionwhy'] = ('files=%d rows=%d opiumPositiveRows=%d' % (len(fs), tot, pos)) if has else ('files=%d rows=%d 列なし(Opium)' % (len(fs), tot))
    # monlaw_s
    fs = files('monlaw')
    if not fs: out['monlaw'] = '表なし'
    else:
        tot = poss = exp = 0; has = True
        for p in fs:
            for h, r in rows(p):
                tot += 1
                if 'OpiumPossession' not in h: has = False; continue
                if fnum(r[h.index('OpiumPossession')]) != 0: poss += 1
                if fnum(r[h.index('OpiumExport')]) != 0: exp += 1
        out['monlaw'] = ('files=%d rows=%d possessionNonzero=%d exportNonzero=%d' % (len(fs), tot, poss, exp)) if has else ('files=%d rows=%d 列なし(OpiumPossession・OpiumExport)' % (len(fs), tot))
    # lawstep_s
    fs = files('lawstep')
    if not fs: out['lawstep'] = '表なし'
    else:
        tot = op = 0
        for p in fs:
            for h, r in rows(p):
                tot += 1
                if r[h.index('axis')] in ('OpiumPossession', 'OpiumExport'): op += 1
        out['lawstep'] = 'files=%d rows=%d opiumAxisRows=%d' % (len(fs), tot, op)
    # dcont_s
    fs = files('dcont')
    if not fs: out['dcont'] = '表なし'
    else:
        tot = sr = 0; si = 0.0; has = True
        for p in fs:
            for h, r in rows(p):
                tot += 1
                if 'strikeRegions' not in h: has = False; continue
                if fnum(r[h.index('strikeRegions')]) > 0: sr += 1
                si += fnum(r[h.index('strikeIntensitySum')])
        out['dcont'] = ('files=%d rows=%d strikeRows=%d strikeIntensitySum=%.6g' % (len(fs), tot, sr, si)) if has else ('files=%d rows=%d 列なし(strikeRegions)' % (len(fs), tot))
    # region_s
    fs = files('region')
    if not fs: out['region'] = '表なし'
    else:
        tot = pos = 0; th = ea = 0.0; has = True
        for p in fs:
            for h, r in rows(p):
                tot += 1
                if 'theftPoolPerMonth' not in h: has = False; continue
                t = fnum(r[h.index('theftPoolPerMonth')]); th += t; ea += fnum(r[h.index('earnedPerMonth')])
                if t > 0: pos += 1
        out['region'] = ('files=%d rows=%d theftShareOfEarned=%.6g theftPositiveRowShare=%.6g' % (len(fs), tot, th / ea if ea > 0 else 0.0, pos / tot if tot else 0.0)) if has else ('files=%d rows=%d 列なし(theftPoolPerMonth)' % (len(fs), tot))
    # habitlg_s
    fs = files('habitlg')
    out['habitlg'] = '表なし' if not fs else 'files=%d rows=%d' % (len(fs), sum(sum(1 for _ in rows(p)) for p in fs))
    return out

def main():
    arm, base, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    a = read(arm, sb); b = read(base, sb)
    print('read_al arm=%s base=%s seeds=%d..%d' % (arm, base, sb, sb + 9))
    for k in ('nationgood', 'tensionwhy', 'monlaw', 'lawstep', 'dcont', 'region', 'habitlg'):
        print('%s\tbase\t%s' % (k, b[k]))
        print('%s\tarm\t%s' % (k, a[k]))

if __name__ == '__main__':
    main()
