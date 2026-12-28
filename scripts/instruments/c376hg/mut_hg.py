# (2382) 突然変異（事前登録 [5]）。使い捨ての木で 1 つずつ入れて組み立て、狙いのクラスだけ回し、赤を確かめて必ず戻す。
#   python -I -X utf8 mut_hg.py <使い捨ての木> <出力の頭> [番…]　　終わりに〈外れ 0〉と、木が元どおりか（差の行数 0）を書く
import re, subprocess, sys
R, OUT = sys.argv[1].rstrip('/') + '/', sys.argv[2]; only = sys.argv[3:]
S = 'PriceOfBread.SimCore/'; PD = S + 'PopDecision.cs'; ES = S + 'EconomyStep.cs'; SI = S + 'Simulation.cs'; UX = S + 'Instruments/InstrumentsUrx.cs'; FED = 'fed = earned / (food * fill)'
T = 'TownFedGateTests'; ALL = f'{T} FoodMixTests ServantJobSearchTests UrbanFlowRealTests UrxInstrumentTests RetiredNameRosterTests'
M = [('V0 何も変えない対照', PD, 'fill = rural.FoodFill', 'fill = rural.FoodFill', ALL, ''),
('m1 養える人数に貯えを足す', PD, 'urban.EarnedPerMonth.AtLeastZero,', 'urban.EarnedPerMonth.AtLeastZero + urban.Savings.Value,', T, '貯えで食べられているだけの町へは入らない'),
('m2 多い側を取る', PD, 'fedBound ? fed : wanted', 'fedBound ? wanted : fed', T, '養える人数へ月に2パーセントずつ寄る'),
('m3 0.02 を外す', PD, 'coef.Mobility * (', '1.0 * (', T, '養える人数へ月に2パーセントずつ寄る'),
('m4 1 人の稼ぎを読む', PD, FED, 'fed = earned / urban.Size / (food * fill)', T, '仕事が2倍なら2倍の人数まで開く'),
('m5 2 つの人数を混ぜる', PD, '(fedBound ? fed : wanted)', '(wanted * fed / (wanted + fed))', T, '行きたい人数の側が効く時は養える人数を読まない'),
('m6 名目の 0.15 で割る', PD, '(coef.TownPullGapOverFood * food)', '0.15', T, '値段が全て10倍になっても動く人数は同じ'),
('m7 村の充足で割らない', PD, FED, 'fed = earned / food', T, '村が町の稼ぎで食べられる割合より飢えていれば町へ逃げる'),
('m8 食の代金を在る分だけの代金÷人数へ', ES, '        => new(CheapFoodUnit(region, coef, world, out double need) * need);', '    { var b = new double[region.Pops.Count]; FoodBills(region, world, coef, b, out _); double c = 0, n = 0; for (int i = 0; i < b.Length; i++) { c += b[i]; n += region.Pops[i].Size; } return new(c / n); }', T, '一人の食の代金は棚が足りない月に下がらない'),
('m9 町 0 人の扱いを外す', PD, '        if (urban.Size > Eps)\n', '        if (true)\n', T, '端の月も数で決まる'),
('m10 食の代金 0 の守りを外す', PD, ' || !(food > 0)', '', T, '端の月も数で決まる'),
('m11 両方食べられない月の守りを外す', PD, '            else if (!(earned > 0)) return new TownFlow(wanted, 0, z, 0, false, false);\n', '', T, '端の月も数で決まる'),
('m12 農奴の割りを出にも掛ける', PD, 'if (flow > 0) flow *= serfFree;', 'flow *= serfFree;', T, '農奴の法は町への入りだけを絞る'),
('m13 呼び手が決めた額を渡す', SI, 'EconomyStep.FoodCostPerHead(r, World.Coef, World);', 'new MoneyPerMonth(0.52);', T, '月の歩は今月の州の食の代金を渡す'),
('m14 充足 0.8 の門へ戻す', PD, '        bool fedBound = fed < wanted;', '        if (urban.FoodFill >= 0.8) fed = wanted;\n        bool fedBound = fed < wanted;', T, '貯えで食べられているだけの町へは入らない'),
('m15 人が湧く', PD, '        Pop.Blend(src, dst, amount);', '        Pop.Blend(src, dst, amount); dst.Size += amount * 0.001;', T, '仕事が2倍なら2倍の人数まで開く'),
('m16 計器が農奴の法を渡さない', UX, 'PopDecision.MonthlyFlow(rural, urban, coef, foodPerHead, serfFree)', 'PopDecision.MonthlyFlow(rural, urban, coef, foodPerHead, 1.0)', 'UrbanFlowRealTests UrxInstrumentTests', ''),
('m17 計算量の台帳に数えない', SI, 'World.Cost[CostLedger.TownFoodCosts] += World.Regions.Count;', 'World.Cost[CostLedger.TownFoodCosts] += 0;', T, '月の歩は今月の州の食の代金を渡す'),
('m18 廃止した名を戻す', PD, '    private const double Eps = 1e-9;', '    private const double Eps = 1e-9, MigrationTemperature = 0.15;', 'RetiredNameRosterTests', ''),
('m19 計器の印を取り違える', UX, 'if (d.FedBound) ux.PdFedBound++;', 'if (d.SerfGated) ux.PdFedBound++;', f'UrxInstrumentTests {T}', ''),
('m20 幅 0.29 を 0.36 へ', S + 'Coefficients.cs', 'TownPullGapOverFood = 0.29;', 'TownPullGapOverFood = 0.36;', T, '現金の差が食の代金の0_29倍なら町を選ぶ人は73パーセント'),
('v1 食の代金に 1 人の必要を掛けない', ES, 'out double need) * need);', 'out double need) + 0 * need);', T, '一人の食の代金に人口を掛けると層ごとの代金の和になる'),
('v2 どの州にも最初の州の食の代金を渡す', SI, 'EconomyStep.FoodCostPerHead(r, World.Coef, World);', 'EconomyStep.FoodCostPerHead(World.Regions[0], World.Coef, World);', T, ''),
('v3 移りの式だけに 1.5 倍の食の代金を渡す', SI, 'PopDecision.Run(r, World.Coef, food, serfFree);', 'PopDecision.Run(r, World.Coef, new MoneyPerMonth(food.Value * 1.5), serfFree);', T, '本物の移りの人数は計器の流れと同じ'),
('v4 町の充足で割る', PD, 'fill = rural.FoodFill', 'fill = urban.FoodFill', T, ''),
('v5 先月の稼ぎを読む', PD, 'earned = urban.EarnedPerMonth.AtLeastZero', 'earned = urban.LastEarnedPerMonth.AtLeastZero', T, '養える人数へ月に2パーセントずつ寄る'),
('p1 買い占めの倍を戻す', ES, 'for (int j = 0; j < n; j++) sc.F2Q1[off + j] = qty * sc.F2Q1[off + j];', 'for (int j = 0; j < n; j++) { var gm = sc.F2Order[j]; var mk = region.Markets[gm.Id]; double z = mk.TargetStock > Eps ? 1.0 - Math.Min(1.0, Math.Max(0, mk.Stock) / mk.TargetStock) : 0; sc.F2Q1[off + j] = qty * sc.F2Q1[off + j] * (gm.Tier == GoodTier.Staple && z > 0.75 ? 1.0 + 0.5 * (z - 0.75) * 4.0 : 1.0); }', 'FoodMixTests', 'T17 T19'),
('s1 使用人の比べへ兵の席を入れる', S + 'Meritocracy.cs', 'if (i == r.ServantPopIndex || t.Closed || t.IsSoldier || i == r.CriminalPopIndex', 'if (i == r.ServantPopIndex || t.Closed || i == r.CriminalPopIndex', 'ServantJobSearchTests', 'T7')]
L = open(OUT + '_table.txt', 'a', encoding='utf-8', newline='\n')
def say(*x): s = '\t'.join(map(str, x)); print(s, flush=True); L.write(s + '\n'); L.flush()
def sh(c): p = subprocess.run(c, cwd=R, capture_output=True, text=True, encoding='utf-8', errors='replace'); return p.stdout + p.stderr
say('# 木', sh(['git', 'rev-parse', 'HEAD']).strip(), '出る前の差の行', len(sh(['git', 'diff']).splitlines())); bad = 0
for n, f, a, b, cl, want in M:
    k = n.split()[0]
    if only and k not in only: continue
    o = open(R + f, 'rb').read(); A, B = a.encode(), b.encode()
    if o.count(A) != 1: say(n, '★当たる所', o.count(A)); bad += 1; continue
    try:
        open(R + f, 'wb').write(o.replace(A, B))
        x = sh(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '-m:4', '-v', 'q'])
        if re.search(r'error (CS|MSB)', x): say(n, '★組み立てが通らない', re.search(r'[^\n]*error [^\n]*', x)[0][-250:]); bad += 1; continue
        y = sh(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--no-build', '--filter', '|'.join(f'FullyQualifiedName~.{c}.' for c in cl.split())])
        open(f'{OUT}_{k}.log', 'w', encoding='utf-8').write(y)
        r = re.search(r'失敗:\s*(\d+)、合格:\s*(\d+)', y); red = sorted(set(re.findall(r'^\s*失敗 PriceOfBread\.Tests\.([^\s\[(]+)', y, re.M)))
        ok = bool(r) and ((int(r[1]) == 0) if k == 'V0' else int(r[1]) > 0 and all(any(w in z for z in red) for w in want.split()))
        bad += not ok; say(n, ('緑（期待どおり）' if k == 'V0' else '赤') if ok else '★期待と違う', f'失敗 {r[1]}・合格 {r[2]}' if r else y[-200:], '／'.join(red))
    finally: open(R + f, 'wb').write(o)
say('戻した後の差の行', len(sh(['git', 'diff']).splitlines()), '外れ', bad)
sys.exit(bad > 0)
