"""(2228) c344li 突然変異の台本。
使い方：python -I -X utf8 mut_li.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表>
使い捨ての木の SimCore へ突然変異を 1 つずつ入れ、門の試験（AbsorptionLiteracyOnlyTests の 12 本と廃止の名簿の 2 本）だけを回し、赤になった試験の組を予言と突き合わせる。
muold は着手前の木に同じ試験を置く（引数 avgLiteracy は旧の木に無いので、渡す字だけを外す）。"""
import os, re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]; ONLY = sys.argv[5].split(",") if len(sys.argv) > 5 else None   # 例 mu0,mu1（muold は回さない）
S = 'PriceOfBread.SimCore/'
TE, ES, CM, SI, WO = (S + x + '.cs' for x in ('TechEducation', 'EconomyStep', 'CapitalMarket', 'Simulation', 'World'))
X = 'PriceOfBread.Tests/AbsorptionLiteracyOnlyTests.cs'; R = 'PriceOfBread.Tests/RetiredNameRosterTests.cs'
NAMES = {'G1_吸収は報道と教育の法のどの段でも同じ(teaching: False)': 'G1吸収無', 'G1_吸収は報道と教育の法のどの段でも同じ(teaching: True)': 'G1吸収有',
         'G1_州の建設の望みは報道と教育の法のどの段でも全ビット同じ(teaching: False)': 'G1望み無', 'G1_州の建設の望みは報道と教育の法のどの段でも全ビット同じ(teaching: True)': 'G1望み有',
         'G1_外国資本の余地は報道と教育の法のどの段でも全ビット同じ(teaching: False)': 'G1余地無', 'G1_外国資本の余地は報道と教育の法のどの段でも全ビット同じ(teaching: True)': 'G1余地有',
         'G1_双子の国は法だけの違いでは外資が流れず識字の違いでは流れる': 'G1双子', 'G2G3_吸収は識字に比例し識字0で0_識字が立てば戻る': 'G2吸収',
         'G2G3_州の建設の望みは識字の倍だけ増え識字0でも半分で残る': 'G2望み', 'G2G3_外国資本の余地は識字の倍だけ増え識字0でも半分で残る': 'G2余地',
         'G4_渡した平均の識字で州の望みが決まる': 'G4引数', 'G4_月の締めは国の平均の識字を州の投資へ渡す': 'G4月',
         '投資の吸収の法の表とエリートの欄が型に戻っていない': 'G5型', '廃止した名を読む行の数は名簿の許可表のとおり': 'G5走査'}
ALL = list(NAMES.values())
PR = '({w}.Censorship switch {{ CensorshipLaw.FreePress => 1.0, CensorshipLaw.Censorship => 0.75, _ => 0.5 }})'
AB = '        => PoliticalQuantities.Clamp01((avgLiteracy ?? PoliticalQuantities.AvgLiteracy(w)) / c.EliteForFullTech);\n'
EC = 'TechEducation.AbsorptionOf(world, coef, avgLiteracy);'; CC = 'TechEducation.AbsorptionOf(w[i], c);'
FIELD = (WO, '    public CensorshipLaw Censorship { get; internal set; }', '    public double ChannelMu { get; internal set; } = 1.0;\n    public CensorshipLaw Censorship { get; internal set; }')
USE = (TE, AB, AB.replace('AvgLiteracy(w))', 'AvgLiteracy(w)) * w.ChannelMu'))
GROW = '    public static void GrowLiteracy(World w, Coefficients c)\n    {\n'
def chan(expr):
    return (TE, GROW, GROW + '        { double sec = 0, tot = 0; foreach (var r0 in w.Regions) foreach (var p0 in r0.Producers) if (p0.GoodId == Catalog.EducationId) { tot += p0.MadeOutput; if (p0.LaborPopIndex >= 0 && p0.LaborPopIndex == r0.TeacherPopIndex) sec += p0.MadeOutput; }\n'
            + '          double mul = w.EducationLaw switch { EducationLaw.Religious => 0.1, EducationLaw.Public => 1.0, EducationLaw.Compulsory => 1.2, _ => 0.0 }; w.ChannelMu = ' + expr + '; }\n')
MUT = [('mu0 対照（字を変えない）', [], []),
       ('mu1 吸収に報道の表を掛け戻す', [(TE, AB, AB.replace('.EliteForFullTech);', '.EliteForFullTech) * ' + PR.format(w='w') + ';'))], [n for n in ALL if n[:2] in ('G1', 'G2', 'G4')]),
       ('mu2 教育の法の倍を戻す（識字の段が書く状態・産出の無い盤だけ）', [FIELD, USE, chan('tot <= 1e-9 ? mul : 1.0')], ['G1吸収無', 'G1望み無', 'G1余地無', 'G2吸収']),
       ('mu3 教師の取り分の水路を戻す（識字の段が書く状態・産出の有る盤だけ）', [FIELD, USE, chan('tot <= 1e-9 ? 1.0 : (sec + (tot - sec) * Math.Min(1.0, mul)) / tot')], ['G1吸収有', 'G1望み有', 'G1余地有', 'G1双子', 'G2望み', 'G2余地', 'G4引数', 'G4月']),
       ('mu4 報道の表を国内の建設の側だけに戻す', [(ES, EC, EC[:-1] + ' * ' + PR.format(w='world') + ';')], ['G1望み無', 'G1望み有', 'G2望み', 'G4引数', 'G4月']),
       ('mu5 報道の表を外国資本の側だけに戻す', [(CM, CC, CC[:-1] + ' * ' + PR.format(w='w[i]') + ';')], ['G1余地無', 'G1余地有', 'G1双子', 'G2余地']),
       ('mu6 識字の項を定数（吸収 0.5）にする', [(TE, AB, '        => 0.5;\n')], ['G1双子', 'G2吸収', 'G2望み', 'G2余地', 'G4引数']),
       ('mu7 EconomyStep が引数を読まずその場で出す', [(ES, EC, 'TechEducation.AbsorptionOf(world, coef);')], ['G4引数']),
       ('mu8 Simulation が識字 0 を渡す', [(SI, 'World.Bank, World, avgLiteracy);', 'World.Bank, World, 0.0);')], ['G4月']),
       ('mu9 World にエリートの欄を戻す', [(WO, FIELD[1], '    public double Elite { get; internal set; }\n' + FIELD[1])], ['G5型', 'G5走査'])]
def rd(p): return open(p, 'rb').read()
def run(tree, art):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode: return None, b.stdout.decode('utf-8', 'replace')[-900:], ''
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter',
                        'FullyQualifiedName~AbsorptionLiteracyOnlyTests.|FullyQualifiedName~RetiredNameRosterTests.投資の吸収|FullyQualifiedName~RetiredNameRosterTests.廃止した名を読む行', '--logger', 'console;verbosity=normal'], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace'); red = []; green = []
    for l in o.splitlines():
        m = re.match(r'\s*(成功|失敗) PriceOfBread\.Tests\.\w+?Tests\.(.+?) \[', l)
        if m: (red if m[1] == '失敗' else green).append(NAMES[m[2]])
    msgs = [' '.join(x.split()) for x in re.findall(r'エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,3})', o)]
    if len(red) + len(green) != len(ALL): return None, f'数が合わない {len(red)}+{len(green)}\n' + o[-900:], ''
    return red, f'赤 {len(red)}・緑 {len(green)}', ' ／ '.join(m[:150] for m in msgs[:2])
order = lambda v: ' '.join(sorted(v, key=ALL.index)) or '無し'
rows = []
def add(name, want, r):
    if r[0] is None: print(name, r[1]); sys.exit(1)
    rows.append((name, order(want), order(r[0]), 'はい' if set(want) == set(r[0]) else 'いいえ', r[1], r[2])); print('\t'.join(rows[-1]), flush=True)
for name, eds, want in MUT:
    if ONLY and name.split()[0] not in ONLY: continue
    keep = {p: rd(T + '/' + p) for p, _, _ in eds}
    try:
        for p, a, b in eds:
            s = rd(T + '/' + p); assert s.count(a.encode()) == 1, (name, p, s.count(a.encode()), a); open(T + '/' + p, 'wb').write(s.replace(a.encode(), b.encode()))
        r = run(T, ART + '/m')
    finally:
        for p, s in keep.items(): open(T + '/' + p, 'wb').write(s)
    add(name, want, r)
if not ONLY:
    x = rd(T + '/' + X).replace(', avgLiteracy: passed'.encode(), b''); keep = rd(OLD + '/' + R)
    try:
        open(OLD + '/' + X, 'wb').write(x); open(OLD + '/' + R, 'wb').write(rd(T + '/' + R)); r = run(OLD, ART + '/o')
    finally: os.remove(OLD + '/' + X); open(OLD + '/' + R, 'wb').write(keep)
    add('muold 着手前のコミットの木（何もしない実装）', ALL, r)
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t一致\t件数\t赤の文（初めの 2 つ）\n')
    for r in rows: w.write('\t'.join(r) + '\n')
