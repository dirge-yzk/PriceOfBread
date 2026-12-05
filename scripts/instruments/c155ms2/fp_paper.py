# (1440) c155ms2 紙の台本：×1.0 を積から抜いても倍精度のビットが変わらないことを、旧と新の形を並べて数える（食い違いの数を出す）。
#   形 A（ArmyShape :79・:165・InstrumentsFm :104）：旧 (t*co)*mi ／ 新 t*co        （t=1.0・mi=1.0）
#   形 B（Diplomacy :781）                     ：旧 ((x*co)*mi)*t ／ 新 (x*co)*t   （mi=1.0・t=1.0）
#   mi は旧の式 1.0+(1.0-1.0)*練度 をそのまま計算する（練度は [0,1] と NaN・無限大も置く＝NaN・無限大のときだけ mi が NaN になる）。
import struct, random, math
bits = lambda v: struct.pack('<d', v)
random.seed(1440)
xs = [0.0, -0.0, 1.0, 5e-324, 2.2250738585072014e-308, 1.7976931348623157e308, float('inf'), float('nan'), 0.1, 1/3]
xs += [random.uniform(0, 1e6) for _ in range(20000)] + [math.ldexp(random.random(), random.randint(-1070, 1020)) for _ in range(20000)]
cos = [1.0, 0.5, 0.95, 1.05, 1.5] + [1 + 0.1 * (random.random() - 0.5) for _ in range(50)]
profs = [0.0, 1.0, 0.37, 1e-300] + [random.random() for _ in range(20)]
badA = badB = n = 0
for prof in profs:
    mi = 1.0 + (1.0 - 1.0) * prof
    assert bits(mi) == bits(1.0)
    for co in cos:
        t = 1.0
        if bits((t * co) * mi) != bits(t * co): badA += 1
        for x in xs:
            n += 1
            if bits(((x * co) * mi) * t) != bits((x * co) * t): badB += 1
nanmi = sum(1 for prof in (float('nan'), float('inf')) if math.isnan(1.0 + (1.0 - 1.0) * prof))
print(f'有限の練度：形 A の食い違い {badA}・形 B の食い違い {badB}（比べた組 {n}）')
print(f'練度が NaN・無限大のとき mi が NaN になる数 {nanmi}/2（旧は戦力が NaN・新は有限＝この時だけ形が違う。ArmyProfessionalism は Clamp01×[0,1]×勤務の長さで無限大は出ない・NaN は識字が NaN の時だけ）')
