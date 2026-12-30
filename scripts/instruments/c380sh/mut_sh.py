# (2397) c380sh の突然変異：使い捨ての木で 1 件ずつ当てて、赤のはずのクラスだけを回し、戻す（事前登録 measurements/m2397_20261229_prereg_sh.txt の [A5]）
#   python -I -X utf8 mut_sh.py <使い捨ての木> <出力の置き場> <番,番…|all>
# 変え方は元の枝の台本と同じ（船の買い m1〜m18＝E:/PoB_work/shipbuy_ans/mut.py・補給の船 n1〜n9＝E:/PoB_work/supply70/full70/mut.py）。替えた所＝n9 の字だけ（計器の門を計器の中へ移したため）。
# 旧い形の物：船の買い m1〜m18 の宛て先は fx/shipmarket（商船の注文を市場に立てる線）が消した＝その木では当たらない。今の台本は scripts/instruments/fxshipmarket/mut_shipmarket.py。
# old＝着手前の本体（391031532 の Transport.cs と Simulation.cs を当てる）。補給の船を消した木ではビルドできないので、中間の頭の木だけで回す。
import re, subprocess, sys
W, OUT, pick = sys.argv[1:4]
S = 'PriceOfBread.SimCore/'; T, B, D, SM, IT = S + 'Transport.cs', S + 'BilateralMarket.cs', S + 'Diplomacy.cs', S + 'Simulation.cs', S + 'Instruments/InstrumentsTransport.cs'
n = lambda *c: '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + x + '.' for x in c)
SN, SC, SR, OT, SS, EL, TT, SL = 'ShipBuyNationTests', 'ShipBuyColumnTests', 'ShipReplaceTests', 'OpeningTransportTests', 'SupplyShipTests', 'EmptyLandGainTests', 'TransportTargetTests', 'SeaLandFreightTests'
bur = lambda w: f'(1.0 + {w}.Regions.Where(z9 => z9.Tier == RegionTier.Colonial).Sum(z9 => Colonial.ShipBurdenOf({w}, c, z9.Name, z9.SumPopulation())) * Colonial.SteamRelief({w}, c).Relief)'   # 消した負担の式
N1 = (T, '=> ShareBasis(w).TotalPot;', '=> ShareBasis(w).TotalPot * ' + bur('w') + ';'); N2 = (B, 'double shipCapNat = W.ShipCapacity;', 'double shipCapNat = W.ShipCapacity / ' + bur('W') + ';')
N3 = (B, 'Math.Max(0, nations[i2].World.ShipCapacity)', 'Math.Max(0, nations[i2].World.ShipCapacity / ' + bur('nations[i2].World') + ')'); N5 = (T, 'c.ShipFuelRate * w.ShipCapacity * w.ShipSteamShare.Value', 'c.ShipFuelRate * w.ShipCapacity / ' + bur('w') + ' * w.ShipSteamShare.Value')
M = [('0 壊さない（対照・全部のクラス）', [], n(SN, SC, SR, OT, SS, EL, TT, SL), []),
 ('m1 自分の州を先に買う', [(T, '        foreach (var s in ShipSellers(w, c, view))\n', '        var sl = ShipSellers(w, c, view); foreach (var bb in buyers) { int at = sl.FindIndex(x => ReferenceEquals(x.Src.Src, bb.R)); if (at > 0) { var z = sl[at]; sl.RemoveAt(at); sl.Insert(0, z); } }\n        foreach (var s in sl)\n')], n(SN), ['S3_']),
 ('m2 値段の順でなく州の番号の順', [(T, 'int d = x.Cost.CompareTo(y.Cost); if (d == 0)', 'int d = 0; if (d == 0)')], n(SN), ['S2_', 'S3_', 'S5_']),
 ('m3 汽船の倍を費用に入れない', [(T, '=> unit / Cap(c, g) +', '=> unit / c.TransportCapPerUnit +')], n(SN), ['S3_']),
 ('m4 先着順（縮めない）', [(T, 'f = stock < ask ? stock / ask : 1.0;', 'f = 1.0;')], n(SN, OT), ['S8_', 'S9_', 'TE2_']),
 ('m5 港までの運賃を 0', [(T, 'double fr = c.FreightRatePer10Mm * (km * k) / Diplomacy.DistanceNormKm;', 'double fr = 0;')], n(SN), ['S5_', 'S5b_']),
 ('m6 燃料の値段を売り手の州で読む', [(T, 'v.Cost(c, g, src.Unit), src));', 'src.Unit / v.Cap(c, g) + (g == c.ShipTier2GoodId ? c.ShipFuelRate * r.Markets[Catalog.CoalId].Price / c.TransportDecay : 0), src));')], n(SN), ['S7_']),
 ('m7 残りの需要を常に帆船へ', [(T, '        return pick >= 0 ? pick : sail;\n', '        return sail;\n')], n(SN), ['S6_']),
 ('m8 払えない残りも需要に記す', [(T, 'm.Price > 0 ? System.Math.Min(q, b.Bud / m.Price) : q;', 'q;')], n(SN), ['S6b_', 'S8_']),
 ('m9 開幕の合計を配り直さない', [(SM, 'perGood * ((double)buyers / seats)', 'perGood')], n(SN), ['S9_']),
 ('m10 海へ出る港の無い州も売り手に入れる', [(T, '            double km = SeaPortKm(r);\n            if (!double.IsFinite(km)) continue;\n', '            double km = SeaPortKm(r);\n            if (!double.IsFinite(km)) km = 0;\n')], n(SN), ['S9_']),
 ('m11 買い手を州の並びのまま足す', [(T, '        foreach (var r in ById(w))\n            if (r.InvestorPopIndex >= 0)\n', '        foreach (var r in w.Regions)\n            if (r.InvestorPopIndex >= 0)\n')], n(SN), ['S4_']),
 ('m12 燃料の平均を州の並びのまま足す', [(T, '        foreach (var r in ById(w))\n        {\n            if (!BuysShipFuel(r)) continue;\n', '        foreach (var r in w.Regions)\n        {\n            if (!BuysShipFuel(r)) continue;\n')], n(SN), ['S4_']),
 ('m13 港までの脚で線路を読まない', [(T, 'var (k, railK) = LandMul(w, c, r, railTarget, basis ?? (0.0, 0.0));', 'double rt = r.RailTrack; r.RailTrack = 0; var (k, railK) = LandMul(w, c, r, railTarget, basis ?? (0.0, 0.0)); r.RailTrack = rt;')], n(SN), ['S5b_']),
 ('m14 鉄道の分を売り手の州へ払わない', [(T, 'fr, k, railK, 0, 0);', 'fr, k, 0, 0, 0);')], n(SN), ['S5b_']),
 ('m15 自分の州と他の州の列を入れ替える', [(IT, 'if (ReferenceEquals(buyer, seller)) Own', 'if (!ReferenceEquals(buyer, seller)) Own')], n(SC), ['商船の買いの行き先']),
 ('m16 金と在庫の列を入れ替える', [(IT, 'F(b.ShortMoney), F(b.ShortStock)', 'F(b.ShortStock), F(b.ShortMoney)')], n(SC), ['商船の買いの行き先']),
 ('m17 帆船と汽船の列を入れ替える', [(IT, 'F(b.Sail), F(b.Steam)', 'F(b.Steam), F(b.Sail)')], n(SC), ['商船の買いの行き先']),
 ('m18 燃料の選びの量を常に 1', [(T, 'if (!(per > 0)) per = 1.0;', 'per = 1.0;')], n(SN), ['S7b_']),
 ('n1 目標へ (1＋負担) を戻す', [N1], n(SS, OT), ['H13_', 'H18_', 'TE1_']),
 ('n2 清算の船腹を ÷(1＋負担) へ戻す', [N2], n(SS), ['K1a_']),
 ('n3 運賃の配りを ÷(1＋負担) へ戻す', [N3], n(SS), ['K1b_']),
 ('n4 土地の見込みから船を抜く', [(D, 'return new(tax, burden * Colonial.SteamRelief(w, c).Relief * rates.ShipPerBurden);', 'return new(tax, 0.0 * burden * Colonial.SteamRelief(w, c).Relief * rates.ShipPerBurden);')], n(EL), ['近い土地は取り遠い土地は取らない']),
 ('n5 商人の燃料から補給の分を引く', [N5], n(SS), ['K1c_']),
 ('n6 土地の見込みの船腹を半分に読む', [(D, '(w.ShipCapacity * c.TransportDecay * refPerCap', '(0.5 * w.ShipCapacity * c.TransportDecay * refPerCap')], n(SS), ['H14_']),
 ('n7 着手の前の補給の船の規則を丸ごと（n1・n2・n3・n5）', [N1, N2, N3, N5], n(SS), ['H13_', 'K1a_', 'K1b_', 'K1c_']),
 ('n8 計器の海の容量の船腹を半分に読む', [(IT, 'Transport.SeaCapacity(w.ShipCapacity, sh,', 'Transport.SeaCapacity(0.5 * w.ShipCapacity, sh,')], n(SS), ['K1e_']),
 ('n9 本体の月の歩から計器の月の見張りを抜く', [(SM, 'Instruments.LandMonth(World);', '')], n(EL), ['侵略の表の5年後の土地の数は']),
]
def git(*a): return subprocess.run(['git', *a], cwd=W, capture_output=True).stdout
def run(k, N, flt, want):
    """N＝{道: 新しい中身（バイト）}。終わったら元へ戻す"""
    O = {f: open(f'{W}/{f}', 'rb').read() for f in N}
    try:
        for f, x in N.items(): open(f'{W}/{f}', 'wb').write(x)
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--nologo', '-m:4', '--filter', flt], cwd=W, capture_output=True, text=True, encoding='utf-8', errors='replace')
        t = r.stdout + r.stderr; open(f'{OUT}/mut_{k.split()[0]}.log', 'w', encoding='utf-8', newline='\n').write(t)
        red = sorted(set(re.findall(r'^\s+(?:失敗|Failed) (?:PriceOfBread\.Tests\.)?(.+?) \[', t, re.M))); end = re.findall(r'(?:成功|失敗|Passed|Failed)!.*', t)[-1:]
        built = bool(end) and ' error ' not in t; ok = built and (all(any(x in y for y in red) for x in want) if want else not red and r.returncode == 0)
        print(k, '予定 ' + ('・'.join(want) or '緑'), ('緑' if not red else f'赤 {len(red)}：' + '・'.join(red)) if built else 'ビルド誤りか試験 0', '一致' if ok else '★不一致', re.sub(r'\s+', ' ', end[0]) if end else '', sep='\t', flush=True)
    finally:
        for f, o in O.items(): open(f'{W}/{f}', 'wb').write(o)
for k, E, flt, want in M:
    if pick != 'all' and k.split()[0] not in pick.split(','): continue
    N = {f: open(f'{W}/{f}', 'rb').read().decode('utf-8') for f, _, _ in E}
    for f, a, b in E: assert N[f].count(a) == 1, (k, f, N[f].count(a)); N[f] = N[f].replace(a, b)
    run(k, {f: x.encode('utf-8') for f, x in N.items()}, flt, want)
if 'old' in pick.split(','):   # 今の S4 は新しい関数を直に呼ぶ＝着手前の本体では、その前の版の試験（21471dafe）を使う
    TF = 'PriceOfBread.Tests/ShipBuyNationTests.cs'; run('old 着手前の本体（船の買い）', {T: git('show', f'391031532:{T}'), SM: git('show', f'391031532:{SM}'), TF: git('show', f'21471dafe:{TF}')}, n(SN), ['S1_', 'S2_', 'S3_', 'S6_', 'S7_', 'S8_'])
print('終わり', flush=True)
