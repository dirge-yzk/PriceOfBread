# (1507) c166fb 紙の台本：旗 3 本の焼き込みで、旧の式と新の式が同じ盤面で食い違う数を数える（エンジンを呼ばない・IEEE の倍精度は Python の float と同じ）。
#   python -I -X utf8 scripts/instruments/c166fb/paper_fb.py > measurements/m1507_20261201/paper.txt
import math, random, struct

def bits(x): return struct.pack('<d', x)

random.seed(1507)
# [A] ConvertibilityCoverageBand：旧 1.0 + (full - 1.0) * 1.0 と 新 1.0 + (full - 1.0)。full は Clamp01((cover - lo) / band) の値域 [0, 1] と band ≦ 1e-9 の 1.0。
fulls = [0.0, 1.0, 5e-324, 1e-300, 1e-17, 1.1102230246251565e-16, 0.5, 1.0 - 2.0 ** -53, 2.0 ** -53, 0.1, 0.3, 0.7]
fulls += [random.random() for _ in range(200000)]
fulls += [random.random() * 10.0 ** -random.randint(1, 20) for _ in range(200000)]
lo, hi = 0.25 * 1.3, 0.25 * 1.3 * (1.0 + 0.5)
for _ in range(200000):
    cover = random.random() * 0.6
    fulls.append(min(1.0, max(0.0, (cover - lo) / (hi - lo))))
band = 1.0
diff = sum(1 for f in fulls if bits(1.0 + (f - 1.0) * band) != bits(1.0 + (f - 1.0)))
fold = sum(1 for f in fulls if bits(1.0 + (f - 1.0)) != bits(f))
print('[A] convTarget：盤面 %d 点・旧 1.0+(full-1.0)*1.0 と 新 1.0+(full-1.0) のビットの食い違い %d' % (len(fulls), diff))
print('[A] 参考（入れない形）：full へ畳んだ形とのビットの食い違い %d（0 でない＝畳まない）' % fold)
# [B] MoTrendInitNeedsGdp：旧 trend<=1e-9 and not (flag>0 and not (gdp>1e-9))・新 trend<=1e-9 and gdp>1e-9。旗は 1.0。
flag = 1.0
gdps = [float('nan'), float('inf'), float('-inf'), 0.0, -0.0, -1.0, 1e-9, 1.0000000000000002e-9, 9.999999999999999e-10, 1e-12, 1.0, 1e12]
trends = [0.0, 1e-9, 1.0000000000000002e-9, 5.0, float('nan'), -1.0]
n = bad = 0
print('[B] 真理値表（趨勢・GDP・旧・新）')
for t in trends:
    for g in gdps:
        old = t <= 1e-9 and not (flag > 0 and not (g > 1e-9))
        new = t <= 1e-9 and g > 1e-9
        n += 1; bad += old != new
        if t == 0.0: print('    trend=%r gdp=%r 旧=%s 新=%s' % (t, g, old, new))
print('[B] 盤面 %d 点・食い違い %d（NaN の GDP は旧も新も置かない側）' % (n, bad))
# [C] DomesticServiceMarketRation：旧 not (isDs and flag>0)・foodTier or (isDs and flag>0)／新 not isDs・foodTier or isDs。旗は 1。
flag = 1
n = bad = 0
for isDs in (False, True):
    for food in (False, True):
        n += 2
        bad += (not (isDs and flag > 0)) != (not isDs)
        bad += (food or (isDs and flag > 0)) != (food or isDs)
print('[C] 盤面 %d 点・食い違い %d（bool の項だけ＝浮動小数の式は 1 字も変えない）' % (n, bad))
