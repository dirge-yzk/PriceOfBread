# (2445) c392ps 突然変異の台本：使い捨ての木（線のコミットの detached の worktree）の中だけを書き換え、名指した試験のクラスを回し、木を戻す。
#   python -I -X utf8 mut_ps.py <使い捨ての木> <出力.tsv> [m01 m02 …]
import os, re, subprocess, sys
T, OUT, ONLY = sys.argv[1], sys.argv[2], set(sys.argv[3:])
assert os.path.basename(T.rstrip('/\\')) == 'wt_c392ps_mut', '使い捨ての木の名でない'
C = 'PriceOfBread.SimCore/'; FI, ES, IN, IA = C + 'Fiscal.cs', C + 'EconomyStep.cs', C + 'Instruments/Instruments.cs', C + 'Instruments/InstrumentsArms.cs'
AP = 'PriceOfBread.App/ViewModels/GameViewModel.Politics.cs'
NEW, UI = ('PriceOfBread.Tests', 'StateClaimAtPriceTests'), ('PriceOfBread.Tests.Ui', 'WarConsumableScreenTests')
MED = 'r.Markets[g].Price * (1 + (mono + dist)) * insure'
M = [
 ('m00', '何も変えない対照（Tests）', NEW, [], ''),
 ('m00u', '何も変えない対照（Ui）', UI, [], ''),
 ('m01', '教育の値段を参照の値段へ', NEW, [(FI, 'return m.Price * Math.Min(r.CompulsoryEduFunding', 'return Catalog.RefPrices[Catalog.EducationId] * Math.Min(r.CompulsoryEduFunding')], 'G1_'),
 ('m02', '欲しい量の側だけ家計の分を引かない', NEW, [(FI, 'Math.Max(0, need - bought)', 'Math.Max(0, need)')], 'G3_'),
 ('m03', '売れる量の側だけ家計の分を引かない', NEW, [(FI, 'Math.Max(0, m.LastProduced - bought)', 'Math.Max(0, m.LastProduced)')], 'G3_ G5_'),
 ('m04', '在庫を足す', NEW, [(FI, 'Math.Max(0, m.LastProduced - bought)', 'Math.Max(0, m.Stock + m.LastProduced - bought)')], 'G3_'),
 ('m05', '薬の流通の上乗せを落とす', NEW, [(FI, MED, MED.replace('(mono + dist)', 'mono'))], 'G4_ G5b_'),
 ('m06', '薬の専売の上乗せを落とす', NEW, [(FI, MED, MED.replace('(mono + dist)', 'dist'))], 'G4_'),
 ('m07', '教育と薬を先月の率で割り戻す', NEW, [(FI, '+ EducationClaim(w, r) + MedicineClaim(w, r) ', '+ regrow * (EducationClaim(w, r) + MedicineClaim(w, r)) ')], 'G8_'),
 ('m08', '輜重の燃料を見積もりから外す', NEW, [(ES, 'if (FuelNeedQty(region, fuelRate, crudeMade) > 0)', 'if (FuelNeedQty(region, fuelRate, crudeMade) < 0)')], 'G6a_ G6b_ G7_'),
 ('m09', '空軍の燃料を必要額から外す', NEW, [(ES, 'if (fuel > 0) need += fuel', 'if (fuel < 0) need += fuel')], 'G7_'),
 ('m10', '発注の門だけ今月の産出へ戻す', NEW, [(ES, 'if (FuelNeedQty(region, motorRate, crudePrev) > 0)', 'if (FuelNeedQty(region, motorRate, produced[Catalog.CrudeOilId]) > 0)'),
                                            (ES, 'airFuelNeed = FuelNeedQty(region, AirFuelRate(region, coef), crudePrev);', 'airFuelNeed = FuelNeedQty(region, AirFuelRate(region, coef), produced[Catalog.CrudeOilId]);')], 'G7b_'),
 ('m11', '計器の請求の写しだけ先月の払いのまま', NEW, [(IN, '+= Fiscal.EducationClaim(w, r);', '+= regrow * Math.Max(0, r.StateSpent[(int)TreasuryCat.Education]);'), (IN, '+= Fiscal.MedicineClaim(w, r);', '+= regrow * Math.Max(0, r.StateSpent[(int)TreasuryCat.Welfare]);')], 'G9_'),
 ('m12', 'armsfill の写しから燃料を外す', NEW, [(IA, 'needCost += scalePeace * fuel; warCost += (scale - scalePeace) * fuel;', '')], 'G10_'),
 ('m13', '兵士の層も教育の必要に数える', NEW, [(FI, 'foreach (var p in r.Pops) if (!p.IsSoldier) need += EconomyStep.SchoolNeed', 'foreach (var p in r.Pops) need += EconomyStep.SchoolNeed')], 'G1_ G3_'),
 ('m14', '画面だけ燃料の無い割り', UI, [(AP, '0, crudeMade).EstCost, crudeMade);', '0, 0).EstCost, 0);')], 'G5c_'),
 ('m15', '先月の産出の控えを取らない（燃料を買わない）', NEW, [(ES, 'double crudePrev = CrudeMade(region);', 'double crudePrev = 0;')], 'G7_ G7b_'),
 ('m16', '輜重の燃料の率から自動車の解禁度を外す', NEW, [(ES, 'coef.MotorFuelRate * Discovery.GoodGate(region, Catalog.AutomobileId);', 'coef.MotorFuelRate;')], 'G11_ G10_'),
 ('m17', '空軍の燃料の率から軍用機の解禁度を外す', NEW, [(ES, 'coef.AirFuelRate * Discovery.GoodGate(region, Catalog.MilitaryAircraftId);', 'coef.AirFuelRate;')], 'G11_'),
 ('m18', '画面だけ解禁度を通さない', UI, [(AP, 'motorRate = EconomyStep.MotorFuelRate(r, c)', 'motorRate = c.MotorFuelRate'), (AP, 'EconomyStep.AirFuelRate(r, c)', 'c.AirFuelRate')], 'G5d_'),
 ('m19', 'armsfill の写しだけ解禁度を通さない', NEW, [(IA, 'c.MotorFuelRate * Discovery.GoodGate(cap, Catalog.AutomobileId);', 'c.MotorFuelRate;')], 'G10_'),
]
def rd(p): return open(os.path.join(T, p), 'rb').read()
def wr(p, b): open(os.path.join(T, p), 'wb').write(b)
rows = []
for k, name, (proj, cls), edits, want in M:
    if ONLY and k not in ONLY: continue
    keep = {p: rd(p) for p, _, _ in edits}
    try:
        for p, o, n in edits:
            b = rd(p); assert b.count(o.encode()) == 1, f'{k}: {p} に {b.count(o.encode())} 件：{o}'
            wr(p, b.replace(o.encode(), n.encode()))
        r = subprocess.run(['dotnet', 'test', proj, '-c', 'Release', '--nologo', '-v', 'q', '--filter', f'FullyQualifiedName~{cls}', '--logger', 'console;verbosity=normal'], cwd=T, capture_output=True)
        t = (r.stdout + r.stderr).decode('utf-8', 'replace')
    finally:
        for p, b in keep.items(): wr(p, b)
    red = sorted(set(re.findall(r'^\s*(?:失敗|Failed) \S*?' + cls + r'\.(.+?) \[', t, re.M)))
    ok = len(re.findall(r'^\s*(?:成功|Passed) ', t, re.M))
    hit = [w for w in want.split() if any(x.startswith(w) for x in red)]
    if 'error CS' in t or ok + len(red) == 0: v = 'ビルドか走りの失敗'
    elif not edits: v = '緑' if not red else '対照が赤'
    else: v = '赤（予言どおり）' if len(hit) == len(want.split()) else '赤（予言の門の一部だけ）' if red else '緑＝見張れていない'
    rows.append((k, name, cls, want or '-', str(ok), str(len(red)), v, ' ／ '.join(red) or '-')); print('\t'.join(rows[-1][:7]), flush=True)
    with open(OUT, 'w', encoding='utf-8', newline='\n') as h:
        h.write('番号\t突然変異\t試験のクラス\t赤になるはずの門\t成功\t失敗\t判定\t赤になった試験\n'); h.writelines('\t'.join(x) + '\n' for x in rows)
