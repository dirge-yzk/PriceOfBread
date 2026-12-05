# (1625) c189sw §0 の頭の読み（3 の㉔・腕なし・採否に使わない＝記録）：国営の割合の上がりが
#   (i) 国営の着工・完成が増えた道か、(ii) 民間の席が縮み国営の席が傷まずに残った道か、を 10 年ごとに並べる。
#   エンジンの関数を呼ばない。読む表＝fslot_s（年の最初の四半期の州の断面＝scaleSum・builtScaleSum／各四半期の builtUnits・depEstQ）と
#   nation_s（各四半期の stateFacilityStartedCount・stateFacilityCompletedCount）。世界の和（全ての国）。
#   B＝ΣbuiltScaleSum（国営の席）・P＝Σ(scaleSum−builtScaleSum の正の部分)（民間の席）・share＝B÷ΣscaleSum
#   stStart・stDone＝その 10 年（Y−10〜Y−1）の国営の着工・完成の和・pvBuilt＝同じ 10 年の民間の建った単位（fslot builtUnits）の和
#   pvWear＝同じ 10 年の民間の席の傷みの見積り（depEstQ＝(scale−built)×dep×3 の和）
# 使い方: python -I -X utf8 head24.py base=<ins> arm=<ins> <種の起点> <種の終わり>
import sys, csv, statistics, os
kw = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
pos = [a for a in sys.argv[1:] if '=' not in a]
sb, se = int(pos[0]), int(pos[1])
YEARS = list(range(1790, 1951, 10))

def fl(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except ValueError:
        return 0.0

def one(ins, s):
    snap = {}; q0 = {}; flow = {}; yb = {}
    with open(f'{ins}/fslot_s{s}.tsv', encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            y = int(r['year']); q = int(r['quarter'])
            w = ((y // 10) + 1) * 10   # 年 y は窓 w＝次の 10 の倍数（1790〜1799 は 1800）
            d = flow.setdefault(w, {})
            d['pvBuilt'] = d.get('pvBuilt', 0.0) + fl(r['builtUnits'])
            d['pvWear'] = d.get('pvWear', 0.0) + fl(r['depEstQ'])
            q0.setdefault(y, q)
            if q == q0[y]:
                yb[y] = yb.get(y, 0.0) + fl(r['builtScaleSum'])
            if y in YEARS:
                if q == q0[y]:
                    sc = fl(r['scaleSum']); bu = fl(r['builtScaleSum'])
                    a = snap.setdefault(y, [0.0, 0.0, 0.0])
                    a[0] += sc; a[1] += bu; a[2] += max(0.0, sc - bu)
    with open(f'{ins}/nation_s{s}.tsv', encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            y = int(r['year']); w = ((y // 10) + 1) * 10
            d = flow.setdefault(w, {})
            d['stStart'] = d.get('stStart', 0.0) + fl(r['stateFacilityStartedCount'])
            d['stDone'] = d.get('stDone', 0.0) + fl(r['stateFacilityCompletedCount'])
    # Bnoreb＝国営の席の年ごとの増え（負も足す）を月 dep=0.003 で 12 回傷めて積む＝建て直し 0 の下界（席が負になる分は 0 で止める）
    keep = (1.0 - 0.003) ** 12; bn = 0.0; prev = None; bnoreb = {}
    for y in sorted(yb):
        if prev is not None:
            bn = max(0.0, bn * keep + (yb[y] - yb[prev]))
        else:
            bn = yb[y]
        bnoreb[y] = bn; prev = y
    out = {}
    for y in YEARS:
        a = snap.get(y, [0.0, 0.0, 0.0]); d = flow.get(y, {})
        out[y] = {'B': a[1], 'P': a[2], 'share': a[1] / a[0] if a[0] > 0 else float('nan'),
                  'stStart': d.get('stStart', 0.0), 'stDone': d.get('stDone', 0.0),
                  'pvBuilt': d.get('pvBuilt', 0.0), 'pvWear': d.get('pvWear', 0.0),
                  'Bnoreb': bnoreb.get(y, 0.0), 'shareNoreb': bnoreb.get(y, 0.0) / (bnoreb.get(y, 0.0) + a[2]) if bnoreb.get(y, 0.0) + a[2] > 0 else float('nan')}
    return out

KEYS = ('share', 'B', 'P', 'stStart', 'stDone', 'pvBuilt', 'pvWear', 'Bnoreb', 'shareNoreb')
res = {}
for side in ('base', 'arm'):
    ins = kw.get(side)
    if not ins:
        continue
    per = [one(ins, s) for s in range(sb, se + 1) if os.path.exists(f'{ins}/fslot_s{s}.tsv')]
    res[side] = per
    print(f'# {side} {ins} 種 {sb}〜{se}（読めた種 {len(per)}）')
print('side\tkey\t' + '\t'.join(str(y) for y in YEARS))
med = {}
for side, per in res.items():
    for k in KEYS:
        row = []
        for y in YEARS:
            v = statistics.median(p[y][k] for p in per) if per else float('nan')
            med[(side, k, y)] = v
            row.append(f'{v:.4g}')
        print(f'{side}\t{k}\t' + '\t'.join(row))
if 'base' in res and 'arm' in res:
    for k in KEYS:
        row = []
        for y in YEARS:
            b = med[('base', k, y)]; a = med[('arm', k, y)]
            row.append(f'{a / b:.3g}' if b else '―')
        print(f'arm/base\t{k}\t' + '\t'.join(row))
