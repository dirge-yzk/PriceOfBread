"""(2213) c341sb 突然変異の台本（形は c340cs/mut_cs.py の写し）。
使い方：python -I -X utf8 mut_sb.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表>
使い捨ての木へ突然変異を 1 つずつ入れ、SchoolBothTeachTests を回し、赤になった試験の頭の字と文を表に書く。muold は着手前の木に同じ試験を置く（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]
ONLY = sys.argv[5].split(',') if len(sys.argv) > 5 else None   # 名の頭（mu0,mu10）だけを回す（着手前の木は回さない）
S = 'PriceOfBread.SimCore/Simulation.cs'; M = 'PriceOfBread.SimCore/Meritocracy.cs'; E = 'PriceOfBread.SimCore/TechEducation.cs'; C = 'PriceOfBread.Tests/SchoolBothTeachTests.cs'
def rep(*ab):
    def f(s):
        for a, b in ab: assert s.count(a) == 1, (s.count(a), a[:80]); s = s.replace(a, b)
        return s
    return f
CALL = '                SetSchoolRows(r, World.Coef);'
SWAP = '''                foreach (var ep in r.Producers) if (ep.GoodId == Catalog.EducationId && ep.RecipeName.Length == 0) {
                    bool rel = World.EducationLaw == EducationLaw.Religious; int who = rel ? r.ClergyPopIndex : r.TeacherPopIndex;
                    ep.LaborPopIndex = who; ep.OwnerPopIndex = who; ep.Productivity = rel ? World.Coef.ClergyEduProductivity : World.EducationLaw == EducationLaw.None ? 0 : World.Coef.TeacherEduProductivity;
                    ep.Inputs[0] = new Input(rel ? Catalog.PaperId : Catalog.BookId, 0.05); }
                r.Producers.RemoveAll(p => p.RecipeName == ChurchSchoolRecipeName);'''
COL = '        AddAlternateRecipes(producers, coef);   // AddAlternateRecipes〔履歴 Simulation.cs#144〕\n        AddChurchSchool(producers, clergyIdx: 5, coef);\n'
TOL = ('1e-6 * Math.Max(Math.Abs(x), 1e-9)', '0.0')
MUT = [
    ('mu0 対照（字を変えない）', '無し', []),
    ('mu1 月次の差し替えを戻す（1 行を法で替える）', 'ア カ', [(S, rep((CALL, SWAP)))]),
    ('mu2 聖職者の費用を 0.4 に', 'イ ウ', [(S, rep(('SchoolCostPerUnit * c.TeacherEduProductivity / c.ClergyEduProductivity : SchoolCostPerUnit', 'SchoolCostPerUnit : SchoolCostPerUnit')))]),
    ('mu3 昇格の門だけ教師に法の水路を戻す', 'エ', [(M, rep((' || targets[i] == r.TeacherPopIndex ? 1.0 : secular', ' ? 1.0 : secular')))]),
    ('mu4 職探しの門だけ教師に法の水路を戻す', 'エ', [(M, rep(('(target == r.TeacherPopIndex ? 1.0 : secular)', 'secular')))]),
    ('mu5 〈教育なし〉で生産性 0 を戻す', 'カ キ', [(S, rep((CALL, CALL + ' if (World.EducationLaw == EducationLaw.None) foreach (var ep in r.Producers) if (ep.GoodId == Catalog.EducationId) ep.Productivity = 0;')))]),
    ('mu6 出の法の条件を戻す', 'ク', [(M, rep(('if (c.ClergyExitRatePerQuarter.Value > 0 && r.ClergyPopIndex', 'if (c.ClergyExitRatePerQuarter.Value > 0 && w.EducationLaw != EducationLaw.Religious && r.ClergyPopIndex')))]),
    ('mu7 昇格した植民地の州に聖職者の行を足さない', 'ア', [(S, rep((COL, COL.split('\n')[0] + '\n')))]),
    ('mu8 入りの法の門を外す', 'ク', [(M, rep(('if (w.EducationLaw == EducationLaw.Religious && r.ClergyPopIndex', 'if (r.ClergyPopIndex')))]),
    ('mu9 費用を月ごとに割り直す（÷＝の形）', 'イ', [(S, rep(('            p.MarginalCost = church ? ChurchSchoolCost(c) : SchoolCostPerUnit;', '            if (church) p.MarginalCost /= p.Productivity / c.TeacherEduProductivity;')))]),
    ('mu10 2 行を残し、宗教教育で教師・公教育と義務教育で聖職者の生産性を 0 に', 'カ', [(S, rep((CALL, CALL + ' foreach (var ep in r.Producers) if (ep.GoodId == Catalog.EducationId && World.EducationLaw != EducationLaw.None && (ep.LaborPopIndex == r.ClergyPopIndex) != (World.EducationLaw == EducationLaw.Religious)) ep.Productivity = 0;')))]),
    ('ct1 対照：識字の速さを法で同じにし (カ) の幅を 0 に', '無し', [(E, rep(('LiteracyRate(w.EducationLaw)', 'LiteracyRate(EducationLaw.Public)'))), (C, rep(TOL))]),
    ('ct2 対照：(カ) の幅だけ 0 に', 'カ', [(C, rep(TOL))]),
]
def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))
def run(tree, art):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode:
        o = b.stdout.decode('utf-8', 'replace'); return 'ビルド失敗', '', '\n'.join(sorted({l[:250] for l in o.splitlines() if 'error' in l})[:3])
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', 'FullyQualifiedName~PriceOfBread.Tests.SchoolBothTeachTests.'], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace'); red = {}
    for m in re.finditer(r'失敗 PriceOfBread\.Tests\.SchoolBothTeachTests\.([^\s\[]+?)(\([^\n]*?\))? \[[^\n]*\n\s*エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,4})', o):
        red[m[1][:14] + (m[2] or '')] = ' '.join(x.strip() for x in m[3].splitlines())[:230]
    tail = [l.strip() for l in o.splitlines() if '合計:' in l]
    return ' '.join(sorted({k[0] for k in red})) or '無し', (tail or ['?' + o[-300:]])[-1], '\n'.join(f'{k}：{v}' for k, v in sorted(red.items()))
rows = []
for name, want, fs in MUT:
    if ONLY and name.split()[0] not in ONLY: continue
    src = {f: rd(T + '/' + f) for f, _ in fs}
    try:
        for f, g in fs: wr(T + '/' + f, g(src[f]))
        r = run(T, ART + '/m')
    finally:
        for f in src: wr(T + '/' + f, src[f])
    rows.append((name, want) + r); print(name, '｜予言', want, '｜見た', r[0], r[2] if 'ビルド' in r[0] else '', flush=True)
if not ONLY:
    wr(OLD + '/' + C, rd(T + '/' + C)); r = run(OLD, ART + '/o')
    rows.append(('muold 着手前のコミット（何もしない実装）', 'ア ウ エ カ キ ク') + r); print(rows[-1][:3], flush=True)
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t予言の赤が全部あるか\t件数\n')
    for r in rows: w.write('\t'.join([r[0], r[1], r[2], 'はい' if (r[1] == r[2] if r[1] == '無し' else set(r[1].split()) <= set(r[2].split())) else 'いいえ', r[3]]) + '\n')
    w.write('\n赤の文（試験ごとに 1 件）\n')
    for r in rows: w.write('## ' + r[0] + '\n' + r[4] + '\n')
