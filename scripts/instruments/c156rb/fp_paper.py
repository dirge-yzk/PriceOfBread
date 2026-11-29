# (1447) c156rb：紙の台本。maintCostPerUnit の旧の式（旗 1＝railP・locoP が 0）と新の式（cP だけ）のビットの食い違いを数える。
#   旧：cP + railP + MaintLocoRate * locoGate * locoP （railP = locoP = 0.0・locoGate は 0.0 か 1.0）
#   新：cP
# cP＝max(セメントの値段, Eps)＝正の有限。python の float は IEEE754 の倍精度＝C# の double と同じ演算。
import struct, random, math
def bits(x): return struct.unpack('<Q', struct.pack('<d', x))[0]
random.seed(1447)
EPS = 1e-9
xs = [EPS, 5e-324, 2.2250738585072014e-308, 1.0, 0.1, 1e300, 1.7976931348623157e308]
for _ in range(200000):
    xs.append(max(EPS, math.exp(random.uniform(-25, 25))))
    xs.append(max(EPS, struct.unpack('<d', struct.pack('<Q', random.getrandbits(62)))[0]))
bad = 0; n = 0
for cP in xs:
    for rate in (0.5, 0.0, 1.0, 7.25, -0.5):
        for gate in (0.0, 1.0):
            old = cP + 0.0 + rate * gate * 0.0
            n += 1
            if bits(old) != bits(cP): bad += 1
print(f"比べた組 {n}・旧≠新 {bad}")
# 建設の単価：旗 1 では旧も足し算をしていない（if の中）＝式の差なし。
