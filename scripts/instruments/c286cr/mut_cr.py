# (1989) c286cr 突然変異の台本：使い捨ての木（引数 1）に 1 つずつ変異を当て、ビルドして試験 2 クラスを回し、赤の試験の名を書く。
# 使い方: python -I -X utf8 mut_cr.py <使い捨ての木> <成果物のフォルダ> <出力の表> <実装のコミット>
import sys, subprocess, re, os
T, ART, OUT, IMPL = sys.argv[1:5]
FIS = 'PriceOfBread.SimCore/Fiscal.cs'; INS = 'PriceOfBread.SimCore/Instruments/Instruments.cs'; DIS = 'PriceOfBread.Display/FiscalTables.cs'
def rep(p, old, new):
    p = os.path.join(T, p); b = open(p, 'rb').read(); o = old.encode('utf-8')
    assert b.count(o) == 1, (p, old); open(p, 'wb').write(b.replace(o, new.encode('utf-8')))
def restore_wait():
    d = subprocess.run(['git', '-C', T, 'diff', IMPL + '^', IMPL, '--', FIS, 'PriceOfBread.SimCore/World.cs', 'PriceOfBread.SimCore/Coefficients.p03_debt_money.cs'], capture_output=True).stdout
    subprocess.run(['git', '-C', T, 'apply', '-R'], input=d, check=True)
MUT = [
    ('M1 待ちを戻す（Fiscal・World・係数を旧の字へ）', restore_wait),
    ('M2 切下げゼロの門を外す', lambda: rep(FIS, '                && w.NoDevaluationMonths >= c.CurrencyReformCalmMonths\n', '')),
    ('M3 計器の見分けを常に偽', lambda: rep(INS, 'static bool ReformedThisMonth(World w) => S(w).ReformedNow;', 'static bool ReformedThisMonth(World w) => false;')),
    ('M4 待ちを戻し画面にだけ待ちの門', lambda: (restore_wait(), rep(DIS, '        return !w.OnGoldStandard\n', '        return !w.OnGoldStandard\n            && w.CurrencyReformCooldown <= 0\n'))),
    ('M5 計器の印を月の頭で戻さない', lambda: rep(INS, ' st.ReformedNow = false;\n', '\n')),
    ('M6 画面の釦から記憶の門を外す', lambda: rep(DIS, '            && Fiscal.CurrencyMemoryBroken(w.CumulativeDevaluation, w.NominalGdpPerMonth.Value, c0.CapitalFlightDistrustThreshold)\n', '')),
    # (1989) 追記 2：反証役の指摘〈M4 は M1 と同じ赤＝画面と AI の比べを単独で確かめていない〉への M4'。待ちの欄・減らす・置くは戻すが Fiscal の門と計器の印は新のまま、画面の釦にだけ待ちの門。
    ("M4' 待ちの欄を戻し画面の釦にだけ待ちの門（Fiscal の門と計器は新のまま）", lambda: (restore_wait(),
        rep(FIS, '                && w.FiscalFundingRatio >= c.GoldStandardMinFunding\n                && w.CurrencyReformCooldown <= 0)\n', '                && w.FiscalFundingRatio >= c.GoldStandardMinFunding)\n'),
        rep(FIS, '                w.CurrencyReformCooldown = c.CurrencyReformCooldownMonths;\n', '                w.CurrencyReformCooldown = c.CurrencyReformCooldownMonths;\n                Instruments.CurrencyReformed(w);\n'),
        rep(DIS, '        return !w.OnGoldStandard\n', '        return !w.OnGoldStandard\n            && w.CurrencyReformCooldown <= 0\n'))),
]
if len(sys.argv) > 5: MUT = [m for m in MUT if m[0].startswith(sys.argv[5])]   # 引数 5＝名の頭で絞る（例 "M4'"）
F = 'FullyQualifiedName~CurrencyReformNoWaitTests|FullyQualifiedName~CurrencyMemoryFadeTests'
out = open(OUT, 'wb')
def w(s): out.write((s + '\n').encode('utf-8')); out.flush()
w('突然変異\tビルド\t合計\t赤\t赤の試験')
for name, f in MUT:
    subprocess.run(['git', '-C', T, 'checkout', '--', '.'], check=True)
    f()
    b = subprocess.run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART], cwd=T, capture_output=True)
    if b.returncode != 0:
        w(f'{name}\t失敗\t-\t-\t-'); continue
    r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '--no-build', '--filter', F], cwd=T, capture_output=True)
    s = r.stdout.decode('utf-8', 'replace')
    reds = sorted(set(m.split('.')[-1] for m in re.findall(r'(?:失敗|Failed) (PriceOfBread\.Tests\.[\w.]+)', s)))
    tot = re.search(r'合計:\s*(\d+)', s)
    w(f'{name}\t成功\t{tot.group(1) if tot else "?"}\t{len(reds)}\t{",".join(reds)}')
subprocess.run(['git', '-C', T, 'checkout', '--', '.'], check=True)
out.close()
open(OUT + '.done', 'wb').close()
