# (1742) c221ac 紙の台本：x*1.0（EraFactor が常に 1.0 だった因子の除去）が、同じ入力で旧と新のビットを変えないことを数える。
#   python -I -X utf8 paper_mul1.py   ＝旧（x*1.0）と新（x）のビットが違う入力の数を出す（予言 0）。
import struct, random, math
random.seed(1742)
def bits(x): return struct.unpack('<Q', struct.pack('<d', x))[0]
xs = [0.0, -0.0, 1.0, -1.0, 5e-324, 1.7976931348623157e308, math.inf, -math.inf, math.nan, 1e-300, 1e300]
for _ in range(200000):
    xs.append(random.uniform(-1e6, 1e6) * 10 ** random.randint(-30, 30))
    xs.append(struct.unpack('<d', struct.pack('<Q', random.getrandbits(64)))[0])
bad = 0
for x in xs:
    old = x * 1.0
    if math.isnan(x):
        if not math.isnan(old): bad += 1
    elif bits(old) != bits(x): bad += 1
print(f'入力 {len(xs)} 件・旧と新のビットが違う件数 {bad}（予言 0）')
