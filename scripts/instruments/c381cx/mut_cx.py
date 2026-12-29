# (2401) c381cx 突然変異（1 つずつ・使い捨ての木で）。使い方: python -I -X utf8 mut_cx.py <使い捨ての木> <出力> [名の頭の字…]
#   木は線の頭のコミットのまま渡す（台本が書き換えて戻す）。対照（何も変えない）は最初に 1 回、全ての狙いの試験で緑を見る。
import sys, subprocess, re
TREE, OUT, ONLY = sys.argv[1].rstrip('/') + '/', sys.argv[2], sys.argv[3:]
S = 'PriceOfBread.SimCore/'
F, SIM, M, I, DIP, ECO = S + 'Fiscal.cs', S + 'Simulation.cs', S + 'Model.cs', S + 'Instruments/InstrumentsRelief.cs', S + 'Diplomacy.cs', S + 'EconomyStep.cs'
FILES = [F, SIM, M, I, DIP, ECO]
COLLECT = '        var taxes = Fiscal.Collect(World, World.Coef, taxBook);   // 徴収'
CALL, BOOK = 'var taxes = Fiscal.Collect(World, World.Coef, taxBook);', '        taxes.BookIncome();   //'
def T(*n): return ['TaxMonthTests.' + x for x in n]
BB, SEAM, NEED = 'BillBackTaxTests', 'WelfareSeamTests.食の値段が1つなら', 'WelfareNeedTests.稼ぎを抜いた手持ちは'
G8, G9 = 'MerchantBillTests.G8_清算の頭は', 'MerchantBillTests.G9_上の層の貧しさの物差しは次の税も'
SWAP = '        foreach (var q in w.AllPops()) (q.EarnedPerMonth, q.LastEarnedPerMonth) = (q.LastEarnedPerMonth, q.EarnedPerMonth);\n'
SUM4 = '        double paidInc = 0, paidProg = 0, paidPoll = 0, paidLand = 0;\n        for (int pi = 0; pi < book.Claims.Length; pi++)'
def move(before):   # 徴収の行を、別の行の前へ動かす
    def f(t):
        i = t[SIM].index(COLLECT); j = t[SIM].index('\n', i) + 1; line = t[SIM][i:j]
        t[SIM] = t[SIM][:i] + t[SIM][j:]
        k = t[SIM].index(before); t[SIM] = t[SIM][:k] + line + t[SIM][k:]
    return f
def rep(f, o, n):
    def g(t):
        assert t[f].count(o) == 1, (f, t[f].count(o), o[:80]); t[f] = t[f].replace(o, n)
    return g
def before_settle(t):   # 州の月の精算の直前に呼ぶ口（突然変異 j だけ）
    head = '    public static void Run(Region region, Coefficients coef, double law'; assert t[ECO].count(head) == 1
    t[ECO] = t[ECO].replace(head, '    [System.ThreadStatic] internal static System.Action<Region>? BeforeSettleForMut;\n' + head)
    m = list(re.finditer(r'^[^\n]*\.SettleMonth\(\)[^\n]*$', t[ECO], re.M)); assert len(m) == 1, len(m)
    t[ECO] = t[ECO][:m[0].start()] + '        BeforeSettleForMut?.Invoke(region);\n' + t[ECO][m[0].start():]
MUT = [
 ('a 給付の計画が貯蓄をそのまま読む', T('T1_', 'T11_'), rep(F, 'static double HeldAfterTax(Pop p, double claim) => Math.Max(0, p.Savings.AtLeastZero - claim);', 'static double HeldAfterTax(Pop p, double claim) => p.Savings.AtLeastZero;')),
 ('b 徴収を給付の計画の前へ動かす', T('T1_'), move('        var relief = Fiscal.Relief(World')),
 ('c 徴収を請求と払える額の前へ動かす', T('T2_'), move('        double payable = Math.Max(0, World.Treasury.Value)')),
 ('d 請求の表の元を先月の欄へ戻す', T('T3_', 'T3b_'), rep(F, 'Claims[pi] = ClaimPop(w, c, p, p.EarnedPerMonth.Value,', 'Claims[pi] = ClaimPop(w, c, p, p.LastEarnedPerMonth.Value,')),
 ('e 贅沢の割り当てへ渡す表だけ先月の欄で作る', T('T4_'), rep(SIM, 'World.Bank, World, taxBook.ByRegion[taxRi]);', 'World.Bank, World, [.. System.Linq.Enumerable.Select(r.Pops, p => World.TaxRate.Value * System.Math.Max(0, p.LastEarnedPerMonth.Value))]);')),
 ('f 財政の後半でも取る', T('T5_'), rep(F, '        double revenue = taxes.State;', '        taxes = Collect(w, c, TaxBook.Of(w, c)); double revenue = taxes.State;')),
 ('g 稼ぎからだけ税を引かない', [NEED], rep(F, 'p.EarnedPerMonth.AtLeastZero - tax[k])', 'p.EarnedPerMonth.AtLeastZero)')),
 ('h 手持ちからだけ税を引かない', [NEED], rep(F, 'double held = HeldAfterTax(p, tax[k]);', 'double held = p.Savings.AtLeastZero;')),
 ('i 受けた取り分を徴収の時に稼ぎへ記帳する', T('T7_'), rep(SIM, BOOK, '        //'), rep(SIM, CALL, CALL + ' taxes.BookIncome();')),
 ('j 受けた取り分を州の月の中（精算の前）で記帳する', T('T7_'), before_settle, rep(SIM, BOOK, '        //'), rep(SIM, CALL, CALL + ' EconomyStep.BeforeSettleForMut = rg => { foreach (var (p, v) in taxes.Shares) if (rg.Pops.Contains(p)) p.EarnedPerMonth += new MoneyPerMonth(v); };')),
 ('k 借りの返しが次の税を残さない', [BB, G8, G9, SEAM], rep(M, 'double e = EarnedPerMonth.Value, b = _savings.Value - nextFood - tax.Fixed;', 'tax = default; double e = EarnedPerMonth.Value, b = _savings.Value - nextFood - tax.Fixed;')),
 ('l 返す前の稼ぎで税を数える', [BB, G8], rep(M, '(b - tax.OnEarned) / (1.0 - tax.OnEarned / e)', 'b - tax.OnEarned')),
 ('m b が K 以下の時の 0 を外す', [BB], rep(M, 'b = b > tax.OnEarned ? (b - tax.OnEarned) / (1.0 - tax.OnEarned / e) : 0.0;', 'b = (b - tax.OnEarned) / (1.0 - tax.OnEarned / e);')),
 ('n 戦争の値踏みが今の欄を読む', T('T9_'), rep(DIP, 'Fiscal.AssessPop(w, c, p, p.LastEarnedPerMonth.Value,', 'Fiscal.AssessPop(w, c, p, p.EarnedPerMonth.Value,')),
 ('o 画面の見込みだけ先月の欄を読む', T('T10_'), rep(F, '        var book = TaxBook.At(w, c, incomeRate,', SWAP + '        var book = TaxBook.At(w, c, incomeRate,'), rep(F, SUM4, SWAP + SUM4)),
 ('q 徴収を州の月の後へ戻す（請求の表は月の頭のまま）', T('T3_', 'T3b_', 'T1_'), move('        taxes.BookIncome();   //')),
 ('r 画面の見込みが人頭税を落とす', T('T10_'), rep(F, 'var book = TaxBook.At(w, c, incomeRate, progressiveRate, pollRate, landRate);', 'var book = TaxBook.At(w, c, incomeRate, progressiveRate, 0, landRate);')),
 ('p 計器 relief_s が貯蓄をそのまま読む', T('T11_'), rep(I, 'p.Savings.AtLeastZero - (tax is null ? 0 : tax[k])', 'p.Savings.AtLeastZero')),
]
def get(f): return open(TREE + f, 'rb').read()
orig = {f: get(f) for f in FILES}
def put(t):
    for f in FILES:
        if t[f] != get(f): open(TREE + f, 'wb').write(t[f])
def run(cmd):
    p = subprocess.run(cmd, cwd=TREE, capture_output=True); return p.returncode, (p.stdout + p.stderr).decode('utf-8', 'replace')
def test(names):
    code, o = run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '-v', 'q'])
    if code: return 'ビルドが通らない：' + ' / '.join(sorted(set(re.findall(r'error [^\[]*', o)))[:3]), []
    code, o = run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--no-build', '--filter', '|'.join('FullyQualifiedName~.' + n for n in names)])
    red = re.findall(r'^\s*失敗 PriceOfBread\.Tests\.(.*?) \[[^\n]*\n\s*エラー メッセージ:\s*\n\s*([^\n]*)', o, re.M)
    return o.strip().split('\n')[-1].strip(), red
with open(OUT, 'a' if ONLY else 'w', encoding='utf-8', newline='\n') as w:
    def say(s): print(s, flush=True); w.write(s + '\n'); w.flush()
    try:
        if not ONLY:
            r, red = test(sorted({n for m in MUT for n in m[1]})); say(f'対照（何も変えない）\t{"緑" if not red and "成功" in r else "★赤"}\t{r}')
        for name, names, *edits in MUT:
            if ONLY and name[0] not in ONLY: continue
            t = {f: orig[f].decode('utf-8') for f in FILES}
            for e in edits: e(t)
            put({f: x.encode('utf-8') for f, x in t.items()}); r, red = test(names); put(orig)
            say(f'{name}\t{"赤" if red else "★緑か壊れ"}\t{r}')
            for n, msg in red: say(f'\t{n}\t{msg[:190]}')
            miss = [n for n in names if not any(n in x for x, _ in red)]
            if miss: say('\t★赤にならなかった狙い：' + '・'.join(miss))
    finally: put(orig)
