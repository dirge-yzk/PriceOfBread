# (2297) 突然変異の台本：使い捨ての木で 1 か所ずつ替え、事前登録 [5] の表のクラスだけを回す。
# 呼び方：python -I -X utf8 mut_dep.py <使い捨ての木> <出力> <着手前のコミット> <線のコミット> [名 ...]
import subprocess, sys, re, os
T, OUT, BASE, HEAD = sys.argv[1:5]; only = sys.argv[5:]
S = 'PriceOfBread.SimCore/'
MODEL, SIM, SAVE, ECO, CAT, GJ, MC = S+'Model.cs', S+'Simulation.cs', S+'SaveGame.cs', S+'EconomyStep.cs', S+'Catalog.cs', S+'goods.json', S+'Instruments/InstrumentsMineCap.cs'
D = 'FullyQualifiedName~.MineralDepositTests.'; L = 'FullyQualifiedName~.DepositLaborMonthsTests.'; V = 'FullyQualifiedName~.SaveVersionTests.'
ALL = D+'|'+L
INI = 'Catalog.Goods[p.GoodId].DepositLaborMonths * p.Productivity;'
clay = lambda s: re.sub(r'("name": "粘土",.*?"depositLaborMonths": )0', r'\g<1>5000', s, count=1, flags=re.S)
muts = [
 ('m0', '何も変えない対照', [], ALL+'|'+V),
 ('m1', '初めの量から生産性を落とす', [(MODEL, INI, 'Catalog.Goods[p.GoodId].DepositLaborMonths;')], ALL),
 ('m2', '掘った累計の足し込みを止める', [(SIM, '[k] += p.MadeOutput;', '[k] += 0;')], ALL),
 ('m3', '〈0＝尽きない〉の枝を外す', [(MODEL, 'double frac = ini > 1e-9 ? 1.0 - mined / ini : 1.0;', 'double frac = 1.0 - mined / System.Math.Max(ini, 1e-9);')], ALL),
 ('m4', '印を POBSIM3 に戻す', [(SAVE, '"POBSIM4"', '"POBSIM3"')], V),
 ('m5', '財の数の確かめを外す', [(SAVE, 'if (goods != Catalog.Goods.Length)', 'if (false)')], V),
 ('m6', '経済の能力が品位を読まない', [(ECO, 'Catalog.IsMineral(s.GoodId) ? region.MineralGrade(s, coef) : 1.0;', '1.0;')], ALL),
 ('m7', '粘土の数を 5,000 にする（目録と goods.json）', [(CAT, 'new(ClayId, "粘土",     GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 0)', 'new(ClayId, "粘土",     GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 5000)'), (GJ, clay, None)], ALL),
 ('m8', '初めの量を開いた月に作った量から決める（旧の根）', [(MODEL, 'public double[]? MineralMined;', 'public double[]? MineralMined; public double[]? MutFirst;'),
        (SIM, '(r.MineralMined ??= new double[Region.MineralSlotCount])[k] += p.MadeOutput;', '{ if ((r.MutFirst ??= new double[Region.MineralSlotCount])[k] == 0) r.MutFirst[k] = p.MadeOutput * 1200; (r.MineralMined ??= new double[Region.MineralSlotCount])[k] += p.MadeOutput; }'),
        (MODEL, 'GradeOf(m[k], DepositInitial(p), c)', 'GradeOf(m[k], DepositInitial(p) > 0 ? MutFirst![k] : 0, c)')], ALL),
 ('z0', '着手前の SimCore（品位の口の形だけ合わせる 1 行の足場・式の試験 1 ファイルは外す）', 'BASE', D+'|'+V),
]
def run(a): return subprocess.run(a, cwd=T, capture_output=True, text=True, encoding='utf-8', errors='replace')
def git(*a):
    r = run(['git', *a]); assert r.returncode == 0, r.stderr; return r.stdout
def test(flt):
    r = run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--nologo', '-v', 'q', '--filter', flt, '--logger', 'console;verbosity=normal']); o = r.stdout+r.stderr
    red = {}
    for m in re.finditer(r'^\s*(?:Failed|失敗しました|失敗)\s+PriceOfBread\.Tests\.(\S.*?)\s+\[[^\]]*\]\s*\n(?:.*\n)?\s*(.*)', o, re.M): red.setdefault(m[1], m[2].strip()[:120])
    tail = [l.strip()[:200] for l in o.splitlines() if re.search(r'error CS|Stack overflow|中止|テストの合計数|合格\s*[:：]|失敗\s*[:：]|スキップ\s*[:：]', l)]
    return r.returncode, red, list(dict.fromkeys(tail))[:6], o
git('checkout', '-q', '--detach', HEAD)
with open(OUT, 'a', encoding='utf-8', newline='\n') as f:
    f.write(f'# 線の木 {git("rev-parse", HEAD).strip()}・着手前 {git("rev-parse", BASE).strip()}・台本 scripts/instruments/m2297/mut_dep.py\n')
    for name, what, reps, flt in muts:
        if only and name not in only: continue
        if reps == 'BASE':
            git('checkout', '-q', BASE, '--', 'PriceOfBread.SimCore', 'PriceOfBread.Display', 'PriceOfBread.Tests')
            p = os.path.join(T, MODEL); s = open(p, 'rb').read().decode('utf-8'); a = '    public void EnsureMineralDeposits()'
            assert s.count(a) == 1; open(p, 'wb').write(s.replace(a, '    public double MineralGrade(Producer p, Coefficients c) => MineralGrade(p.GoodId, c);\n'+a).encode('utf-8'))
            git('checkout', '-q', HEAD, '--', 'PriceOfBread.Tests/SaveVersionTests.cs')
            os.remove(os.path.join(T, 'PriceOfBread.Tests/DepositLaborMonthsTests.cs'))
        else:
            for path, a, b in reps:
                p = os.path.join(T, path); s = open(p, 'rb').read().decode('utf-8')
                if b is None: n = a(s); assert n != s, name
                else: assert s.count(a) == 1, (name, s.count(a), a); n = s.replace(a, b)
                open(p, 'wb').write(n.encode('utf-8'))
        rc, red, tail, o = test(flt)
        open(OUT+'.'+name+'.log', 'w', encoding='utf-8').write(o)
        f.write(f'[{name}] {what}  rc={rc}  赤 {len(red)}\n'+''.join(f'    赤 {k} ： {v}\n' for k, v in sorted(red.items()))+''.join(f'    . {x}\n' for x in tail)); f.flush()
        git('reset', '-q', '--hard', HEAD)
    f.write('# 終わり\n')
