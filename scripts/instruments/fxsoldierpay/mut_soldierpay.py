"""fx/soldierpay 突然変異の台本。python -I -X utf8 mut_soldierpay.py <木（この枝・書き換えて戻す）> <出力の表> [番号の並び 例 0,1,2]
1 つずつ入れて VolunteerPayTests を回し、予定（事前登録 measurements/soldierpay_20261230_prereg.txt [4]）の試験が赤になるかを見て、元へ戻す。予定は試験の名の頭（門N_・計器）で書く。"""
import re, subprocess, sys
T, OUT = sys.argv[1:3]; S = 'PriceOfBread.SimCore/'; M = S + 'Military.cs'; J = S + 'Meritocracy.cs'; V = S + 'Instruments/InstrumentsSoldierVac.cs'
LAW = '        if (w.ConscriptionLaw >= ConscriptionLaw.Selective) return 1.0;\n        double k = seat'
DIV = 'double k = seat / Math.Max(soldiers, Meritocracy.OnePerson);'
MAX = 'return k > 1 ? k : 1.0;'
MINE = 'if (inc <= (t.IsSoldier ? own : own * premium)) continue;'
BASE = '* VolunteerPayMultiple(w, seat, size);'
MUT = [
 ('壊さない（対照）', '', []),
 ('空席の倍を掛けない（k＝1）', '門1_ 門5_ 門7_ 門8_ 門9_', [(M, MAX, 'return 1.0;')]),
 ('国で 1 つの倍にする', '門1_', [(M, BASE, '* VolunteerPayMultiple(w, seatsNat, w.SoldierSizeK());')]),
 ('max を外す（兵が多い州の給料が下がる）', '門2_', [(M, MAX, 'return double.IsNaN(k) ? 1.0 : k;')]),
 ('徴兵制にも掛ける', '門2_', [(M, LAW, '        double k = seat'), (M, 'if (!keep) seatsNat = EstablishmentOf(', 'seatsNat = EstablishmentOf(')]),
 ('割る数を兵だけにする', '門3_', [(M, DIV, 'double k = seat / soldiers;')]),
 ('席÷(兵＋1 人) へ戻す', '門3_', [(M, DIV, 'double k = seat / (soldiers + Meritocracy.OnePerson);')]),
 ('兵 0 の国の受け取りの比を 0 で返す', '門4_', [(J, 'return den > 1e-9 ? num / den : w.FiscalFundingRatio.Value;', 'return den > 1e-9 ? num / den : 0;')]),
 ('空席で増えた分を働き手の分に数えない', '門5_', [(J, 'cash + (k - 1.0) * regular', 'cash')]),
 ('受け取りの比の分母に倍を掛けない', '門5_', [(J, 'SeatUnit(w, c, Military.VolunteerPayMultiple(w, seat, s.Size), regular', 'SeatUnit(w, c, 1.0, regular')]),
 ('兵の席にも 1.5 倍を掛ける', '門6_', [(J, MINE, 'if (inc <= own * premium) continue;')]),
 ('全部の職で 1.5 倍を外す', '門6_', [(J, MINE, 'if (inc <= own) continue;')]),
 ('兵の席の比べを消す', '門6_', [(J, MINE, 'if (!t.IsSoldier && inc <= own * premium) continue;')]),
 ('予測が今の段の席を読む', '門8_', [(M, 'SoldierPay(w, c, level, out double cashFull);', 'SoldierPay(w, c, w.MilitarySpending.Value, out double cashFull);')]),
 ('艦の予算だけ空席の分を数えない', '門8_', [(M, '=> SoldierPay(w, c, level ?? w.MilitarySpending.Value, out _);', '=> SoldierPay(w, c, 0.0, out _);')]),
 ('請求だけ空席の分を数えない', '門1_ 門9_', [(S + 'Simulation.cs', 'Military.SoldierPay(World, World.Coef, World.MilitarySpending.Value, out', 'Military.SoldierPay(World, World.Coef, 0.0, out')]),
 ('受け取りの側だけを増やす', '門9_ 門10_', [(S + 'EconomyStep.cs', 'sp.EarnedPerMonth += new MoneyPerMonth(pay);', 'sp.EarnedPerMonth += new MoneyPerMonth(1.5 * pay);')]),
 ('計器の満額に空席の倍を掛けない', '計器', [(V, 'w.ConscriptionLaw >= ConscriptionLaw.Selective || !(natMan > 1e-9) ? 1.0', 'natMan > -1 ? 1.0')]),
 ('計器の出し手を全部農民に数える', '計器', [(V, '.Enter[k] += moved;', '.Enter[0 * k] += moved;')]),
 ('予測の艦に使える額が今の段の枠を読む', '門8_', [(S + 'EconomyStep.cs', 'double at = level ?? world.MilitarySpending.Value,', 'double at = world.MilitarySpending.Value,')]),
]
sel = [int(x) for x in sys.argv[3].split(',')] if len(sys.argv) > 3 else range(len(MUT))
for i in sel:
    name, want, ed = MUT[i]; keep = {}
    try:
        for f, o, n in ed:
            p = f'{T}/{f}'; b = open(p, 'rb').read(); keep.setdefault(p, b); assert b.count(o.encode()) == 1, (f, o, b.count(o.encode())); open(p, 'wb').write(b.replace(o.encode(), n.encode()))
        r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '--filter', 'FullyQualifiedName~PriceOfBread.Tests.VolunteerPayTests.'], capture_output=True)
    finally:
        for p, b in keep.items(): open(p, 'wb').write(b)
    s = r.stdout.decode('utf-8', 'replace'); red = sorted({m.group(1) for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.([^\s(]+)', l))})
    tail = [l.strip() for l in s.splitlines() if '合計:' in l or 'Total:' in l or 'error CS' in l][-1:]; w = want.split(); ok = tail and 'error' not in tail[0] and (all(any(x.startswith(k) for x in red) for k in w) if w else not red)
    line = f'm{i} {name}\t予定 {want or "無し"}\t赤 {" ".join(x.split("_")[0] if x[0] == "門" else "計器" for x in red) or "無し"}\t{"予定どおり" if ok else "違う"}\t{tail[0] if tail else "?"}'
    print(line, flush=True); open(OUT, 'a', encoding='utf-8', newline='\n').write(line + '\n')
