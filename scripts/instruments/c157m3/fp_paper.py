# (1456) c157m3 紙の台本：×1.0（Tech の要素）を積から抜いても倍精度のビットが変わらないことを、旧と新の形を並べて数える（食い違いの数を出す）。
#   形 A（ArmyShape :79・InstrumentsFm :104）：旧 q = 1.0*co        ／ 新 q = co
#   形 A'（ArmyShape :166）                 ：旧 x*(1.0*co)         ／ 新 x*co
#   形 B（Diplomacy :782）                  ：旧 (x*co)*1.0         ／ 新 x*co
#   NaN は〈両方 NaN〉を一致と数える（符号と中身のビットは別に数えて出す）。
import struct, random, math
bits = lambda v: struct.pack('<d', v)
random.seed(1456)
xs = [0.0, -0.0, 1.0, -1.0, 5e-324, 2.2250738585072014e-308, 1.7976931348623157e308, float('inf'), float('-inf'), float('nan'), 0.1, 1/3]
xs += [random.uniform(0, 1e6) for _ in range(20000)] + [math.ldexp(random.random(), random.randint(-1070, 1020)) for _ in range(20000)]
cos = [1.0, 0.5, 0.95, 1.05, 1.5, 0.0, -0.0, 5e-324, float('nan'), float('inf')] + [1 + 0.1 * (random.random() - 0.5) for _ in range(50)]
same = lambda a, b: bits(a) == bits(b) or (math.isnan(a) and math.isnan(b))
badA = badA2 = badB = nanbits = n = 0
t = 1.0
for co in cos:
    if not same(t * co, co): badA += 1
    if math.isnan(co) and bits(t * co) != bits(co): nanbits += 1
    for x in xs:
        n += 1
        if not same(x * (t * co), x * co): badA2 += 1
        if not same((x * co) * t, x * co): badB += 1
        if math.isnan(x * co) and bits((x * co) * t) != bits(x * co): nanbits += 1
print(f"形 A の食い違い {badA}・形 A' の食い違い {badA2}・形 B の食い違い {badB}（比べた組 {n}・結束 {len(cos)} 通り）・NaN の中身のビットの違い {nanbits}")
