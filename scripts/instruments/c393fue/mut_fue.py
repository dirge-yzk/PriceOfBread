# (2449) c393fue 突然変異の台本：使い捨ての木（線のコミットの detached の worktree・名は wt_c393fue_mut）の中だけを書き換え、名指した試験のクラスを回し、木を戻す。
#   python -I -X utf8 mut_fue.py <使い捨ての木> <出力.tsv> [m01 m02 …]
import os, re, subprocess, sys
T, OUT, ONLY = sys.argv[1], sys.argv[2], set(sys.argv[3:])
assert os.path.basename(T.rstrip('/\\')) == 'wt_c393fue_mut', '使い捨ての木の名でない'
C = 'PriceOfBread.SimCore/'; ES, IA = C + 'EconomyStep.cs', C + 'Instruments/InstrumentsArms.cs'
AP = 'PriceOfBread.App/ViewModels/GameViewModel.Politics.cs'
A, S, U = ('PriceOfBread.Tests', 'ArmyFuelShareTests'), ('PriceOfBread.Tests', 'StateClaimAtPriceTests'), ('PriceOfBread.Tests.Ui', 'WarConsumableScreenTests')
AS = ('PriceOfBread.Tests', 'ArmyFuelShareTests', 'StateClaimAtPriceTests')
CAR = 'equipGot += gi == Catalog.AutomobileId ? Math.Min(contrib, want * motorRun) : contrib;'
CLAMP = 'PoliticalQuantities.Clamp01((m.Stock + m.LastProduced) / want)'
RET = 'return Math.Min(StatePriceAfford(region, coef, Catalog.MilitaryAircraftId), ' + CLAMP + ');'
EVEN = 'even = BudgetShare(budget, arms + gate * fuel);'
AIRRET = 'return even * gate <= planes ? new AirArmsPlan(even, even * gate) : new AirArmsPlan(BudgetShare(budget - planes * fuel, arms), planes);'
M = [
 ('m00', '何も変えない対照（Tests）', AS, [], ''),
 ('m00u', '何も変えない対照（Ui）', U, [], ''),
 ('m01', '車両の割合を 1 に固定', AS, [(ES, 'return target > Eps ? PoliticalQuantities.Clamp01(ArmsOnHand(region, Catalog.AutomobileId, target) / target) : 0;', 'return target > Eps ? 1.0 : 0;')], 'F2_ F5_ G7_'),
 ('m02', '機体の割合を 1 に固定', AS, [(ES, RET, 'return 1.0;')], 'F1_ G7_'),
 ('m03', '先月の原油の産出の門を戻す', AS, [(ES, '        if (b < 0) return 0;\n        double target = BaseArmsTarget(', '        if (b < 0 || !(region.Markets[Catalog.CrudeOilId].LastProduced > 0.25 * region.MilitaryScale * coef.MotorFuelRate)) return 0;\n        double target = BaseArmsTarget('),
                                              (ES, '        if (!(want > Eps)) return 0;\n        var m = region.Markets[Catalog.MilitaryAircraftId];', '        if (!(want > Eps) || !(region.Markets[Catalog.CrudeOilId].LastProduced > 0.25 * region.MilitaryScale * coef.AirFuelRate)) return 0;\n        var m = region.Markets[Catalog.MilitaryAircraftId];')], 'F3_ G7_'),
 ('m04', '機体の割合に先月の空軍の充足を使う', A, [(ES, CLAMP, 'PoliticalQuantities.Clamp01(region.MilitaryAirFill)')], 'F6_'),
 ('m05', '燃料の届きを自動車の寄与に掛けない', A, [(ES, CAR, 'equipGot += contrib;')], 'F3_ F4_'),
 ('m06', '燃料の届きを全ての装備に掛ける', A, [(ES, CAR, 'equipGot += contrib * motorRun;')], 'F4_'),
 ('m07', '必要額だけ空軍の割合を掛けない', S, [(ES, 'double fuel = FuelNeedQty(region.MilitaryScale, AirFuelRate(region, coef), PlaneShare(region, coef));', 'double fuel = FuelNeedQty(region.MilitaryScale, AirFuelRate(region, coef), 1.0);')], 'G7_'),
 ('m08', '見積もりだけ車両の割合を掛けない', S, [(ES, 'vehicles = VehicleShare(region, coef, rates);', 'vehicles = 1.0;')], 'G7_'),
 ('m09', '画面だけ割合が 1', U, [(AP, 'vehicles = EconomyStep.VehicleShare(r, c, milRates)', 'vehicles = 1.0'), (AP, 'double planes = EconomyStep.PlaneShare(r, c)', 'double planes = 1.0')], 'G5e_'),
 ('m10', '計器の発注の写しだけ割合が 1', S, [(IA, 'motorRate = motorFull * (double.IsNaN(cars) ? 1.0 : System.Math.Min(1.0, System.Math.Max(0.0, cars / carTarget)));', 'motorRate = motorFull;')], 'G10_'),
 ('m11', '計器の寄与の写しだけ燃料を見ない', S, [(IA, 'contrib = System.Math.Min(contrib, wantPeace * motorRun);', '{ }')], 'G10_'),
 ('m12', '届かない機体の分の燃料も払う', A, [(ES, 'afUse = Math.Min(afGot, airFuelFull * (got / want));', 'afUse = afGot;')], 'F1_ F1c_'),
 ('m13', '空軍の割合から軍用機の値段の門を外す', A, [(ES, RET, 'return ' + CLAMP + ';')], 'F1b_'),
 ('m14', '化学兵器の側にも燃料を掛ける', A, [(ES, '                    else aGot += got;', '                    else aGot += got * airRun;')], 'F3_ F4a_'),
 ('m15', '機体の見込みに先月の産出を読まない', A, [(ES, '(m.Stock + m.LastProduced) / want', 'm.Stock / want')], 'F1d_'),
 ('m16', '届いた燃料を月の頭の必要で割る（0÷0 は 1）', A, [(ES, 'motorFuelFull = FuelNeedQty(region.MilitaryScale, motorRate, 1.0);', 'motorFuelFull = FuelNeedQty(region.MilitaryScale, motorRate, vehicles);')], 'F4b_'),
 ('m17', '払わない原油を在庫へ戻さない', A, [(ES, 'if (back > 0) {', 'if (back < 0) {')], 'F1c_'),
 ('m18', '機体の割合を傷みと 0 戻しの後に読む', A, [(ES, 'airRates, remainingA, planeShare);', 'airRates, remainingA, PlaneShare(region, coef));')], 'F1_ F1d_'),
 ('m19', '供給の不足と予算の不足を掛け合わせる（前半の形）', A, [(ES, EVEN, 'even = BudgetShare(budget, arms + planes * fuel);'), (ES, AIRRET, 'return new AirArmsPlan(even, even * planes);')], 'F10_'),
 ('m20', '燃料の割合を届く見込みで止めない', A, [(ES, AIRRET, 'return new AirArmsPlan(even, even * gate);')], 'F1_ F10_'),
 ('m21', '燃料に要らない予算を機体へ回さない', A, [(ES, 'new AirArmsPlan(BudgetShare(budget - planes * fuel, arms), planes);', 'new AirArmsPlan(even, planes);')], 'F10_'),
 ('m22', '画面だけ燃料に機体の割りを使う', U, [(AP, 'airFuelAfford = planes > 0 ? airPlan.FuelShare / planes : 0.0;', 'airFuelAfford = airPlan.ArmsShare;')], 'G5c_'),
]
def rd(p): return open(os.path.join(T, p), 'rb').read()
def wr(p, b): open(os.path.join(T, p), 'wb').write(b)
rows = []
for k, name, (proj, *cls), edits, want in M:
    if ONLY and k not in ONLY: continue
    keep = {p: rd(p) for p, _, _ in edits}
    try:
        for p, o, n in edits:
            b = rd(p); assert b.count(o.encode()) == 1, f'{k}: {p} に {b.count(o.encode())} 件：{o}'
            wr(p, b.replace(o.encode(), n.encode()))
        r = subprocess.run(['dotnet', 'test', proj, '-c', 'Release', '--nologo', '-v', 'q', '--filter', '|'.join(f'FullyQualifiedName~{c}' for c in cls), '--logger', 'console;verbosity=normal'], cwd=T, capture_output=True)
        t = (r.stdout + r.stderr).decode('utf-8', 'replace')
    finally:
        for p, b in keep.items(): wr(p, b)
    red = sorted(set(re.findall(r'^\s*(?:失敗|Failed) \S*?(?:' + '|'.join(cls) + r')\.(.+?) \[', t, re.M)))
    ok = len(re.findall(r'^\s*(?:成功|Passed) ', t, re.M))
    hit = [w for w in want.split() if any(x.startswith(w) for x in red)]
    if 'error CS' in t or ok + len(red) == 0: v = 'ビルドか走りの失敗'
    elif not edits: v = '緑' if not red else '対照が赤'
    else: v = '赤（予言どおり）' if len(hit) == len(want.split()) else '赤（予言の門の一部だけ）' if red else '緑＝見張れていない'
    rows.append((k, name, '・'.join(cls), want or '-', str(ok), str(len(red)), v, ' ／ '.join(red) or '-')); print('\t'.join(rows[-1][:7]), flush=True)
    with open(OUT, 'w', encoding='utf-8', newline='\n') as h:
        h.write('番号\t突然変異\t試験のクラス\t赤になるはずの門\t成功\t失敗\t判定\t赤になった試験\n'); h.writelines('\t'.join(x) + '\n' for x in rows)
