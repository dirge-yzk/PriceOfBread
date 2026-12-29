"""fx/doctor 突然変異の台本。python -I -X utf8 mut_doctor.py <使い捨ての木（この枝の写し）> <出力の表> [番号の並び 例 0,1,2]
1 つずつ入れて、診療の試験 3 組を回し、赤になった試験が予定（事前登録 measurements/doctor_20261229_prereg.txt [3]）を含むかを見て、元へ戻す。"""
import re, subprocess, sys, os
T, OUT = sys.argv[1:3]; S = 'PriceOfBread.SimCore/'; SIM = S + 'Simulation.cs'; CAT = S + 'Catalog.cs'; SAV = S + 'SaveGame.cs'
TERM = 'double healthcare = CareTerm(World, out long careSeen);'; GAIN = 'gain += o * Catalog.CareCapacityGain(p.RecipeName);'; ROW = '("消毒の診療", [I(MedicineId, 0.10), I(SoapId, 0.05)], 0.6),'
MUT = [
 ('壊さない（対照）', '', []),
 ('昔の診療の効きを 0.6 に', 'T3 T4', [(CAT, 'return r.CapacityGain;\n        return 0;', 'return r.CapacityGain;\n        return 0.6;')]),
 ('前の項 0.6×充足 を戻す', 'T1 T3 T4', [(SIM, TERM, 'long careSeen = 0; double healthcare = 0.6 * doctorCare;')]),
 ('消毒の診療の効きを 1.2 に', 'T2 T4 T8', [(CAT, ROW, ROW.replace('0.6)', '1.2)'))]),
 ('効きを〈知っているか〉から読む', 'T3 T4', [(SIM, TERM, 'long careSeen = 0; double healthcare = World.Discovered[Catalog.DiscoveryRowNamed("細菌学")] ? 0.6 * doctorCare : 0;')]),
 ('国の平均の効きを国の平均の充足に掛ける', 'T4', [(SIM, TERM, 'long careSeen = 0; double gm = 0, gg = 0; foreach (var gr in World.Regions) foreach (var gp in gr.Producers) if (gp.GoodId == Catalog.HealthcareId) { gm += gp.MadeOutput; gg += gp.MadeOutput * Catalog.CareCapacityGain(gp.RecipeName); } double healthcare = gm > 0 ? gg / gm * doctorCare : 0;')]),
 ('退場の行を消す', 'T5 T5b', [(CAT, '        (HealthcareId, "", HealthcareId, "消毒の診療"),', '        //')]),
 ('新しい作り手の始まりの規模を 1 に', 'T6 T6b', [(SIM, 'Output = 0, Scale = 0, MarginalCost = CareCostPerUnit', 'Output = 0, Scale = 1, MarginalCost = CareCostPerUnit')]),
 ('消毒の診療の石鹸を消す', '盤4 盤5 盤6 盤7', [(CAT, ROW, ROW.replace(', I(SoapId, 0.05)', ''))]),
 ('昔の診療へ石鹸を戻す', '盤1 盤3 盤4', [(S + 'goods.json', None, None)]),
 ('項へ社会保障を足す', 'T8', [(SIM, TERM, 'double healthcare = CareTerm(World, out long careSeen) + 0.1 * World.SocialSecurity;')]),
 ('項へ識字の錠を足す', 'T8', [(SIM, TERM, 'double healthcare = Math.Min(CareTerm(World, out long careSeen), litSum / pop / 0.6);')]),
 ('作り手の名を保存で落とす', 'T9', [(S + 'Model.cs', '    public string RecipeName = "";', '    [System.NonSerialized] public string RecipeName = "";')]),
 ('1 国だけの構築の道から消毒の診療を外す', 'T6b', [(SIM, '        AddCareRecipes(producers, doctorIdx: 8);\n        return [new Region', '        return [new Region')]),
 ('計画が前の月の届きを読まない', '盤6', [(S + 'EconomyStep.cs', 'double target = s.Capacity * s.LastInputFill * profitFactor;', 'double target = s.Capacity * profitFactor;')]),
 ('知らない国でも州の作り手を 1 周する', 'T10', [(SIM, 'if (!CareOpen(w)) return 0;', '')]),
 ('効きの周を計算量の台帳に数えない', 'T10', [(SIM, 'World.Cost[CostLedger.GdpScans] += careSeen;', '_ = careSeen;')]),
]
def edit(b, f, o, n):
    if o is not None: assert b.count(o.encode()) == 1, (f, o, b.count(o.encode())); return b.replace(o.encode(), n.encode())
    s = b.decode('utf-8'); i = s.index('"name": "医療"'); j = s.index('"qtyPerOutput": 0.1', i); k = s.index('}', j) + 1   # 財の表の医療の行の、最後の材料の後へ石鹸
    assert j - i < 600; return (s[:k] + ',\n      { "goodId": %d, "qtyPerOutput": 0.05 }' % SOAP + s[k:]).encode('utf-8')
SOAP = int(re.search(r'const int SoapId = (\d+);', open(f'{T}/{CAT}', encoding='utf-8').read())[1])
F = '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + c for c in ('HealthcareLiteracyGateTests', 'DoctorMaterialTests', 'ServiceDiscoveryGateTests'))
sel = [int(x) for x in sys.argv[3].split(',')] if len(sys.argv) > 3 else range(len(MUT))
for i in sel:
    name, want, ed = MUT[i]; keep = {}
    for f, o, n in ed:
        p = f'{T}/{f}'; b = open(p, 'rb').read(); keep.setdefault(p, b); open(p, 'wb').write(edit(b, f, o, n))
    try: r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '--filter', F], capture_output=True)
    finally:
        for p, b in keep.items(): open(p, 'wb').write(b)
    s = r.stdout.decode('utf-8', 'replace'); hits = [m.group(1) for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.([^\s_]+)', l))]; red = sorted(set(hits))
    tail = [l.strip() for l in s.splitlines() if '合計:' in l or 'Total:' in l or 'error CS' in l][-1:]; w = set(want.split()); ok = tail and 'error' not in tail[0] and (w <= set(red) if w else not red)
    line = f'm{i} {name}\t予定 {want or "無し"}\t赤 {" ".join(f"{g}×{hits.count(g)}" for g in red) or "無し"}\t{"予定どおり" if ok else "違う"}\t{tail[0] if tail else "?"}'
    print(line, flush=True); open(OUT, 'a', encoding='utf-8', newline='\n').write(line + '\n')
