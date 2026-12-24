"""(2242) c347lx 突然変異の台本（事前登録 [4]）。
使い方：python -I -X utf8 mut_lx.py <出力の表> <着手前のコミットの木> <使い捨ての木>...  [--only 名の頭,名の頭]
使い捨ての木（この枝の写し・1 本に 1 つずつ配って同時に回す）の SimCore を 1 か所ずつ壊してビルドし、関係する試験を回して、赤になった盤と文を表に書く。着手前の木には、式だけを見る盤を旧の名でビルドできる形にして置く（何もしない実装）。木は毎回元へ戻す。
予言の赤＝必ず含む盤（ほかの試験も赤になってよい）。緑のままの変異が在れば〈★緑〉と書く。"""
import os, re, subprocess, sys, queue, threading
A = sys.argv[1:]; ONLY = None
if '--only' in A: i = A.index('--only'); ONLY = set(A[i + 1].split(',')); del A[i:i + 2]
OUT, OLD, *TREES = A
S = 'PriceOfBread.SimCore/'; E, B, K, F, M, P, C, W, N, I, X = (S + x for x in ('EconomyStep.cs', 'BilateralMarket.cs', 'MarketFlow.cs', 'Fiscal.cs', 'Simulation.cs', 'MultiNationSim.cs', 'Coefficients.p08_audit_soldiers.cs', 'World.cs', 'Instruments/Instruments.cs', 'Instruments/InstrumentsCearn.cs', 'LuxuryResidual.cs'))
T = lambda *n: ['LuxuryResidualTests.盤' + x for x in n]; R = ['RetiredNameRosterTests.']; HEAD = 'ServantPriceBandTests.使用人が居ない州'
BEF = 'LuxuryResidual.Before(e, t, h, need[ip], sc.LuxCon[ip] + gap)'; EE = 'double e = p.LastEarnedPerMonth.Value,'; ORDER = 'if (residualGood) desired *= luxLambda[pIdx];'
CON = 'luxCon[region.InvestorPopIndex] += ConBuy('; WAGE = '(conLaborUnits > 0 && Catalog.LaborId < ng ? conLaborUnits * region.Markets[Catalog.LaborId].Price * region.Markets[Catalog.LaborId].LastRation.Value : 0)'
MU = [
 ('M00 対照（字を変えない）', [], []),
 ('M1 税を引かない', T('1_'), [(E, BEF, BEF.replace('e, t, h', 'e, 0, h'))]),
 ('M2 必需を引かない', T('1_', '2と3_'), [(E, BEF, BEF.replace('need[ip]', '0'))]),
 ('M3 建設を引かない', T('1_', '4_'), [(E, BEF, BEF.replace('sc.LuxCon[ip] + gap', '0'))]),
 ('M4 予算で切った後だけ引く', T('9_'), [(E, BEF, BEF.replace(' + gap', ''))]),
 ('M5 港を引かない', T('8_'), [(E, BEF, BEF.replace('t, h,', 't, 0,'))]),
 ('M6 港を四半期の額で引く', T('8_'), [(E, 'Calendar.PerQuarterToPerMonth(MultiNationSim.PortInvestorQuarter(region.Pops[region.InvestorPopIndex], coef))', 'MultiNationSim.PortInvestorQuarter(region.Pops[region.InvestorPopIndex], coef)')]),
 ('M7 届いた割合を読まない', T('10_'), [(E, '* region.Markets[g].Price * region.Markets[g].LastRation.Value;', '* region.Markets[g].Price;')]),
 ('M8 持ち越しを引かない', T('11_'), [(E, 'Math.Max(0, q * construction - (conCarryApplied?[g] ?? 0))', '(q * construction)')]),
 ('M9 借りをもう 1 度引く', T('12と13_'), [(E, EE, 'double e = p.LastEarnedPerMonth.Value - p.Debt.Value,')]),
 ('M10 返した荷を稼ぎから引かない（清算の側）', T('12と13_'), [(B, ' p2.EarnedPerMonth -= new MoneyPerMonth(back);', '')]),
 ('M11 使い残し（貯金の増え）を足す', T('14_'), [(E, EE, 'double e = p.LastEarnedPerMonth.Value + Math.Max(0, p.Savings.Value - 1000),')]),
 ('M12 家事奉仕に λ を掛けない', T('1_'), [(E, ORDER, 'if (residualGood && gi != Catalog.DomesticServiceId) desired *= luxLambda[pIdx];')]),
 ('M13 値段の留め 2.0 を戻す', T('5_'), [(E, ': residualGood ? selfFactor :', ': residualGood ? Math.Min(selfFactor, 2.0) :')]),
 ('M14 人数を λ に掛ける', ['LuxuryResidualTests.人数が2'], [(E, 'lam[ip] = LuxuryResidual.Lambda(x, sumW[ip]);', 'lam[ip] = LuxuryResidual.Lambda(x, sumW[ip]) * p.Size;')]),
 ('M15 残りが 0 以下の時の倍率を 1 へ戻す', T('15_', '2と3_'), [(E, 'lam[ip] = LuxuryResidual.Lambda(x, sumW[ip]);', 'lam[ip] = x > 0 ? LuxuryResidual.Lambda(x, sumW[ip]) : 1.0;')]),
 ('M16 取り置きの λ を外す', T('17_'), [(E, 'pf *= luxLam[ip];', 'pf *= 1.0;')]),
 ('M16b 取り置きの家事奉仕だけ λ を外す', T('21_'), [(E, 'if (LuxuryResidual.IsResidualGood(g, isService[h])) pf *= luxLam[ip];', 'if (g.Tier == GoodTier.Luxury && !isService[h]) pf *= luxLam[ip];')]),
 ('M17 必需の取り置きを外す', T('7_'), [(E, 'if (nh == 0 && !p2Pend) return false;', 'if (nh >= 0) return false;')]),
 ('M18 家事奉仕を狭い帯へ戻す', [HEAD, 'ServantPriceBandTests.需要が供給の2倍'], [(K, 'bool wide = gi == Catalog.DomesticServiceId;', 'bool wide = false;')]),
 ('M19a 係数の名を戻す', R, [(C, '    public double DomesticServiceProductivity', '    public double LuxuryIncomeElasticity = 0.5;\n    public double DomesticServiceProductivity')]),
 ('M19b 世界の平均の欄を戻す', R, [(W, '    public MoneyStock BaseMoney =>', '    public double WorldRealIncomePerCapitaPerMonth { get; internal set; }\n    public MoneyStock BaseMoney =>')]),
 ('M19c nation_s の列を戻す', R, [(N, 'return [("luxuryExportsPerClearing", F(luxExp))];', 'return [("luxuryExportsPerClearing", F(luxExp)), ("luxuryRatioPopMonths", F(0))];')]),
 ('M20 再開の発注を引かない', T('18_'), [(E, '                    luxCon[oi] += Math.Max(', '                    luxCon[oi] += 0 * Math.Max(')]),
 ('M21 税の並びを渡さない', T('19と20_'), [(M, 'avgLiteracy, taxClaims[taxRi])', 'avgLiteracy)')]),
 ('M22 税の並びを 1 州ずらす', T('19と20_'), [(M, 'taxClaims[taxRi])', 'taxClaims[(taxRi + 1) % taxClaims.Length])')]),
 ('M23 工賃を引かない', T('1_'), [(E, WAGE, '0')]),
 ('M24 計器：返し残しを返した月だけ数える', T('20_'), [(I, '        LuxBillLeft(r);   // (2242) lux_s：返した後に残った借り\n', ''), (I, '        LuxRepaid(r, p, back);', '        LuxBillLeft(r); LuxRepaid(r, p, back);')]),
 ('M25 税の請求を半分にする', T('19_'), [(F, 'tithing, titheRate).Claims);', 'tithing, titheRate).Claims * 0.5);')]),
 ('M26 計器：商人の返しを数えない', T('20_'), [(I, '        LuxRepaid(r, p, back);   // (2242) lux_s：商人も数える\n', '        if (!ReferenceEquals(p, r.MerchantPop)) LuxRepaid(r, p, back);\n')]),
 ('M28 計器：実際に取った税を控えない', T('19と20_'), [(F, 'if (luxTaken is not null) luxTaken[pi] += tax + tithe;', '')]),
 ('M29 計器：必需の実の払いを数えない', T('19と20_'), [(E, 'else Instruments.LuxNeed(region, p, pay); }', '}')]),
 ('M27 混んでいない港でも引く', T('8_'), [(P, ' && !(r.LastTradeThrottle >= c.PortCongestionTarget)', '')]),
]
CLS = ('LuxuryResidualTests', 'ServantPriceBandTests', 'RetiredNameRosterTests')
def run(tree, cls=CLS):
    p = subprocess.run(['dotnet', 'test', f'{tree}/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '-p:NuGetAudit=false', '--filter', 'Category!=FullLength&(' + '|'.join('FullyQualifiedName~' + c for c in cls) + ')'], capture_output=True, cwd=tree)
    o = p.stdout.decode('utf-8', 'replace') + p.stderr.decode('utf-8', 'replace'); err = sorted(set(l.strip() for l in o.splitlines() if 'error CS' in l))
    if err: return {'ビルドの失敗': err[0][:200]}, 'ビルドの失敗'
    red = {f'{m[1]}.{m[2]}': m[3].strip() for m in re.finditer(r'失敗 PriceOfBread\.Tests\.(\w+)\.(.+?) \[[^\n\]]*\]\s*\n\s*エラー メッセージ:\s*\n\s*([^\n]*)', o)}
    return red, next((l.strip() for l in o.splitlines() if re.search(r'(成功|失敗)!\s+-失敗', l)), '件数の行が無い')
rd = lambda t, f: open(f'{t}/{f}', 'rb').read()
def wr(t, f, b): open(f'{t}/{f}', 'wb').write(b)
RES = {}
def note(name, want, red, tail):
    miss = [w for w in want if not any(k.startswith(w) for k in red)]
    v = ('緑（対照）' if not red else '★赤（対照）') if not want else '★ビルド不可' if 'ビルドの失敗' in red else '★緑' if not red else 'いいえ：足りない ' + ' '.join(miss) if miss else 'はい'
    RES[name] = (f"{name}\t{' '.join(want) or '無し'}\t{v}\t{len(red)}\t{tail}", red); print(RES[name][0], flush=True)
q = queue.Queue()
for m in MU:
    if not ONLY or m[0].split()[0] in ONLY: q.put(m)
def work(tree):
    while True:
        try: name, want, subs = q.get_nowait()
        except queue.Empty: return
        keep = {f: rd(tree, f) for f, _, _ in subs}
        try:
            for f, a, b in subs:
                s = rd(tree, f).decode('utf-8'); assert '\r\n' not in s and s.count(a) == 1, (name, s.count(a)); wr(tree, f, s.replace(a, b).encode('utf-8'))
            note(name, want, *run(tree))
        except AssertionError as e: note(name, want, {'ビルドの失敗': f'字が合わない {e}'}, '字が合わない')
        finally:
            for f, b in keep.items(): wr(tree, f, b)
def old():   # 着手前の木：新しい名（taxClaims・LuxuryResidual・lux_s の口・ClaimsByRegion）は無い＝その行だけを外した写しを置く（税の並びを渡さない呼びでも、旧の式は税を読まないので同じ値になる）
    t = SNAP; fs = ['PriceOfBread.Tests/LuxuryResidualTests.cs', 'PriceOfBread.Tests/ServantPriceBandTests.cs']
    b = t[fs[0]].replace('world: w, taxClaims: [tax]', 'world: w').replace('        Assert.Equal(0.0, LuxuryResidual.Lambda(30, 0)); Assert.Equal(0.0, LuxuryResidual.Allot(double.NaN));\n', '')
    i, j = b.index('    // ---------------- 盤 19：税の請求'), b.index('    [Fact]\n    public void 計器の奢侈品の輸出額は'); b = b[:i] + b[j:]
    # 世界の平均の所得は、盤の 1 人の稼ぎ（100）に置く＝r 1。単国の直呼び（world なし）は旧の式が倍率を掛けない＝同じ〈5 と 1〉
    try:
        wr(OLD, fs[0], b.encode('utf-8')); wr(OLD, fs[1], t[fs[1]].encode('utf-8'))
        note('M0 着手前のコミット（何もしない実装）', T('1_', '2と3_', '4_', '5_', '8_', '9_', '10_', '11_', '12と13_', '14_', '15_', '17_', '18_') + ['LuxuryResidualTests.人数が2', HEAD, 'ServantPriceBandTests.需要が供給の2倍'], *run(OLD, CLS[:2]))
    finally:
        for f in fs:
            if os.path.exists(f'{OLD}/{f}'): os.remove(f'{OLD}/{f}')
SNAP = {f'PriceOfBread.Tests/{c}.cs': rd(TREES[0], f'PriceOfBread.Tests/{c}.cs').decode('utf-8') for c in CLS}
TH = [threading.Thread(target=work, args=(t,)) for t in TREES] + ([threading.Thread(target=old)] if not ONLY or 'M0' in ONLY else [])
for t in TH: t.start()
for t in TH: t.join()
order = [m[0] for m in MU if m[0] in RES] + [k for k in RES if k.startswith('M0 ')]
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('突然変異\t予言の赤（必ず含む）\t予言どおりか\t赤の件数\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f'{n}｜{x[:220]}\n' for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('はい' in RES[k][0].split('\t')[2] for k in order), '/', len(order))
