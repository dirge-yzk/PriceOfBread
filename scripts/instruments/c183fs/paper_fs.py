# (1602) c183fs（(1598) c182fs の台本の写し・式は同じ）紙の台本：工場の器を既定 1 にした時の〈席が縛る割合〉〈席÷人〉〈席の和の年の伸び〉。
# 呼び方：
#   予言（旗 0 の基線の生から席の系列を組む）：python -I -X utf8 paper_fs.py pred <ins の道> <種の起点> <種の終わり> [B]
#   実際（旗 1 の腕の生の scaleSum をそのまま読む）：python -I -X utf8 paper_fs.py arm <ins の道> <種の起点> <種の終わり>
# 読む表は fslot_s<種>.tsv だけ（州×四半期）。エンジンの関数を呼ばない。全て記録（門にしない）。
# 単位（grep で確かめた・07e6e0d15）：
#   旗 1 の Scale＝席の頭数（FactoryEquipment.SlotCapacity＝Scale×λ0÷l×倍率・λ0＝Simulation.SlotLaborPerHead＝7＝人 1 単位の月の労働力・
#   EconomyStep.cs:957 で HeadsLastMonth←Scale）。factoryLayerSize＝工場の労働の層の Pop.Size の和（人の単位・旗 0 の頭数 Size×fraction と同じ単位）。
#   slotsIfPlaced＝Σ HeadsLastMonth×Productivity×l÷λ0（置きの式・旗 0 の頭数から）。
#   (a1) 縛る＝ΣScale ＜ factoryLayerSize（席の頭数が工場の層の人より少ない）。
#   (a2) 縛る＝ΣScale ＜ slotsIfPlaced（席が、今の頭数を旧の規則で置き直した量より少ない＝能力が旧の規則より小さい）。pred だけ（旗 1 では slotsIfPlaced が Scale から作られ意味を失う）。
#   (b) ΣScale÷ΣslotsIfPlaced（指示の定義）・(b') ΣScale÷ΣfactoryLayerSize。
#   (c) ΣScale の年の伸び（10 年の幾何平均）。
# pred の席の系列（州ごと・(1596) の一次の読みに国営の完成を足した形・減価 0）：
#   S＝最初の行の slotsIfPlaced＋Σ builtUnits÷B＋(builtScaleSum−最初の行の builtScaleSum)。DistributeSlots の配りと Retire の置き直しは州の和を変えない（Retire は門の開いた純民間の個体が居れば和を保つ）。
import sys, os, csv, statistics as st

mode, d, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
B = float(sys.argv[5]) if len(sys.argv) > 5 else 12.607374   # FactoryEquipment.SlotBundleCount(既定の係数)＝dotnet fsi で取った値（κ 1.5）
YEARS = list(range(1790, 1950, 10)) + [1950]

def seed_rows(seed):
    p = os.path.join(d, 'fslot_s%d.tsv' % seed)
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r:
            yield int(row[ix['year']]), int(row[ix['quarter']]), row[ix['region']], int(row[ix['nFactories']]), \
                float(row[ix['scaleSum']]), float(row[ix['builtScaleSum']]), float(row[ix['slotsIfPlaced']]), \
                float(row[ix['factoryLayerSize']]), float(row[ix['builtUnits']])

def one(seed):
    first = {}; S = {}; lastQ = {}
    out = {}   # year -> (n, bind1, bind2, sumS, sumSlots, sumLayer, layerBind1)
    maxq = 0.0; nq = 0
    cur_year = None; snap = {}
    rows = list(seed_rows(seed))
    # 年の最後の四半期の州の値を取る
    for (y, q, reg, nf, sc, bs, sl, ly, bu) in rows:
        if mode == 'pred':
            if reg not in first:
                if nf <= 0: continue
                first[reg] = (sl, bs); S[reg] = sl
            prev = S[reg]
            S[reg] = S[reg] + bu / B
            s = first[reg][0] + (S[reg] - first[reg][0]) + (bs - first[reg][1])
            sv = max(s, 0.0)
        else:
            sv = sc; prev = None
        if reg in lastQ and lastQ[reg] > 1.0 and sv > 1.0:
            ratio = sv / lastQ[reg]; nq += 1
            if ratio > maxq: maxq = ratio
        lastQ[reg] = sv
        snap.setdefault(y, {})[reg] = (nf, sv, sl, ly)
    for Y in YEARS:
        m = snap.get(Y)
        if not m: continue
        n = b1 = b2 = 0; sS = sSl = sL = 0.0; lb = 0.0
        for reg, (nf, sv, sl, ly) in m.items():
            if nf <= 0: continue
            n += 1; sS += sv; sSl += sl; sL += ly
            if sv < ly: b1 += 1; lb += ly
            if sv < sl: b2 += 1
        out[Y] = (n, b1 / n if n else float('nan'), b2 / n if n else float('nan'), sS, sSl, sL, lb / sL if sL > 0 else float('nan'))
    return out, maxq, nq

res = {}; mq = {}
for seed in range(s0, s1 + 1):
    res[seed], mq[seed], _ = one(seed)

def band(vals):
    v = [x for x in vals if x == x]
    if not v: return 'nan'
    return '%.4g[%.4g〜%.4g]' % (st.median(v), min(v), max(v))

print('# (1602) c183fs paper_fs.py mode=%s 生=%s 種=%d〜%d B=%.6f' % (mode, d, s0, s1, B))
print('year\tn州\t(a1)縛る州の割合\t(a1w)縛る州の層の重み\t(a2)席＜旧の置き\t(b)ΣS÷ΣslotsIfPlaced\t(b\')ΣS÷Σ層\tΣS\t(c)ΣSの年の伸び（前の行から）')
prevY = None
for Y in YEARS:
    ss = [s for s in res if Y in res[s]]
    if not ss: continue
    g = []
    for s in ss:
        if prevY is not None and prevY in res[s] and res[s][prevY][3] > 0:
            g.append((res[s][Y][3] / res[s][prevY][3]) ** (1.0 / (Y - prevY)) - 1.0)
    print('%d\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s' % (Y, band([res[s][Y][0] for s in ss]), band([res[s][Y][1] for s in ss]), band([res[s][Y][6] for s in ss]),
          band([res[s][Y][2] for s in ss]) if mode == 'pred' else '-', band([res[s][Y][3] / res[s][Y][4] if res[s][Y][4] > 0 else float('nan') for s in ss]),
          band([res[s][Y][3] / res[s][Y][5] if res[s][Y][5] > 0 else float('nan') for s in ss]), band([res[s][Y][3] for s in ss]), band(g) if g else '-'))
    prevY = Y
print('州の席の 1 四半期の伸びの比の最大（S＞1 の行・種ごと）：' + '・'.join('s%d=%.4g' % (s, mq[s]) for s in sorted(mq)))
