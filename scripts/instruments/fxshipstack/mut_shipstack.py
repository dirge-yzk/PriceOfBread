"""fx/shipstack 突然変異の台本（3 本の線〔国の船を国で一緒に使う・商船の注文を市場に立てる・港と船の値段〕を main m2412 へ合わせた木用）。
使い方：python -I -X utf8 mut_shipstack.py <使い捨ての木（この枝の写し）> <出力の表> [番号の並び 例 s0,s1,k3]
壊しは 1 つずつ。表は組ごと：s＝fx/shipshare の 17 件（港の門の 5 件は、門ごと消えたので外した＝新しい門は p が見る）・a＝main に在る海の荷の線の壊し 9 件（字だけ今の木へ合わせた）・k＝fx/shipmarket の 25 件・p＝fx/portprice の 25 件。
k と p は 2 つの線の台本（fxshipmarket・fxportprice）をそのまま読み、合わせて字の変わった 3 件だけここで替える。壊しの中身と予定の盤は変えない。
対照＝壊さない木。どの回も対照を 1 番に回し、緑の時だけ壊しを数える。当たり＝予定の盤が 1 つ残らず赤。書き換えはファイルごと元へ戻す。"""
import os, re, subprocess, sys, types
T, OUT = sys.argv[1:3]; S = 'PriceOfBread.SimCore/'; HERE = os.path.dirname(os.path.abspath(__file__)); B, TR, SM = (S + x + '.cs' for x in ('BilateralMarket', 'Transport', 'Simulation'))
def table(p):   # 線の台本の表だけを読む（走らせる段は読まない）
    m = types.ModuleType('m'); exec(compile(open(os.path.join(HERE, '..', p), encoding='utf-8').read().split("if __name__ == '__main__':")[0], p, 'exec'), m.__dict__); return m.MUT[1:]
TH = 'tr[t].r.LastTradeThrottle = !ice && cutTime > 0 ? (potTime - cutTime) / potTime : 1.0;'
CB = ' cutPot[t] += wC; cutHaul[t] += hC;'; CS = ' cutPot[nS] += kS * seaOwnW[s]; cutHaul[nS] += kS * seaOwnH[s] * 0.5;'; CT = 'cutTime = cutHaul[t] / c.ShipSailKmPerMonth + cutPot[t] * seaWait[t] * c.ShipSailPortMonths * 0.5;'
HS = 'double hS = wSea * seaKmA * 0.5;'; USE = 'useS = Transport.SailTimeOf(Ws, seaKmA, seaWait[snA], c);'
SHARE = [
 ('取り分を戻す（前の荷が 0 の州は船を使えない）', 'S1_', B, [('r.LastPortFrozen ? nn : i, linked', 'r.LastPortFrozen || !(r.LastTradePotential > 0) && W.Regions.Any(x => x.LastTradePotential > 0) ? nn : i, linked')]),
 ('国内を片端だけ引く', 'S2_', B, [(' if (poolS == poolT) useT += useS; }', ' }')]),
 ('国をまたぐ荷を売り手の国から引かない', 'S3_', B, [(' if (poolS != poolT) seaLeft[poolS] = SeaLeft(seaLeft[poolS], useS, qA); }', ' }')]),
 ('尽きた時に、その売り手だけを替える', 'S4_', B, [('!(buyerOut || tr[sellers[candS[k]].Node].pool == poolS)', '!(buyerOut || candS[k] == bestA)')]),
 ('〈売り切れていない時だけ〉の条件を残す', 'S4_', B, [('if (buyerOut || sellerOut)', 'if (buyerOut || sellerOut && !gone)')]),
 ('律速率を国の船の力÷国の荷にする', 'S5_S6_', B, [(TH, '{ double all6 = 0; for (int k6 = rowOff[tr[t].nation]; k6 < rowOff[tr[t].nation + 1]; k6++) all6 += seaHaulNew[k6] / c.ShipSailKmPerMonth + potNew[k6] * seaWait[k6] * c.ShipSailPortMonths * 0.5; tr[t].r.LastTradeThrottle = !ice && all6 > 1e-9 ? Math.Min(1.0, Transport.ShipPower(nations[tr[t].nation].World, c) / all6) : 1.0; }')]),
 ('律速率を船の力÷望んだ時間のまま', 'S10_', B, [(TH, 'tr[t].r.LastTradeThrottle = !ice && potTime > 1e-9 ? Math.Min(1.0, Transport.ShipPower(nations[tr[t].nation].World, c) / potTime) : 1.0;')]),
 ('財の並びを逆に', 'S5_S6_ S7_', B, [('dens[b].CompareTo(dens[a])', 'dens[a].CompareTo(dens[b])')]),
 ('凍った州に国の番号を渡す', 'H2_', B, [('r.LastPortFrozen ? nn : i, linked', 'i, linked')]),
 ('残りを四半期の頭だけで満たす', 'S12_', B, [('seaLeft[i] = Transport.ShipPower(W, c);', 'if (firstClearingOfQuarter) seaLeft[i] = Transport.ShipPower(W, c);')]),
 ('国内の引きに塵を残す', 'S13_', B, [('seaLeft[poolT] = SeaLeft(seaLeft[poolT], useT, qA);', 'seaLeft[poolT] = poolS == poolT ? seaLeft[poolT] - useT * qA : SeaLeft(seaLeft[poolT], useT, qA);')]),
 ('通らなかった荷を律速率の側で足し忘れる（売り手）', 'S5_S6_ S9_', B, [(CS, '')]),
 ('同（買い手）', 'S9_', B, [(CB, '')]),
 ('通らなかった荷を、荷ごとに時間へ直して 1 本で足す', 'S9b_', B, [(CB, ' cutPot[t] += hC / c.ShipSailKmPerMonth + wC * seaWait[t] * c.ShipSailPortMonths * 0.5;'), (CS, ' cutPot[nS] += kS * seaOwnH[s] * 0.5 / c.ShipSailKmPerMonth + kS * seaOwnW[s] * seaWait[nS] * c.ShipSailPortMonths * 0.5;'), (CT, 'cutTime = cutPot[t];')]),
 ('売り手の側の荷を、訳を見ずに全部足す', 'S17_ S18_', B, [('if (!SeaOpen(seaLeft[tr[pn].pool], Ws)) { seaOwnW[ps]', 'if (true) { seaOwnW[ps]')]),
 ('残りを重さで引く', 'H3_', B, [('useT = Transport.SailTimeOf(Ws, seaKmA, seaWait[t], c); ' + USE, 'useT = Ws; useS = Ws;')]),
 ('残りの塵を残す', 'H27_ S13_', B, [('q >= SeaRoom(left, use) - 1e-12 ? 0.0 : left - q * use;', 'left - q * use;')]),
]
SEA = [
 ('km を両端に丸ごと', 'H1_', B, [(HS, 'double hS = wSea * seaKmA;')]),
 ('港の待ちを両端で同じに読む', 'H24_', B, [(USE, 'useS = useT;')]),
 ('通らなかった荷の運びを足さない（買い手）', 'H25_', B, [(' seaHaulNew[t] += hC;', '')]),
 ('通らなかった荷の運びを足さない（売り手）', 'H25_', B, [(' seaHaulNew[nS] += hS;', '')]),
 ('順番待ちの倍を落とす（売り手の通らなかった荷の km）', 'H25b_', B, [('hP = wP * ks.SeaKm(', 'hP = q * ks.SeaKm(')]),
 ('順番待ちの倍を落とす（買い手の通らなかった荷の運び）', 'H25b_', B, [('hC = wC * kmP * 0.5;', 'hC = q * Ws * kmP * 0.5;')]),
 ('順番待ちの倍を落とす（通った荷の運び）', 'H25b_', B, [(HS, 'double hS = qA * Ws * seaKmA * 0.5;')]),
 ('設備を待ちから引かない', 'H5_', TR, [('return p - System.Math.Min(System.Math.Max(0, r.PortCapacity), p);', 'return p;')]),
 ('汽船の倍を 2.5 に戻す', 'H4_', TR, [('return t > 0 ? Sail(c) / t : c.ShipSailPortMonths / c.ShipSteamPortMonths;', 'return 2.5;')]),
]
FIX = {   # 合わせて字の変わった所（線の台本の古い字 → 今の木の字と壊し）
 '財の分けを 作れる量 に': ('double s = m.Stock + m.LastProduced, unit = ', 'double s = m.Stock; foreach (var py in r.Producers) if (py.GoodId == g) s += py.Capacity * py.LastInputFill; double unit = '),
 '貯蓄で縮めるのを忘れる': ('double f = due > held ? held / due : 1.0;', 'double f = 1.0;'),
 '注文を品切れに載せない': ('ShortOf(0, coreDemand + effDemand[gi], available);', 'ShortOf(0, coreDemand - shipOrd + effDemand[gi], available);'),   # main の (2430) で式が替わった
 '月の歩が注文を渡さない': ('taxBook.ByRegion[taxRi], ships?.Of(r), ports, shipDues[taxRi]);', 'taxBook.ByRegion[taxRi], null, ports, shipDues[taxRi]);'),
}
MUT = {'n0': ('壊さない（対照）', '', '', [])}
for key, rows in (('s', SHARE), ('a', SEA)): MUT.update({f'{key}{i}': r for i, r in enumerate(rows, 1)})
for key, p in (('k', 'fxshipmarket/mut_shipmarket.py'), ('p', 'fxportprice/mut_portprice.py')): MUT.update({f'{key}{i}': (n, w, f, [FIX.get(n, (a, z)) if key == 'k' else (a, z)]) for i, (n, w, f, a, z) in enumerate(table(p), 1)})
CLS = ('ShipShareTests', 'SeaLandFreightTests', 'SeaHaulTests', 'ShipBuyNationTests', 'ShipOrderMarketTests', 'ShipSelfHaulTests', 'PortGateTests', 'ShipCrewTests')
def lost(): return [f'{k} {n}：{a[:50]} が {c} か所' for k, (n, w, f, ed) in MUT.items() for a, z in ed if (c := open(f'{T}/{f}', 'rb').read().decode('utf-8').count(a)) != 1]
if __name__ == '__main__':
    if L := lost(): print('台本の誤り：' + '\n'.join(L)); sys.exit(2)
    if len(sys.argv) > 3 and sys.argv[3] == 'check': print(f'壊し {len(MUT) - 1} 件・場所は全て 1 つ'); sys.exit(0)
    todo = ['n0'] + [k for k in (sys.argv[3].split(',') if len(sys.argv) > 3 else MUT) if k != 'n0']; F = '|'.join(f'FullyQualifiedName~PriceOfBread.Tests.{x}.' for x in CLS); green = False; hits = 0; env = {**os.environ, 'DOTNET_CLI_UI_LANGUAGE': 'en'}
    def say(x): print(x, flush=True); open(OUT, 'a', encoding='utf-8', newline='\n').write(x + '\n')
    for k in todo:
        name, want, f, ed = MUT[k]; p = f'{T}/{f}'; b = open(p, 'rb').read() if f else b''; x = b.decode('utf-8')
        try:
            for a, z in ed: x = x.replace(a, z)
            if f: open(p, 'wb').write(x.encode('utf-8'))
            r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '-m:2', '--filter', F], capture_output=True, env=env)
        finally:
            if f: open(p, 'wb').write(b)
        s = r.stdout.decode('utf-8', 'replace'); red = sorted({m.group(1) for l in s.splitlines() if (m := re.match(r'\s*Failed PriceOfBread\.Tests\.\w+\.([^\s(]+)', l))}); m = re.search(r'Total:\s*(\d+)', s); n = int(m[1]) if m else 0
        err = sorted(set(re.findall(r'error CS[^\[]*', s)))[:2]
        if k == 'n0': green = n > 0 and not red and r.returncode == 0; say(f'n0 {name}\t試験 {n}・赤 {len(red)}\t{"緑" if green else "★緑でない＝壊しは数えない"}\t{" ".join(x[:24] for x in red)}{err or ""}'); continue
        ok = green and n > 0 and not err and all(any(x.startswith(w) for x in red) for w in want.split()); hits += ok
        say(f'{k} {name}\t予定 {want}\t試験 {n}・赤 {" ".join(x[:24] for x in red) or "無し"}\t{"予定どおり" if ok else "★違う"}{err or ""}')
    say(f'結び：壊し {len(todo) - 1}・予定の盤が赤 {hits}・対照 {"緑" if green else "緑でない"}＝{"期待どおり" if green and hits == len(todo) - 1 else "★期待どおりでない"}'); sys.exit(0 if green and hits == len(todo) - 1 else 1)
