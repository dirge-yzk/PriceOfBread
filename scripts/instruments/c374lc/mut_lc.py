"""(2373) c374lc 突然変異の台本。python -I -X utf8 mut_lc.py <使い捨ての木（この枝の写し）> <出力の表>
1 つずつ入れて DailyGoodsShareTests と HealthcareLiteracyGateTests を回し、赤になった門を事前登録 [6] の予定と比べ、元へ戻す。m1 と m2 は着手前の木の式そのもの。"""
import re, subprocess, sys
T, OUT = sys.argv[1:3]; S = 'PriceOfBread.SimCore/'
E, M, C7, C3 = S + 'Simulation.cs', S + 'Model.cs', S + 'Coefficients.p07_wiring_prewarm.cs', S + 'Coefficients.p03_debt_money.cs'
UNIT = '            unit *= demandGate[id];\n'; HC = '    public double HealthCrowdingBoost'; BR = '(1 + c.HealthcareCapacityBonus * healthcare\n'
INS = '                r.InsuranceCoverage = World.Coef.InsuranceCoverageMax.Value * World.SocialSecurity;'; RG = '    public double HarvestFactor = 1.0;\n    public double LastSubsistenceOutput;\n'
def law(expr): return [(S + 'EconomyStep.cs', UNIT, UNIT + f'            if (id == coef.MedicalGoodId) unit *= {expr};\n'), (E, INS, '                r.SocialSecurity = World.SocialSecurity;\n' + INS), (M, RG, '    public double SocialSecurity;\n' + RG)]
MUT = [
 ('m0 壊さない（対照）', '', []),
 ('m1 薬の必要へ法の倍を戻す（①の着手前の式＝何もしない実装）', 'G1', law('1.0 + region.SocialSecurity * coef.MedicalWelfareBoost') + [(C7, HC, '    public double MedicalWelfareBoost = 2.0;\n' + HC)]),
 ('m2 括弧へ 0.05×充足を戻す（②の着手前の式＝何もしない実装）', 'G2 G3', [(E, BR, '(1 + c.HealthcareCapacityBonus * healthcare + 0.05 * doctorCare\n')]),
 ('m3 重み 1.2 の医療の項も消す', 'G2 G3 T4', [(E, BR, '(1\n')]),
 ('m4 医療の値から社会保障を外す', 'G3 T1 T2 T4', [(E, 'double healthcare = World.SocialSecurity * World.FiscalFundingRatio.Value;', 'double healthcare = 0;')]),
 ('m5 薬の必要が法で減る形（1−社会保障÷2）', 'G1', law('1.0 - region.SocialSecurity / 2')),
]
def gate(name, args):
    if name.startswith('薬の必要は社会保障の法で'): return 'G1'
    if name.startswith('T5_'): return 'G3' if re.search(r'socialSecurity: 1\b', args) else 'G2'
    if re.match(r'T\d_', name): return name[:2]
    return '〔前からの試験〕' + name
F = 'FullyQualifiedName~PriceOfBread.Tests.DailyGoodsShareTests|FullyQualifiedName~PriceOfBread.Tests.HealthcareLiteracyGateTests'
R = ['# (2373) 突然変異の表（使い捨ての写し・DailyGoodsShareTests と HealthcareLiteracyGateTests。門の番は事前登録 measurements/m2373_20261228_prereg_lc.txt の [5]・G2 と G3 は試験 T5 の 2 行ずつ・赤の数は行ごと）']
for name, want, ed in MUT:
    keep = {}
    for f, o, n in ed:
        p = f'{T}/{f}'; b = open(p, 'rb').read(); keep.setdefault(p, b); assert b.count(o.encode()) == 1, (name, f, b.count(o.encode())); open(p, 'wb').write(b.replace(o.encode(), n.encode()))
    try: r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '--filter', F], capture_output=True)
    finally:
        for p, b in keep.items(): open(p, 'wb').write(b)
    s = r.stdout.decode('utf-8', 'replace')
    hits = [gate(m.group(1), m.group(2)) for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.(\w+)(.*)', l))]; red = sorted(set(hits))
    msg = next((s.splitlines()[i + 1].strip() for i, l in enumerate(s.splitlines()) if 'エラー メッセージ' in l), '')
    tail = [l.strip() for l in s.splitlines() if '合計:' in l or 'error CS' in l][-1:]; w = set(want.split())
    verdict = '一致' if set(red) == w and tail and 'error' not in tail[0] else f'違う（予定が緑 {" ".join(sorted(w - set(red))) or "無し"}・予定の外の赤 {" ".join(sorted(set(red) - w)) or "無し"}）'
    R.append(f'{name}\t予定 {want or "無し"}\t赤 {" ".join(f"{g}×{hits.count(g)}" for g in red) or "無し"}\t{verdict}\t{tail[0] if tail else "?"}\t{msg}')
    open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(R) + '\n')
