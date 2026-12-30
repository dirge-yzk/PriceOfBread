"""fx/portprice 突然変異の台本。python -I -X utf8 mut_portprice.py <使い捨ての木（この枝の写し）> <出力の表> [番号の並び 例 0,1,2]
1 つずつ入れて PortGateTests・ShipCrewTests・SeaHaulTests を回し、予定（設計 root1230_portgate.md §7 の〈壊し〉と、乗組・開幕の足し）の盤が赤になるかを書く。書き換えはファイルごと元へ戻す。"""
import re, subprocess, sys
T, OUT = sys.argv[1:3]; S = 'PriceOfBread.SimCore/'
TR, E, M, W, D, I = (S + x + '.cs' for x in ('Transport', 'EconomyStep', 'MultiNationSim', 'World', 'Diplomacy', 'Simulation'))
SOLVE = '''        var c = World.Coef;
        Transport.OpenPorts(World, c);   // 開幕の港＝門の行き着く所。その待ちで船腹を解く（計器の目標も同じ待ちで計る）
        if (ins) Instruments.TeBefore(World);
'''
WANT = 'return System.Math.Min(gap, built - left + gap * System.Math.Min(1.0, Calendar.PerMonthToPerQuarter(gain - keep) / unitCost));'
SPLIT = 'return new(units, unit, investor * f, state * f);'
MUT = [
 ('壊さない（対照）', '', '', '', ''),
 ('減った分の埋めを落とす', 'P5_P7_P8_ P5_P7_P8b', TR, WANT, WANT.replace('built - left + gap', 'gap')),
 ('人の不足を船の目標に入れる', 'Q1_', TR, 'return work.Sail(c) / work.Mix(w.ShipSteamShare, c);', 'return work.Sail(c) / work.Mix(w.ShipSteamShare, c) / System.Math.Max(1e-9, CrewFill(w, c));'),
 ('持つ費用を引き忘れる', 'P2_P3_P11 P5_P7_P8_', TR, WANT, WANT.replace('(gain - keep)', '(gain)')),
 ('港の月を両端で数える', 'P1_ P2_得', TR, 'return gain * 0.5;', 'return gain;'),
 ('減る前の設備で足りない分を計る', 'P5_P7_P8_ P5_P7_P8b', TR, 'gap = potential - left;', 'gap = potential - built;'),
 ('片方の財布を先に使い切る', 'P2_P3_P11', TR, SPLIT, 'return new(units, unit, System.Math.Min(investor, due), System.Math.Min(state, System.Math.Max(0, due - investor)));'),
 ('足りない分で止めない', 'P5_P7_P8_ P5_P7_P8b', TR, WANT, 'return built - left + gap * (Calendar.PerMonthToPerQuarter(gain - keep) / unitCost);'),
 ('尽きた国の門を残す', 'P9_', TR, 'if (view.Gain == 0 || !r.IsPort', 'if (view.Gain == 0 || w.Regions.TrueForAll(x => x.LastTradeThrottle >= 1.0) || !r.IsPort'),
 ('製材を買わずに工賃にする', 'P2_P3_P11 P4_P6_', M, 'double got = Math.Min(lumber, mk.Stock), done = lumber > 0 ? got / lumber : 1.0;', 'double got = 0, done = 1.0 + lumber * mk.Price / Math.Max(1e-300, units * _coef.PortLaborPerUnit * r.Markets[Catalog.LaborId].Price);'),
 ('請求だけ旧の式', 'P2_P3_P11', W, 'Transport.PortBillOf(this, r, Coef, view, new Share(1.0)).State;', 'PortStateBudget(r, view.Throughput);'),
 ('建設費に物価を 2 度掛ける', 'P2_P3_P11 P4_P6_', TR, '=> c.PortLaborPerUnit * r.Markets[Catalog.LaborId].Price + c.PortLumberPerUnit * r.Markets[Catalog.LumberId].Price;', '=> c.PortLaborPerUnit * r.Markets[Catalog.LaborId].Price * 3 + c.PortLumberPerUnit * r.Markets[Catalog.LumberId].Price * 3;'),
 ('乗組を船の選びに入れ忘れる', 'Q2_', TR, '=> (unit + Crew + (', '=> (unit + ('),
 ('乗組を港の得に入れ忘れる', 'P2_得', TR, '* keep / c.ShipLoadPerUnit + crew);', '* keep / c.ShipLoadPerUnit);'),
 ('届いた比を船の力に掛けない', 'Q1_', TR, 'Mix(w.ShipSteamShare, c) * CrewFill(w, c);', 'Mix(w.ShipSteamShare, c);'),
 ('払えない国でも乗組がそろう', 'Q1b_', TR, 'return (1.0 - missing) * (due > held ? held / due : 1.0);', 'return 1.0 - missing;'),
 ('乗組の注文を市場に立てない', '乗組は労働の市場で', TR, 'all[^1] = q; return all;', 'all[^1] = 0; return all;'),
 ('乗組の労働を在庫へ取り置く', '乗組は労働の市場で', E, 'if (shipOrd > 0 && gi != Catalog.LaborId) { double held', 'if (shipOrd > 0) { double held'),
 ('輪の財の比に乗組を入れない', '乗組の注文が大きい月', E, '(shipOrder?.Length > coef.ShipGoodIds.Length ? shipOrder[^1] : 0.0)', '0.0'),
 ('払えない賃金の分を戻さない', '払えない賃金の分', TR, 'if (f < 1.0) { double back', 'if (f < 0.0) { double back'),
 ('1 人だけが賃金を払う', '乗組は労働の市場で', TR, 'InternationalMarket.PaySales((w, payers), r, Catalog.LaborId, got * m.Price * f, w);', 'InternationalMarket.PaySales((w, payers.GetRange(0, 1)), r, Catalog.LaborId, got * m.Price * f, w);'),
 ('船の代金が乗組の分まで使う', 'Q1b_', TR, 'held = System.Math.Max(0, held - wages);', ''),
 ('開幕の港で費用を見ない', '開幕の港は', TR, 'r.InvestorPopIndex >= 0 && view.Gain > PortKeepCost(w, c, PortUnitCost(r, c)) ?', 'r.InvestorPopIndex >= 0 ?'),
 ('土地の損得を重さ 6 の船で数える', 'H23_ H23b_', D, 'Transport.CarryWeight(w, c, work) / c.TransportCapPerUnit;', 'Transport.CarryWeight(w, c, work) / c.ShipLoadPerUnit;'),
 ('国庫の分の製材の代金を払わない', 'P11b_ P2_P3_P11', M, 'Catalog.LumberId, 0, wood * stateShare, (w, null)', 'Catalog.LumberId, 0, 0, (w, null)'),
 ('開幕の計器を港の前に読む', '開幕の計器', I, SOLVE, SOLVE.replace('        if (ins) Instruments.TeBefore(World);\n', '').replace('        var c = World.Coef;\n', '        if (ins) Instruments.TeBefore(World);\n        var c = World.Coef;\n')),
]
if __name__ == '__main__':
    F = '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + x + '.' for x in ('PortGateTests', 'ShipCrewTests', 'SeaHaulTests'))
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
