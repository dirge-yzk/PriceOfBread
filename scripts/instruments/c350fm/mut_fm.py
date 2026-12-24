"""(2257) c350fm 突然変異の台本（事前登録 [5]）。c349na/mut_na.py と同じ作り。
使い方：python -I -X utf8 mut_fm.py <出力の表> <着手前のコミットの木> <使い捨ての木（この枝の写し）>...
使い捨ての木の SimCore を壊してビルドし、その突然変異が赤にするはずのクラスだけを回して、赤の件数を門ごとに予言と照らす。木は毎回元へ戻す。
着手前の木には足した試験の 9 クラスを置き、計器 TradeToGdp の公開だけを広げる（ほかの SimCore は着手前のまま＝何もしない実装）。"""
import os, re, subprocess, sys, queue, threading, collections
OUT, OLD, *TREES = sys.argv[1:]
S = 'PriceOfBread.SimCore/'; T = 'PriceOfBread.Tests/'
ALL = 'RealPayTests RegionPriceRebaseTests FxUnitCompareTests NewMapCarryOverTests CapitalAbroadShareTests StateSellerProceedsTests RegionMoveNotTradeTests FreedomDerivedTests FirstTradeFlowBaselineTests'.split()
G = {  # 試験の名（括弧の前）→ 門
 '人頭税の実質の負担は物価に依らず_予算表の見込みと一致する': 'G1', '社会保障と年金の請求は物価に比例し_予算表と一致する': 'G2', '招聘の人数は物価に依らず_物価だけが倍なら半分': 'G3', '港の建つ量は物価に依らない': 'G4',
 '熟練の歩は訓練の充足と国庫の支払い率の積で決まる': 'G5', '割譲は出した国と受けた国の貿易収支を動かさない': 'G6', '建国と再併合は親の貿易収支を動かさない': 'G6',
 '移る前後で金建ての値段と買える量が同じ': 'G7値段', '移る前後で月の流れと作り手の帳と国の支出の金建ての額が同じ': 'G7流れ', '移った次の月の所得税と土地税の請求は通貨の刻みに依らない': 'G7税', '移った次の月の贅沢の割り当ては金建てで同じ': 'G7贅沢',
 '為替が同じなら値段は1ビットも動かない': 'G7同じ為替', '建国の国は親の暦と豊凶を継ぎ_最初の月に豊凶も疫病も引かない': 'G8暦', '四半期の末に移った州は_その末の清算から新しい国の港の配線で取引する': 'G8配線',
 '清算所の払いは国庫へ入り総額が保存する': '見張り(2248)', '商人の居ない州でPOPが払えば国庫へ入り_計器は商人へ届かない額だけを数える': '見張り(2248)', '州を指さない払いも国営だけなら国庫へ入る': 'G10'}
CL = {'NewMapCarryOverTests': 'G8', 'FreedomDerivedTests': 'G9', 'FxUnitCompareTests': 'G11', 'CapitalAbroadShareTests': 'G11', 'FirstTradeFlowBaselineTests': '見張り(2248)'}
MU = [  # 名・クラス・予言（門→赤の件数）・直し
 ('mu0 対照（字を変えない）', ALL, {}, []),
 ('mu1 人頭税から物価を外す', ['RealPayTests'], {'G1': 2}, [('Fiscal.cs', '=> c.PollTaxRate * w.CostPriceLevel;', '=> c.PollTaxRate;')]),
 ('mu2 給付の式から物価を外す', ['RealPayTests'], {'G2': 2}, [('Fiscal.cs', 'perHead * w.CostPriceLevel * level * heads', 'perHead * level * heads')]),
 ('mu3 訓練へ支払い率を掛けない', ['RealPayTests'], {'G5': 1}, [('Military.cs', 'w.MilitaryTrainingFill * w.FiscalFundingRatio.Value;', 'w.MilitaryTrainingFill;')]),
 ('mu4 NotTrade を何もしない形にする', ['RegionMoveNotTradeTests'], {'G6': 3}, [('World.cs', '{ _prevTradeFlow += d; if', '{ if')]),
 ('mu5 建国の収穫の行を消す', ['NewMapCarryOverTests'], {'G8暦': 1}, [('Simulation.cs', ' World.HarvestFactor = parent.World.HarvestFactor;', '')]),
 ('mu6 売り手の条件を main の形へ戻す', ['StateSellerProceedsTests'], {'G10': 1}, [('InternationalMarket.cs', 'if (r is null && !(stateCut > 0)) return 0;', 'if (r is null) return 0;')]),
 ('mu7 港の単価から物価を外す', ['RealPayTests'], {'G4': 1}, [('MultiNationSim.cs', '_coef.PortBuildCostPerUnit * w.CostPriceLevel;', '_coef.PortBuildCostPerUnit;')]),
 ('mu8 招聘の費用から物価を外す', ['RealPayTests'], {'G3': 1}, [('MultiNationSim.cs', '_coef.RecruitCostPerHead * dst.CostPriceLevel * premium;', '_coef.RecruitCostPerHead * premium;')]),
 ('mu9 移る州の値段の換算を外す', ['RegionPriceRebaseTests'], {'G7値段': 2}, [('Territory.cs', 'm.Price = m.Price * from.FxRate / to.FxRate; m.ReservationWage = m.ReservationWage * from.FxRate / to.FxRate;', '')]),
 ('mu10 人の月の流れの換算を外す', ['RegionPriceRebaseTests'], {'G7流れ': 2, 'G7税': 2, 'G7贅沢': 2}, [('Model.cs', 'double k = from.FxRate / to.FxRate;', 'double k = 1.0;')]),
 ('mu11 自由度を貯める欄へ戻す', ['FreedomDerivedTests'], {'G9': 3}, [('World.cs', 'public double Freedom => Politics.FreedomFromLaws(Suffrage, Censorship);', 'public double Freedom { get; internal set; }'),
   ('Politics.cs', '        // 自由度は貯めない（', '        w.Freedom = FreedomFromLaws(w.Suffrage, w.Censorship); // （'), ('Simulation.cs', '        // 自由度は貯めない（', '        World.Freedom = Politics.FreedomFromLaws(World.Suffrage, World.Censorship); // （')]),
 ('mu12 外交の歩の直後の張り直しを外す', ['NewMapCarryOverTests'], {'G8配線': 1}, [('MultiNationSim.cs', '                RewirePorts();   // 講和の割譲の直後', '                // 講和の割譲の直後')]),
]
# 着手前の木：門ごとの赤（見張りの行＝物価 1・流行 0 年・残高 0 など は緑のまま）
WOLD = {'G1', 'G2', 'G3', 'G4', 'G5', 'G6', 'G7値段', 'G7流れ', 'G7税', 'G7贅沢', 'G8', 'G8暦', 'G8配線', 'G9', 'G10', 'G11'}
def rd(p): return open(p, 'rb').read()
def wr(p, b): open(p, 'wb').write(b)
def run(tree, cls):
    p = subprocess.run(['dotnet', 'test', f'{tree}/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '-p:NuGetAudit=false', '-nodeReuse:false', '--filter', '|'.join(f'FullyQualifiedName~.{c}.' for c in cls)], capture_output=True, cwd=tree)
    o = p.stdout.decode('utf-8', 'replace') + p.stderr.decode('utf-8', 'replace'); err = sorted(set(l.strip() for l in o.splitlines() if 'error ' in l and ('CS' in l or 'MSB' in l)))
    if err: return {'ビルドの失敗': err[0][:300]}, 'ビルドの失敗'
    red = {f'{m[1]}.{m[2]}': m[3].strip() for m in re.finditer(r'失敗 PriceOfBread\.Tests\.(\w+)\.(.+?) \[[^\n\]]*\]\s*\n\s*エラー メッセージ:\s*\n\s*([^\n]*(?:\n[^\n]*){0,3})', o)}
    return red, next((l.strip() for l in o.splitlines() if re.search(r'(成功|失敗)!\s+-失敗', l)), '件数の行が無い')
def gate(k):
    c, _, t = k.partition('.'); t = t.split('(')[0]; return G.get(t) or CL.get(c) or k
RES = {}
def note(name, want, red, tail):
    got = dict(sorted(collections.Counter(gate(k) for k in red).items()))
    m = re.search(r'失敗:\s*(\d+)', tail); full = m and int(m[1]) == len(red)
    ok = full and (set(got) == want if isinstance(want, set) else got == dict(sorted(want.items())))
    f = lambda d: ' '.join(sorted(d)) if isinstance(d, set) else ' '.join(f'{k}×{v}' for k, v in sorted(d.items())) or '無し'
    RES[name] = (f"{name}\t{f(want)}\t{f(got)}\t{'はい' if ok else '★いいえ'}\t{len(red)}\t{tail}", red); print(RES[name][0], flush=True)
q = queue.Queue()
for m in MU: q.put(m)
def work(tree):
    while True:
        try: name, cls, want, sub = q.get_nowait()
        except queue.Empty: return
        keep = {}
        try:
            for f, a, b in sub:
                p = f'{tree}/{S}{f}'; keep.setdefault(p, rd(p)); s = rd(p).decode('utf-8'); assert s.count(a) == 1, (name, f, a, s.count(a)); wr(p, s.replace(a, b).encode('utf-8'))
            note(name, want, *run(tree, cls))
        except AssertionError as e: note(name, want, {'字が合わない': str(e)}, '字が合わない')
        finally:
            for p, b in keep.items(): wr(p, b)
SRC = {c: rd(f'{TREES[0]}/{T}{c}.cs') for c in ALL}
def old():
    for c, b in SRC.items(): wr(f'{OLD}/{T}{c}.cs', b)
    p = f'{OLD}/{S}Instruments/InstrumentsScalars.cs'; s = rd(p).decode('utf-8'); a = '    static double TradeToGdp(World w)'
    if s.count(a) == 1: wr(p, s.replace(a, '    internal static double TradeToGdp(World w)').encode('utf-8'))
    note('muold 着手前の SimCore（何もしない実装）', WOLD, *run(OLD, ALL))
TH = [threading.Thread(target=work, args=(t,)) for t in TREES] + [threading.Thread(target=old)]
for t in TH: t.start()
for t in TH: t.join()
order = [m[0] for m in MU] + [k for k in RES if k.startswith('muold')]
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('突然変異\t予言の赤の門\t見た赤の門\t予言どおりか\t赤の件数\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f"{n}｜{' '.join(x.split())[:240]}\n" for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('\tはい\t' in RES[k][0] for k in order), '/', len(order))
