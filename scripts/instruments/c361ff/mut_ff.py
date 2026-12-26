# (2313) c361ff の突然変異：使い捨ての写し（git archive で出した木）で 1 つずつ字を変え、FoodFirstTests だけを回す（事前登録 [4] の表）
# python -I -X utf8 mut_ff.py <使い捨ての写し> <線の木（頭を名乗る用）> <出力> [番号…]
import subprocess, sys, re
T, G, OUT = sys.argv[1:4]; ONLY = sys.argv[4:]; S = T + '/PriceOfBread.SimCore/'
E, I, F2 = 'EconomyStep.cs', 'Instruments/InstrumentsFoodfirst.cs', 'Instruments/InstrumentsF2.cs'
R = 'o.RemainingBudget - scratch.F2M[k] * foodUnit'; FL = '            o.RemainingBudget -= trickleOwner[k] * fill;\n'; SB = '        int foodN = StapleBill('
M = [('m0 対照（字を変えない）', '無し', []),
('m1 何もしない実装＝注文の式を着手前の字へ', 'G2・G3・G4・G5・G8', [(E, R, 'o.RemainingBudget')]),
('m2 代金を 2 倍で引く', 'G3・G4・G5・G8', [(E, R, 'o.RemainingBudget - 2 * scratch.F2M[k] * foodUnit')]),
('m3 自給の分も代金に入れる', 'G3・G4・G5', [(E, R, 'o.RemainingBudget - scratch.F2N[k] * foodUnit')]),
('m4 前に回した州の代金を読む', 'G5・G6', [(E, SB, '        var stM = (double[])scratch.F2M.Clone(); double stU = scratch.F2HoldBp;\n' + SB), (E, R, 'o.RemainingBudget - (k < stM.Length ? stM[k] : 0) * stU')]),
('m5 注文を常に 0', 'G1・G2・G3・G4', [(E, FL, '            fill = 0;\n' + FL)]),
('m6 1 度 0 になった持ち主は二度と頼めない', 'G2', [(E, FL, '            if (!(fill > 0)) MutLock.Add(o); if (MutLock.Contains(o)) fill = 0;\n' + FL), (E, '    private static int StapleBill(', '    static readonly HashSet<Pop> MutLock = new();\n    private static int StapleBill(')]),
('m7 請求から充足の比を外す', 'G7・G8', [(E, '- s.Output) * eq * trickleFill[pi] * ration[ig];', '- s.Output) * eq * ration[ig];')]),
('m8 単価 0 の月は全額を残す', 'G6', [(E, R, 'o.RemainingBudget - (foodUnit > 0 ? scratch.F2M[k] * foodUnit : 1e300)')]),
('m9 最安の買い値で残す', 'G5', [(E, R, 'o.RemainingBudget - scratch.F2M[k] * (foodUnit > 0 ? foodPMin : 0)')]),
('m10 一番高い主食の買い値で残す', 'G5', [(E, R, 'o.RemainingBudget - scratch.F2M[k] * (foodUnit > 0 ? scratch.F2HoldBp : 0)')]),
('m11 単価を持ち主ごとに変える（層の番号で 1 割ずつ高い）', 'G3・G4・G5・G8', [(E, R, 'o.RemainingBudget - scratch.F2M[k] * foodUnit * (1 + 0.1 * k)')]),
('m12 代金を残すのは農民だけ', 'G5（職人・資本家）', [(E, R, 'o.RemainingBudget - (o.ClassName == "農民" ? scratch.F2M[k] * foodUnit : 0)')]),
('m13 代金を残すのは農民以外だけ', 'G2・G3・G4・G5（農民）', [(E, R, 'o.RemainingBudget - (o.ClassName == "農民" ? 0 : scratch.F2M[k] * foodUnit)')]),
('m14 投資家の層だけ代金を残さない', 'G5（資本家）', [(E, R, 'o.RemainingBudget - (k == region.InvestorPopIndex ? 0 : scratch.F2M[k] * foodUnit)')]),
('m15 計器：代金に届かない層を全部数える', 'G8', [(I, '                b.Held[i] = !b.Met[i];\n            }', '            }\n            b.Held[i] = !b.Met[i];')]),
('m16 計器：丸めの許しを外す', 'G8', [(I, '<= FfBudget * System.Math.Max(bill, b.Before[i]);', '<= 0;')]),
('m17 計器：丸めの許しを代金に対する比へ', 'G8', [(I, '<= FfBudget * System.Math.Max(bill, b.Before[i]);', '<= 1e-9 * bill;')]),
('m18 計器：払いの口を外す', 'G8', [(E, ' if (insOn) Instruments.FoodFirstPaid(world!, trickleBill);', '')]),
('m19 計器：止まりの口に注文の充足を渡さない', 'G2', [(E, 'Instruments.FoodFirstFill(world!, s.LastInputFill, fill, trickleFill[pi]);', 'Instruments.FoodFirstFill(world!, s.LastInputFill, fill, 0);')]),
('m20 計器：締めの口を外す', 'G8', [(F2, '        FoodFirstTail(a, r, left);   // (2313)\n', '')]),
('m21 計器：注文の前の控えの口を外す', 'G8', [(E, '        if (insOn) Instruments.FoodFirstOrder(world!, region, trickleOwner, scratch.F2M, foodUnit);', '        if (insOn && np < 0) Instruments.FoodFirstOrder(world!, region, trickleOwner, scratch.F2M, foodUnit);')]),
('m22 計器：棚に残った分を分けない', 'G8', [(I, 'if (left > FfRound * need) v', 'v')]),
('m23 州に在る分の代金だけを残す（必要の全部ではない）', 'G5', [(E, R, 'o.RemainingBudget - scratch.F2M[k] * foodUnit * Math.Min(1.0, Enumerable.Range(0, foodN).Sum(j => region.Markets[scratch.F2Order[j].Id].Stock + produced[scratch.F2Order[j].Id]) / Math.Max(1e-300, scratch.F2M.Take(region.Pops.Count).Sum()))')])]
GATE = {'貯蓄が代金と注文の和': 'G1', '代金に届かない月は': 'G2', '取る額は': 'G3', '自分の畑で': 'G3', '注文が貯蓄を超えても': 'G4', '残す代金': 'G5', '代金はその州の': 'G5', '州に食が1つも': 'G6', '払いは控えた': 'G7', '計器': 'G8'}
out = open(OUT, 'w', encoding='utf-8', newline='\n'); det = []
def w(s): out.write(s + '\n'); out.flush(); print(s, flush=True)
w('木 ' + subprocess.run(['git', '-C', G, 'rev-parse', 'HEAD'], capture_output=True).stdout.decode().strip() + '・試験 FoodFirstTests'); w('突然変異\t予言の門\t見た門\t赤の数\t赤の試験\t件数の行')
for n, exp, ed in M:
    if ONLY and n.split()[0] not in ONLY: continue
    keep = {f: open(S + f, 'rb').read() for f, _, _ in ed}
    try:
        for f, o, r in ed:
            x = open(S + f, 'rb').read().decode('utf-8'); assert x.count(o) == 1, (n, f, x.count(o)); open(S + f, 'wb').write(x.replace(o, r).encode('utf-8'))
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--logger', 'console;verbosity=normal', '--filter', 'FullyQualifiedName~FoodFirstTests'], capture_output=True)
        L = r.stdout.decode('utf-8', 'replace').splitlines()
        red = [re.sub(r' \[[^\]]*\]$', '', l.strip()[len('失敗 '):]).split('FoodFirstTests.', 1)[-1] for l in L if re.match(r'\s+失敗 ', l)]
        err = [l for l in L if ' error ' in l][:2]
        w(f'{n}\t{exp}\t{"・".join(sorted({g for x in red for k, g in GATE.items() if x.startswith(k)})) or "無し"}\t{len(red)}\t{"｜".join(red) or "無し"}{" ビルドの誤り " + err[0] if err else ""}\t' + ' '.join(l.strip() for l in L if re.search(r'^(テストの合計数|\s+(合格|失敗|成功|スキップ):)', l)))
        for i, l in enumerate(L):
            if 'エラー メッセージ' in l: det.append(n.split()[0] + ' ' + ' '.join(x.strip() for x in L[i + 1:i + 5])[:240])
    finally:
        for f, b in keep.items(): open(S + f, 'wb').write(b)
w('\n赤の文'); [w(d) for d in det]
