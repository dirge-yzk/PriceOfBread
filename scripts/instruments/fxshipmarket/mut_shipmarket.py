"""fx/shipmarket 突然変異の台本。python -I -X utf8 mut_shipmarket.py <使い捨ての木（この枝の写し）> <出力の表> [番号の並び 例 0,1,2]
1 つずつ入れて ShipBuyNationTests・ShipOrderMarketTests・ShipSelfHaulTests を回し、予定（設計 root1230_shipmarket.md §8 の〈壊すと赤になる物〉・事前登録 measurements/fx_shipmarket_20261230_prereg.txt の 4 と 8）の盤が赤になるかを見て、元へ戻す。"""
import re, subprocess, sys
T, OUT = sys.argv[1:3]; S = 'PriceOfBread.SimCore/'
TR, B, E, C, I, SM = (S + x + '.cs' for x in ('Transport', 'BilateralMarket', 'EconomyStep', 'Catalog', 'InternationalMarket', 'Simulation'))
SW = 'id is SailingShipId or SteamshipId or WarshipId or IroncladId or DreadnoughtId ? 0.0 : TransportWeight(id);'
CORE = 'shipOrd = shipOrder[k]; coreDemand += shipOrd;'
FILL = 'x += pr.Capacity * pr.LastInputFill;'
MUT = [
 ('壊さない（対照）', '', '', '', ''),
 ('注文を核の段の和に足さない', 'A1_', E, CORE, 'shipOrd = shipOrder[k];'),
 ('取り置きを漁へも配る', 'A1_', E, 'double effResid = Math.Max(0, available - coreSold);', 'double effResid = Math.Max(0, available - coreSold) + shipOrd * rationNow;'),
 ('需要を 2 度足す', 'A1_', I, '        m.LastSold += buy;   // 国家の購入', '        m.LastDemand += buy; m.LastSold += buy;   // 国家の購入'),
 ('州の重みを 在庫＋先月の作り に', 'A13_', TR, FILL, 'x += 0; x += r.Markets[g].LastProduced;'),
 ('重みから材料の届きを外す', 'A14_', TR, FILL, 'x += pr.Capacity;'),
 ('重みから在庫を外す', 'A2_ A15_', TR, 'double x = r.Markets[g].Stock;', 'double x = 0;'),
 ('見込みを超えた分の上乗せを忘れる', 'A2_ A5_', TR, 'if (!(rem <= 0))', 'if (!(seenPower > 0))'),
 ('財の分けを 作れる量 に', 'A5_', TR, 'double s = m.Stock + m.LastProduced;', 'double s = m.Stock; foreach (var py in r.Producers) if (py.GoodId == g) s += py.Capacity * py.LastInputFill;'),
 ('汽船を隻数のまま足す', 'A5_', TR, 'double x = Math.Min(rem, seen[p] * power[p]);', 'double x = Math.Min(rem, seen[p] * c.ShipLoadPerUnit);'),
 ('1 人だけが払う', 'A7_', TR, 'InternationalMarket.Take(w, o.R, g, got, got * px, (w, payers));', 'InternationalMarket.Take(w, o.R, g, got, got * px, (w, payers.GetRange(0, 1)));'),
 ('貯蓄で縮めるのを忘れる', 'A9_', TR, 'double held = Budget(ShipPayers(w)), f = due > held ? held / due : 1.0;', 'double held = Budget(ShipPayers(w)), f = 1.0;'),
 ('海の重さを 6 に戻す', 'B1_ B2_ B4_', C, SW, 'TransportWeight(id);'),
 ('財の並びまで重さ 0', 'B2_', B, 'gdd.RefPrice / Math.Max(1e-9, Catalog.TransportWeight(gi0))', 'gdd.RefPrice / Math.Max(1e-9, Catalog.SeaWeight(gi0))'),
 ('海の残りの判定を戻す', 'B1_', B, 'weight > 0 ? left > 1e-12 * Math.Max(1e-9, weight) : left >= 0;', 'left > 1e-12 * Math.Max(1e-9, weight);'),
 ('凍った港を 0 のまま', 'B3_', B, 'seaLeft[nn] = -1.0;', 'seaLeft[nn] = 0.0;'),
 ('線路も重さ 0', 'B5_', C, 'id is SailingShipId or SteamshipId or WarshipId or IroncladId or DreadnoughtId ? 0.0', 'id is RailId or LocomotiveId or SailingShipId or SteamshipId or WarshipId or IroncladId or DreadnoughtId ? 0.0'),
 ('陸の道の割増も 0', 'B9_', B, 'kmW = land ? km : legs;', 'kmW = land ? 0 : legs;'),
 ('内陸の脚の割増も 0', 'B12_', B, 'kmW = land ? km : legs;', 'kmW = land ? km : 0;'),
 ('陸の潜在量を海の重さで', 'B9_ B12_', B, 'double wA = qA * Wg * potW;', 'double wA = qA * Ws * potW;'),
 ('下界を直し忘れる', 'B4_', B, 'selfHaul ? 0.0 : weightAdd, kmL', 'weightAdd, kmL'),
 ('道を km で選ぶ', 'B11_', B, 'if (byRoad != bySea) {', 'if (byRoad != byRoad) {'),
 ('注文を品切れに載せない', 'A1_ A16_', E, ': Math.Max(0, totalDemand - available);', ': Math.Max(0, totalDemand - shipOrd - available);'),
 ('月の歩が注文を渡さない', '月の歩', SM, 'taxClaims[taxRi], ships?.Of(r));', 'taxClaims[taxRi], null);'),
 ('内陸の運賃を貯蓄の足りに数えない', 'A9_', TR, 'due += q[i][k] * (ports[i].R.Markets[g].Price * (1.0 + ports[i].Haul.Fr));', 'due += q[i][k] * ports[i].R.Markets[g].Price;'),
 ('船の海の潜在量を立てる', 'B1_', B, 'double wSea = qA * Ws * potW;', 'double wSea = qA * Wg * potW;'),
]
if __name__ == '__main__':
    F = '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + x + '.' for x in ('ShipBuyNationTests', 'ShipOrderMarketTests', 'ShipSelfHaulTests'))
    for i in [int(x) for x in sys.argv[3].split(',')] if len(sys.argv) > 3 else range(len(MUT)):
        name, want, f, a, z = MUT[i]; p = f'{T}/{f}'; b = open(p, 'rb').read() if f else b''
        try:
            if f: assert b.count(a.encode()) == 1, (name, b.count(a.encode())); open(p, 'wb').write(b.replace(a.encode(), z.encode()))
            r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '--filter', F], capture_output=True)
        finally:
            if f: open(p, 'wb').write(b)
        s = r.stdout.decode('utf-8', 'replace'); red = sorted({m.group(1) for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.([^\s(]+)', l))})
        tail = [l.strip() for l in s.splitlines() if '合計:' in l or 'Total:' in l or 'error CS' in l][-1:]; ok = bool(tail) and 'error' not in tail[0] and (all(any(x.startswith(w) for x in red) for w in want.split()) if want else not red)
        line = f'm{i} {name}\t予定 {want or "無し"}\t赤 {" ".join(x[:24] for x in red) or "無し"}\t{"予定どおり" if ok else "違う"}\t{tail[0] if tail else "?"}'
        print(line, flush=True); open(OUT, 'a', encoding='utf-8', newline='\n').write(line + '\n')
