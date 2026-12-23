"""(2237) c346mn 突然変異の台本（事前登録 [5]）。
使い方：python -I -X utf8 mut_mn.py <出力の表> <着手前のコミットの木> <使い捨ての木>...  [--only 名の頭,名の頭]
使い捨ての木（この枝の写し・1 本に 1 つずつ配って同時に回す）の SimCore を 1 か所ずつ壊してビルドし、関係する試験を回して、赤になった門と文を表に書く。着手前の木には試験のファイルだけを置く（何もしない実装）。木は毎回元へ戻す。
予言の赤＝必ず含む門（ほかの試験も赤になってよい）。N5 と h の予言は 1 回目の外れを受けて書き直した物（事前登録の追記 1）。緑のままの変異が在れば〈★緑〉と書く。"""
import re, subprocess, sys, queue, threading
A = sys.argv[1:]; ONLY = None
if '--only' in A: i = A.index('--only'); ONLY = set(A[i + 1].split(',')); del A[i:i + 2]
OUT, OLD, *TREES = A
S = 'PriceOfBread.SimCore/'; B, M, C, I, P, E, W = (S + x for x in ('BilateralMarket.cs', 'Meritocracy.cs', 'Instruments/InstrumentsCearn.cs', 'Instruments/InstrumentsMerch.cs', 'Model.cs', 'EconomyStep.cs', 'MultiNationSim.cs'))
SUB = ' p2.EarnedPerMonth -= new MoneyPerMonth(back);'; LEND = 'if (due > 0 && tr[t].r.MerchantPop is { } mer) Bank.Lend(w0, mer, due);'
FRAME = 'merchPay.Debt.Value > 0 ? merchBack : double.PositiveInfinity'; DUE = 'Math.Min(Debt.Value, Math.Max(0, _savings.Value))'; CAP = 'NetAsset(capitalist) + seatWorth'
X, F = 'Math.Max(0, SettledEarned(t)) / Math.Max', 'Math.Max(0, SettledEarned(from))'; SRC, DST, SOL = 'LivingIncomePerHead(src, SettledEarned(src))', 'LivingIncomePerHead(t, SettledEarned(t))', 'double earned = SettledEarned(t),'
G = lambda *n: ['MerchantBillTests.' + x for x in n]; LUX = ['LuxuryIncomeTests.']; NEXT = 'Math.Max(NetEarned(p), p.Last'
MU = [
 ('mu0 対照（字を変えない）', [], []),
 ('N1 清算で稼ぎから引かない', G('G8_', 'G10_'), [(B, SUB, '')]),
 ('N2 新しい荷も引く', G('G8_'), [(B, LEND, LEND.replace('Bank.Lend(w0, mer, due);', '{ Bank.Lend(w0, mer, due); mer.EarnedPerMonth -= new MoneyPerMonth(due); }'))]),
 ('N3 商人の返しだけ引く', G('G8_荷の借りを継いだ'), [(B, SUB, ' if (ReferenceEquals(p2, merchPay))' + SUB)]),
 ('N4 返し残しも引く', G('G8_'), [(B, SUB, SUB.replace('(back)', '(debt0)'))]),
 ('N5 BillDue を貯蓄で切らない', G('G8_この後返す額'), [(P, DUE, 'Debt.Value')]),
 ('N6 入りと出の x を今月の額面で読む（指示の①）', G('G9_', 'G11_増えて'), [(M, X, 'Math.Max(0, t.EarnedPerMonth.Value) / Math.Max')]),
 ('N7 出し手の稼ぎを今月の額面で読む', G('G9_'), [(M, F, 'Math.Max(0, from.EarnedPerMonth.Value)')]),
 ('N8 転職の比べ（元の職）を今月の額面で読む', G('G9_'), [(M, SRC, 'LivingIncomePerHead(src, src.EarnedPerMonth.Value)')]),
 ('N9 転職の比べ（兵から見た行き先）を今月の額面で読む', G('G9_'), [(M, SOL, 'double earned = t.EarnedPerMonth.Value,')]),
 ('N10 奢侈の買う側で借りをもう 1 度引く', LUX, [(E, 'region.Pops[pe].LastEarnedPerMonth.Value;', 'region.Pops[pe].LastEarnedPerMonth.Value - region.Pops[pe].Debt.Value;')]),
 ('N11 世界の平均で借りをもう 1 度引く', LUX, [(W, 'regionEarned += p.LastEarnedPerMonth.Value;', 'regionEarned += p.LastEarnedPerMonth.Value - p.Debt.Value;')]),
 ('N12 BillDue を逆に足す', G('G9_上の層'), [(M, 'p.EarnedPerMonth.Value - p.BillDue;', 'p.EarnedPerMonth.Value + p.BillDue;')]),
 ('N13（＝g）上の層の物差しを額面で読む', G('G9_上の層'), [(M, NEXT, NEXT.replace('NetEarned(p)', 'p.EarnedPerMonth.Value'))]),
 ('a 出し手の稼ぎを今月の手取りで読む', G('G9_'), [(M, F, 'Math.Max(0, NetEarned(from))')]),
 ('b 転職の比べ（元の職）を今月の手取りで読む', G('G9_'), [(M, SRC, 'LivingIncomePerHead(src, NetEarned(src))')]),
 ('c 転職の比べ（兵から見た行き先）を今月の手取りで読む', G('G9_'), [(M, SOL, 'double earned = NetEarned(t),')]),
 ('c1 転職の比べ（行き先）を今月の手取りで読む', G('G9_'), [(M, DST, 'LivingIncomePerHead(t, NetEarned(t))')]),
 ('d 入りと出の x を今月の手取りで読む', G('G9_', 'G11_増えて'), [(M, X, 'Math.Max(0, NetEarned(t)) / Math.Max')]),
 ('e 先月の欄から借りをもう 1 度引く', G('G9_'), [(M, '=> p.LastEarnedPerMonth.Value;', '=> p.LastEarnedPerMonth.Value - p.BillDue;')]),
 ('h 計器 merch_s だけ今月の欄を読む', ['ClearingFillInstrumentTests.T4b_'], [(I, 'static double Net(Pop p) => p.LastEarnedPerMonth.Value;', 'static double Net(Pop p) => p.EarnedPerMonth.Value;')]),
 ('i 農村と都市の比べで農村だけ先月を読む', ['FamineGateReturnsRuralTests.'], [(M, 'LivingIncomePerHead(p, p.EarnedPerMonth.Value);', 'LivingIncomePerHead(p, SettledEarned(p));')]),
 ('mu1 貯蓄を先に払う形へ戻す', G('G1_', 'G2_', 'G3_', 'G7_', 'G11_食'), [(B, LEND, 'if (tr[t].r.MerchantPop is { } mer && due > Math.Max(0, mer.Savings.Value)) Bank.Lend(w0, mer, due - Math.Max(0, mer.Savings.Value));')]),
 ('mu2 枠をいつも上限なし（指示の③）', G('G2_', 'G3_', 'G6_', 'G11_食'), [(B, FRAME, 'double.PositiveInfinity')]),
 ('mu3 枠を〈返し残せば 0〉（指示の②）', G('G2_', 'G3_', 'G6_', 'G11_食'), [(B, FRAME, FRAME.replace('merchBack', '0'))]),
 ('mu4 貸す額を荷の 0.99 倍', G('G1_', 'G2_', 'G3_', 'G4_', 'G6_', 'G7_', 'G8_', 'G11_食'), [(B, LEND, LEND.replace('mer, due)', 'mer, 0.99 * due)'))]),
 ('mu5 1 人の資産を貯蓄だけで読む', G('G5_'), [(M, 'AssetPerCap(Pop p) => NetAsset(p) /', 'AssetPerCap(Pop p) => p.Savings.Value /')]),
 ('mu6 平均の側だけ貯蓄の総額で読む', G('G5_'), [(M, 'Math.Max(0, NetAsset(p))', 'Math.Max(0, p.Savings.Value)')]),
 ('mu7 計器の枠を貯蓄のままにする', G('G6_'), [(C, '        a.ImpBudget += frame;\n', '        if (m is not null) frame = m.Debt.Value > 0 ? System.Math.Max(0, m.Savings.Value) : double.PositiveInfinity;\n        a.ImpBudget += frame;\n')]),
 ('mu8 昇りの相手（資本家）だけ貯蓄で読む', G('G5_'), [(M, CAP, 'capitalist.Savings.Value + seatWorth')]),
 ('mu9 計器 merch_s の平均を貯蓄で読む', G('G6_'), [(I, 'totalSav += System.Math.Max(0, NetOf(p));', 'totalSav += System.Math.Max(0, p.Savings.Value);')]),
 ('mu10 聖職者の貧しさの 0 の守りを外す', G('G5_'), [(M, 'Math.Max(0, AssetPerCap(clergyOut))', 'AssetPerCap(clergyOut)')]),
 ('mu11 計器 merch_s の末尾の列を貯蓄で読む', G('G6_'), [(I, 'NetOf(t) / t.Size', 't.Savings.Value / t.Size')]),
 ('R1 作業欄 Bill を戻す（指示の④）', ['RetiredNameRosterTests.'], [(B, '        public Pop?[] PortOwner = [];\n', '        public bool[] Bill = [];\n        public Pop?[] PortOwner = [];\n')]),
 ('R2 旧の規則の予算の欄と列を戻す', ['RetiredNameRosterTests.'], [(C, '"\\timportBudgetExcessMaxPerClearing"', '"\\timportOldRuleBudgetStartPerQuarter\\timportBudgetExcessMaxPerClearing"'), (C, 'public double ImpExMax = ', 'public double ImpOldBudget, ImpExMax = ')]),
 ('L1 所得 0 以下の奢侈の倍率を 1 へ戻す', LUX, [(E, 'DetMath.Pow(r, coef.LuxuryIncomeElasticity) : 0.0;', 'DetMath.Pow(r, coef.LuxuryIncomeElasticity) : 1.0;')]),
]
MANY = {'Math.Max(0, NetAsset(p))': 3, CAP: 2}
CLS = ('MerchantBillTests', 'LuxuryIncomeTests', 'MiddleExitTests', 'MilitaryTests', 'LivingIncomeJobSearchTests', 'ClearingFillInstrumentTests', 'MerchInstrumentTests', 'FamineGateReturnsRuralTests', 'RetiredNameRosterTests')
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
    if not ONLY or m[0].split()[0].split('（')[0] in ONLY: q.put(m)
def work(tree):
    while True:
        try: name, want, subs = q.get_nowait()
        except queue.Empty: return
        keep = {f: rd(tree, f) for f, _, _ in subs}
        try:
            for f, a, b in subs:
                s = rd(tree, f).decode('utf-8'); assert '\r\n' not in s and s.count(a) == MANY.get(a, 1), (name, s.count(a)); wr(tree, f, s.replace(a, b).encode('utf-8'))
            note(name, want, *run(tree))
        except AssertionError as e: note(name, want, {'ビルドの失敗': f'字が合わない {e}'}, '字が合わない')
        finally:
            for f, b in keep.items(): wr(tree, f, b)
def old():
    fs = [f'PriceOfBread.Tests/{c}.cs' for c in ('MerchantBillTests', 'LuxuryIncomeTests', 'RetiredNameRosterTests')]; keep = {f: rd(OLD, f) if __import__('os').path.exists(f'{OLD}/{f}') else None for f in fs}
    for f in fs: wr(OLD, f, SNAP[f])
    note('muold 着手前のコミット（何もしない実装）', G('G1_', 'G2_', 'G3_', 'G5_', 'G6_', 'G7_', 'G8_', 'G9_', 'G10_', 'G11_増えて', 'G11_食') + LUX + ['RetiredNameRosterTests.'], *run(OLD, ('MerchantBillTests', 'LuxuryIncomeTests', 'RetiredNameRosterTests')))
    for f, b in keep.items():
        if b is None: __import__('os').remove(f'{OLD}/{f}')
        else: wr(OLD, f, b)
SNAP = {f'PriceOfBread.Tests/{c}.cs': rd(TREES[0], f'PriceOfBread.Tests/{c}.cs') for c in ('MerchantBillTests', 'LuxuryIncomeTests', 'RetiredNameRosterTests')}
T = [threading.Thread(target=work, args=(t,)) for t in TREES] + ([threading.Thread(target=old)] if not ONLY or 'muold' in ONLY else [])
for t in T: t.start()
for t in T: t.join()
order = [m[0] for m in MU if m[0] in RES] + [k for k in RES if k.startswith('muold')]
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('突然変異\t予言の赤（必ず含む）\t予言どおりか\t赤の件数\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f'{n}｜{x[:220]}\n' for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('はい' in RES[k][0].split('\t')[2] for k in order), '/', len(order))
