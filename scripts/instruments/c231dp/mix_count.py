# (1778) c231dp：州に 1 本の鉱脈を全ての鉱物で分け合う形の混ざりを数える（読むだけ・記録）。
# 使い方：python -I -X utf8 mix_count.py <基線の生 base_ins> [種の数 10]
# prodcap_s{種}.tsv の鉱物の output を州ごとに足し、金と銀を産む州のうち石炭か鉄鉱石も産む州の数と、
# その州が持つ金銀の産出の割合、さらに〈年数で重みづけた州の実効の年数〉（石炭・鉄鉱石を YC 年・他を 100 年）で
# 金銀の産出の重みつきの中央値を出す。
import csv, os, sys, statistics as st
D = sys.argv[1]; NS = int(sys.argv[2]) if len(sys.argv) > 2 else 10
YC = float(sys.argv[3]) if len(sys.argv) > 3 else 1000.0
MIN = {'鉄鉱石', '石炭', '銅鉱', '鉛鉱', '金', '硫黄', '石灰石', '珪砂', '粘土', '原油', 'クロム', '錫鉱', '硝石', '銀'}
AUAG = {'金', '銀'}; CI = {'石炭', '鉄鉱石'}
YEARS = (1790, 1850, 1913)
def f(x):
    try: return float(x)
    except: return 0.0
res = {}; W = {}
for s in range(1, NS + 1):
    R = {}
    with open(os.path.join(D, f'prodcap_s{s}.tsv'), encoding='utf-8') as fh:
        for r in csv.DictReader(fh, delimiter='\t'):
            y = int(r['year'])
            if y not in YEARS or r['good'] not in MIN: continue
            o = f(r['output'])
            if not (o > 0): continue
            d = R.setdefault((y, r['region']), {}); d[r['good']] = d.get(r['good'], 0.0) + o
    for y in YEARS:
        nAu = nMix = 0; auAll = auMix = 0.0; effw = []
        for (yy, reg), d in R.items():
            if yy != y: continue
            au = sum(v for g, v in d.items() if g in AUAG)
            if au <= 0: continue
            nAu += 1; auAll += au
            ci = sum(v for g, v in d.items() if g in CI)
            if ci > 0: nMix += 1; auMix += au
            tot = sum(d.values())
            yrs = sum((YC if g in CI else 100.0) * v for g, v in d.items()) / tot
            effw.append((yrs, au))
        for (yy, reg), d in R.items():
            if yy != y: continue
            tot = sum(d.values()); coal = d.get('石炭', 0.0); au = sum(v for g, v in d.items() if g in AUAG)
            yA = sum((YC if g in CI else 100.0) * v for g, v in d.items()) / tot          # 案 A：埋蔵の重み
            yH = tot / sum(v / (YC if g in CI else 100.0) for g, v in d.items())          # 案 A′：産出の重み（調和）
            for k, w in (('coalA', coal), ('coalH', coal), ('auA', au), ('auH', au)):
                if w > 0: W.setdefault((k, y), []).append((yA if k.endswith('A') else yH, w))
        effw.sort(); tw = sum(w for _, w in effw); c = 0; m = float('nan'); p90 = float('nan')
        for v, w in effw:
            c += w
            if m != m and c >= tw / 2: m = v
            if p90 != p90 and c >= tw * 0.9: p90 = v
        for k, v in (('nAuAg', nAu), ('nMix', nMix), ('auShareMix', auMix / auAll if auAll else float('nan')), ('effYearsMedW', m), ('effYearsP90W', p90)):
            res.setdefault((k, y), []).append(v)
for (k, y), v in sorted(res.items()):
    print(f'{k}\t{y}\tmed={st.median(v):.3g}\tmin={min(v):.3g}\tmax={max(v):.3g}')
def wq(lst, q):
    lst = sorted(lst); t = sum(w for _, w in lst); c = 0
    for v, w in lst:
        c += w
        if c >= t * q: return v
    return float('nan')
for (k, y), lst in sorted(W.items()):
    print(f'eff_{k}	{y}	p10={wq(lst,0.1):.3g}	p50={wq(lst,0.5):.3g}	p90={wq(lst,0.9):.3g}')
