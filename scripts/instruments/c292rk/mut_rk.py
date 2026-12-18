# (2022) c292rk の突然変異：使い捨ての木の Catalog.cs か Simulation.cs を 1 つずつ書き換える（バイトで読み書き）。
# 呼び方：python -I -X utf8 scripts/instruments/c292rk/mut_rk.py <木の根> <M1〜M4>
import sys, os
SALT = '        SaltId => "製塩場",\n'
OIL = '        CrudeOilId => "油井",   // 原油は IsMineral に入る＝鉱物の腕より前に置く（(2022) c292rk・台帳 A109）\n'
MIN = '        _ when IsMineral(id) => "鉱山",\n'
M = {
    'M1': ('PriceOfBread.SimCore/Catalog.cs', SALT, ''),                      # 塩の腕を外す
    'M2': ('PriceOfBread.SimCore/Catalog.cs', OIL, ''),                       # 原油の腕を外す
    'M3': ('PriceOfBread.SimCore/Catalog.cs', OIL + MIN, MIN + OIL),          # 原油の腕を鉱物の腕の後ろへ（順の取り違え）
    'M4': ('PriceOfBread.SimCore/Simulation.cs', 'RecipeName = "米の蒸留",', 'RecipeName = "米酒",'),   # 米酒のまま
}
root, k = sys.argv[1], sys.argv[2]
f, a, b = M[k]
p = os.path.join(root, f)
s = open(p, 'rb').read()
crlf = b'\r\n' in s
ab, bb = a.encode('utf-8'), b.encode('utf-8')
if crlf: ab, bb = ab.replace(b'\n', b'\r\n'), bb.replace(b'\n', b'\r\n')
n = s.count(ab)
if n != 1: print(f'{k}: 当たり {n}'); sys.exit(1)
open(p, 'wb').write(s.replace(ab, bb))
print(f'{k}: 書き換えた {f}')
