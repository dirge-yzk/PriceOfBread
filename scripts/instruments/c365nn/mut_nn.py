# (2332) c365nn の突然変異：使い捨ての写し（git archive で出した木）で 1 つずつ字を変え、NewMapCarryOverTests と ServicePriorityOrderTests を回す（事前登録 m2332_20261227_prereg_nn.txt の [4] と追記 1・追記 3）
# python -I -X utf8 mut_nn.py <使い捨ての写し> <線の木（頭を名乗る用）> <出力> [番号…]
import subprocess, sys, re
T, G, OUT = sys.argv[1:4]; ONLY = sys.argv[4:]; S = T + '/PriceOfBread.SimCore/'
W, N, E = 'World.cs', 'MultiNationSim.cs', 'EconomyStep.cs'
CV, OG, SU, GP = ' Convertibility = parent.Convertibility;', ' OnGoldStandard = parent.OnGoldStandard;', ' GoldStandardSuspendedInCrisis = parent.GoldStandardSuspendedInCrisis;', ' GoldParity = parent.GoldParity;'
ALL = CV + OG + SU + GP; HEAD = 'CostPriceLevel = parent.CostPriceLevel;'
RET = '        if (!(cyclePosition > 0) || !(gdp > 1e-9) || !(ratio > 0)) return;\n'
FILL = 'double fill = p.GoodNeed > Eps ? Math.Min(1.0, qty / p.GoodNeed) : 0;'
M = [('m0 対照（字を変えない）', '無し', []),
('m1 写す行を全部消す（①の着手前）', 'A・A2・A3・C・D・E・G', [(W, HEAD + ALL, HEAD)]),
('m2a 写す行を計る行の後へ', 'A・A2・C・D・G', [(W, HEAD + ALL, HEAD), (W, RET, '       ' + ALL + '\n' + RET)]),
('m2b 写す行を早い戻りの後へ', 'A・A2・A3・C・D・G', [(W, HEAD + ALL, HEAD), (W, RET, RET + '       ' + ALL + '\n')]),
('m3 金本位の印だけ写さない', 'A・A2・A3・C・D・E', [(W, ALL, CV + SU + GP)]),
('m4 停止の印だけ写さない', 'C', [(W, ALL, CV + OG + GP)]),
('m5 反乱の道の位置に 0 を渡す', 'D', [(N, 'FoundNation(parent, regs, polity, parent.World.MoneyCyclePosition());', 'FoundNation(parent, regs, polity, 0);')]),
('m6 親の位置を広義のお金だけで取る', 'A・A2・C・D・G', [(W, '''    internal double MoneyCyclePosition()
    {
        var (ratio, gdp) = MoneyPerOutput(BroadMoney, BaseMoney);''', '''    internal double MoneyCyclePosition()
    {
        var (ratio, gdp) = MoneyPerOutput(BroadMoney, BroadMoney);''')]),
('m7 平価を写さない', 'A2', [(W, ALL, CV + OG + SU)]),
('m8 度合いだけ写さない', 'A・A2・A3・C・D・G', [(W, ALL, OG + SU + GP)]),
('m9 必要量 0 に充足 1.0 を書く（②の着手前）', 'F', [(E, FILL, FILL.replace(': 0;', ': 1.0;'))]),
('m10 必要量が正の層も 0 にする', 'F・F0・優先配分', [(E, FILL, 'double fill = 0;')]),
('m11 切り下げの記憶も親の額のまま写す', 'G', [(W, ALL, ALL + ' CumulativeDevaluation = parent.CumulativeDevaluation;')])]
def gate(x):
    x = x.split('.', 1)[-1]
    if x.startswith('A_'): return 'A2' if '1.25' in x else 'A'
    return next((g for k, g in (('A3_', 'A3'), ('B_', 'B'), ('C_', 'C'), ('D_', 'D'), ('E_', 'E'), ('F_', 'F'), ('F0_', 'F0'), ('G_', 'G'), ('役務は下層から順に', '優先配分')) if x.startswith(k)), '表に無い')
FILT = 'FullyQualifiedName~NewMapCarryOverTests|FullyQualifiedName~ServicePriorityOrderTests'
out = open(OUT, 'w', encoding='utf-8', newline='\n'); det = []
def w(s): out.write(s + '\n'); out.flush(); print(s, flush=True)
w('木 ' + subprocess.run(['git', '-C', G, 'rev-parse', 'HEAD'], capture_output=True).stdout.decode().strip() + '・試験 NewMapCarryOverTests と ServicePriorityOrderTests'); w('突然変異\t予言の門\t見た門\t判定\t赤の数\t赤の試験\t件数の行')
for n, exp, ed in M:
    if ONLY and n.split()[0] not in ONLY: continue
    keep = {f: open(S + f, 'rb').read() for f, _, _ in ed}
    try:
        for f, o, r in ed:
            x = open(S + f, 'rb').read().decode('utf-8'); assert x.count(o) == 1, (n, f, x.count(o)); open(S + f, 'wb').write(x.replace(o, r).encode('utf-8'))
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--logger', 'console;verbosity=normal', '--filter', FILT], capture_output=True)
        L = r.stdout.decode('utf-8', 'replace').splitlines()
        red = [re.sub(r' \[[^\]]*\]$', '', l.strip()[len('失敗 '):]).replace('PriceOfBread.Tests.', '') for l in L if re.match(r'\s+失敗 ', l)]
        err = [l for l in L if ' error ' in l][:2]; tot = [l.strip() for l in L if re.search(r'^(テストの合計数|\s+(合格|失敗|成功|スキップ):)', l)]
        seen = '・'.join(sorted({gate(x) for x in red})) or '無し'
        ok = 'ビルドか走りの誤り' if err or not tot else ('対照は緑' if not red else '★対照が赤') if not ed else '★緑' if not red else '赤・予言どおり' if seen == '・'.join(sorted(exp.split('・'))) else '赤・★門が予言と違う'
        w(f'{n}\t{exp}\t{seen}\t{ok}\t{len(red)}\t{"｜".join(red) or "無し"}{" " + err[0] if err else ""}\t' + ' '.join(tot))
        for i, l in enumerate(L):
            if 'エラー メッセージ' in l: det.append(n.split()[0] + ' ' + ' '.join(x.strip() for x in L[i + 1:i + 4])[:200])
    finally:
        for f, b in keep.items(): open(S + f, 'wb').write(b)
w('\n赤の文'); [w(d) for d in det]
