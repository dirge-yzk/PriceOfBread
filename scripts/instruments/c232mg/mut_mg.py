# (1781) 突然変異 μ1〜μ3：Region.GradeOf を壊して MineralGradeDerivedTests が赤になることを確かめる（使い捨ての書き換え→戻す）
import subprocess, sys
P = 'PriceOfBread.SimCore/Model.cs'
MUT = {
 'mu1': ('System.Math.Clamp(c.DepositGradeKnee.Value, 1e-6, 1.0)', 'c.DepositGradeKnee.Value'),
 'mu2': ('if (!(grade >= c.DepositGradeFloor && grade <= 1.0)) grade = 1.0;', 'if (!(grade >= c.DepositGradeFloor && grade <= 1.0)) grade = c.DepositGradeFloor;'),
 'mu3': ('double frac = ini > 1e-9 ? dep / ini : 1.0;', 'double frac = ini > 1e-9 ? dep / ini : 0.0;'),
}
name = sys.argv[1]; a, b = MUT[name]
orig = open(P, 'rb').read()
s = orig.decode('utf-8'); assert s.count(a) == 1; open(P, 'wb').write(s.replace(a, b).encode('utf-8'))
try:
    r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c232mg_art', '-nologo', '--filter', 'FullyQualifiedName~MineralGradeDerived'], capture_output=True, text=True)
    print(name, [l for l in r.stdout.splitlines() if '成功!' in l or '失敗!' in l])
finally:
    open(P, 'wb').write(orig)
