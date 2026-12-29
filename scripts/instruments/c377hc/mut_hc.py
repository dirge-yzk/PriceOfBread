"""(2385) c377hc 突然変異の台本。python -I -X utf8 mut_hc.py <使い捨ての木（この枝の写し）> <出力の表>
1 つずつ入れて HealthcareLiteracyGateTests を回し、赤になった門を事前登録 [6] の予定と比べ、元へ戻す。m1 は着手前の木の式そのもの（何もしない実装）。"""
import re, subprocess, sys
T, OUT = sys.argv[1:3]; E = 'PriceOfBread.SimCore/Simulation.cs'; C2 = 'PriceOfBread.SimCore/Coefficients.p02_borrow_polity_epidemic.cs'
H = 'double healthcare = c.DoctorHealthcareSubstitute * doctorCare;'; SS = 'World.SocialSecurity * World.FiscalFundingRatio.Value'; HALF = 'c.DoctorHealthcareSubstitute * doctorCare'; BR = '(1 + c.HealthcareCapacityBonus * healthcare\n'
def h(expr): return [(E, H, f'double healthcare = {expr};')]
MUT = [
 ('m0 壊さない（対照）', '', []),
 ('m1 着手前の 3 行を戻す（社会保障の項＋頭打ち＋支え＝何もしない実装）', 'G1 G2 G3 T1 T2 T5', h(f'Math.Max(Math.Min({SS}, doctorCare / 0.5), {HALF})')),
 ('m2 社会保障の項だけを戻す（頭打ち無し）', 'G1 G2 G3 T1 T2 T5', h(f'Math.Max({SS}, {HALF})')),
 ('m3 重み 0.5 を 1.0 に', 'G1 G2 G3 T1 T2 T3 T5', [(C2, 'public double DoctorHealthcareSubstitute = 0.5;', 'public double DoctorHealthcareSubstitute = 1.0;')]),
 ('m4 重み 1.2 の項を消す', 'G2 T5', [(E, BR, '(1\n')]),
 ('m5 支払い率だけを掛ける', 'G1', h(f'{HALF} * World.FiscalFundingRatio.Value')),
 ('m6 括弧へ 0.1×社会保障 を足す（別の口からの近道）', 'G1', [(E, BR, '(1 + c.HealthcareCapacityBonus * healthcare + 0.1 * World.SocialSecurity\n')]),
 ('m7 識字の錠を戻す', 'T1', h(f'Math.Min({HALF}, litSum / pop / 0.6)')),
]
G = {'T4': 'G1', 'T6': 'G2', 'T7': 'G3'}
def gate(name): m = re.match(r'(T\d)_', name); return G.get(m[1], m[1]) if m else name
R = ['# (2385) 突然変異の表（使い捨ての写し・HealthcareLiteracyGateTests だけ。門の番は事前登録 measurements/m2385_20261229_prereg_hc.txt の [5]・G1＝T4 の 5 行・G2＝T6・G3＝T7・赤の数は行ごと）']
for name, want, ed in MUT:
    keep = {}
    for f, o, n in ed:
        p = f'{T}/{f}'; b = open(p, 'rb').read(); keep.setdefault(p, b); assert b.count(o.encode()) == 1, (name, f, b.count(o.encode())); open(p, 'wb').write(b.replace(o.encode(), n.encode()))
    try: r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '--filter', 'FullyQualifiedName~PriceOfBread.Tests.HealthcareLiteracyGateTests'], capture_output=True)
    finally:
        for p, b in keep.items(): open(p, 'wb').write(b)
    s = r.stdout.decode('utf-8', 'replace')
    hits = [gate(m.group(1)) for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.(\w+)', l))]; red = sorted(set(hits))
    msg = [l.strip() for l in s.splitlines() if re.match(r'\s*(Expected|Actual):', l)][:2]
    tail = [l.strip() for l in s.splitlines() if '合計:' in l or 'error CS' in l][-1:]; w = set(want.split())
    verdict = '一致' if set(red) == w and tail and 'error' not in tail[0] else f'違う（予定が緑 {" ".join(sorted(w - set(red))) or "無し"}・予定の外の赤 {" ".join(sorted(set(red) - w)) or "無し"}）'
    R.append(f'{name}\t予定 {want or "無し"}\t赤 {" ".join(f"{g}×{hits.count(g)}" for g in red) or "無し"}\t{verdict}\t{tail[0] if tail else "?"}\t{" ".join(msg)}')
    open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(R) + '\n')
