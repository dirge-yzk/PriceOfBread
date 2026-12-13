# (1842) c250rs 突然変異の当て方（バイトで読み書き＝改行と BOM を保つ）。呼び方: python -I -X utf8 mut_apply.py <EconomyStep.cs> <mu1|…|mu5>
import sys
p, mu = sys.argv[1], sys.argv[2]
b = open(p, 'rb').read()
HEAD = b'if (SeatZeroOrderOffForTest || !slotsOn || !FactoryEquipment.Eligible(s) || s.Scale != 0 || !(gate > 0) || s.Bankrupt) return -1.0;'
R = {
    # mu1: 席 0 の枝を外す（常に -1＝前の規則）
    'mu1': [(HEAD, b'return -1.0;')],
    # mu2: 門の条件を外す
    'mu2': [(HEAD, HEAD.replace(b' || !(gate > 0)', b''))],
    # mu3: 席 0 の条件を外す
    'mu3': [(HEAD, HEAD.replace(b' || s.Scale != 0', b''))],
    # mu4: 採算を掛けない
    'mu4': [(b'/ FactoryEquipment.RawLabor(s) * boost * profitFactor;', b'/ FactoryEquipment.RawLabor(s) * boost;')],
    # mu5: 非有限の否定形を外す
    'mu5': [(b'return double.IsFinite(v) && v > 0 ? v : 0.0;', b'return v;')],
}
for a, c in R[mu]:
    if b.count(a) != 1: sys.exit(f'{mu}: 当てる所が 1 か所でない {b.count(a)}')
    b = b.replace(a, c)
open(p, 'wb').write(b)
