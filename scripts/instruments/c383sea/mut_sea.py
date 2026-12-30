# (2410) c383sea 突然変異（事前登録 measurements/m2410_20261230_prereg_sea.txt の [5]＝枝 fx/seahaul の台本 full73.yml の mut.py を手元の使い捨ての木用に直した物。壊しの中身と当たりの決まりは同じ）
#   python -I -X utf8 mut_sea.py <使い捨ての木> <書き出し先> [番号…]
#   組 A（m1〜m17）の対照＝n0、組 B（x1〜x5）の対照＝x0。対照がビルドでき・試験が 1 本以上走り・赤 0 の時だけ、その組の壊しを数える。
#   壊し 1 件につき、予定の盤のクラスだけを回す。当たり＝予定に挙げた盤が 1 つ残らず赤。1 本も走らないのは赤と数えない。引数の値ごとに別の名で数える。
import collections as C, os, re, subprocess, sys
os.environ['DOTNET_CLI_UI_LANGUAGE'] = 'en'
W, OUT = sys.argv[1].rstrip('/') + '/', sys.argv[2]; only = sys.argv[3:]; S = 'PriceOfBread.SimCore/'; T, B, D, M, G, V = (S + x + '.cs' for x in ('Transport', 'BilateralMarket', 'Diplomacy', 'MultiNationSim', 'World', 'Instruments/InstrumentsPeaceVa'))
N = {
 'm1': ('km を両端に丸ごと', [(B, 'double hS = wA * seaKmA * 0.5;', 'double hS = wA * seaKmA;')], 'H1'),
 'm2': ('港の月を抜く（州の時間）', [(T, 'internal static double SailTime(Region r, Coefficients c) => System.Math.Max(0, r.LastSeaHaul) / c.ShipSailKmPerMonth + WaitWeight(r) * c.ShipSailPortMonths * 0.5;', 'internal static double SailTime(Region r, Coefficients c) => System.Math.Max(0, r.LastSeaHaul) / c.ShipSailKmPerMonth;'), (T, 'internal double Sail(Coefficients c) => Haul / c.ShipSailKmPerMonth + Wait * c.ShipSailPortMonths * 0.5;', 'internal double Sail(Coefficients c) => Haul / c.ShipSailKmPerMonth;')], 'H2・H4'),
 'm3': ('残りを重さで引く', [(B, 'useT = Transport.SailTimeOf(Wg, seaKmA, seaWait[t], c); useS = Transport.SailTimeOf(Wg, seaKmA, seaWait[snA], c);', 'useT = Wg; useS = Wg;')], 'H3'),
 'm4': ('汽船の倍を 2.5 に戻す', [(T, 'return t > 0 ? Sail(c) / t : c.ShipSailPortMonths / c.ShipSteamPortMonths;', 'return 2.5;')], 'H4'),
 'm5': ('港の設備を容量へ足す', [(B, 'shipPower * Transport.SeaShare(shareBasis, tr[k].r, c);', 'shipPower * Transport.SeaShare(shareBasis, tr[k].r, c) + tr[k].r.PortCapacity;')], 'H20'),
 'm6': ('設備を待ちから引かない', [(T, 'return p - System.Math.Min(System.Math.Max(0, r.PortCapacity), p);', 'return p;')], 'H5'),
 'm7': ('石炭を海にいる割合なしで焚く', [(T, 'internal double AtSeaShare(Coefficients c) { double t = Steam(c); return t > 0 ? Haul / c.ShipSteamKmPerMonth / t : 0.0; }', 'internal double AtSeaShare(Coefficients c) => 1.0;')], 'H6'),
 'm8': ('凍った時に運びへ 0 を書く', [(B, 'tr[t].r.LastSeaHaul = seaHaulNew[t]; }', 'tr[t].r.LastSeaHaul = seaHaulNew[t]; } else tr[t].r.LastSeaHaul = 0;')], 'SeaLandFreightTests.H1・SeaLandFreightTests.H2'),
 'm9': ('運賃を船腹の比で配る', [(B, 'Math.Max(0, Transport.ShipPower(nations[i2].World, c))', 'Math.Max(0, nations[i2].World.ShipCapacity)')], 'H19'),
 'm10': ('律速率の分母を重さのまま', [(B, 'potTime = seaHaulNew[t] / c.ShipSailKmPerMonth + potential * seaWait[t] * c.ShipSailPortMonths * 0.5;', 'potTime = potential;')], 'H20'),
 'm11a': ('港の門を足さない（投資家）', [(M, ' && Transport.PortWaits(r) &&', ' &&')], 'H22'),
 'm11b': ('港の門を足さない（国庫）', [(G, ' || !Transport.PortWaits(r) ||', ' ||')], 'H22'),
 'm12': ('見込みが船腹をそのまま読む', [(D, 'double ships = Transport.CarryWeight(w, c, work) / c.TransportCapPerUnit;', 'double ships = w.ShipCapacity / c.TransportCapPerUnit;')], 'H23'),
 'm13a': ('通らなかった荷の運びを足さない（買い手）', [(B, ' seaHaulNew[t] += q * Wg * potW * kmP * 0.5;', '')], 'H25'),
 'm13b': ('通らなかった荷の運びを足さない（売り手）', [(B, ' seaHaulNew[sellers[s].Node] += wS * kmS * 0.5;', '')], 'H25'),
 'm14': ('買った汽船を力のまま船腹へ足す', [(T, 'add = got * c.ShipLoadPerUnit;', 'add = got * s.Power;')], 'H26'),
 'm15': ('港の待ちを両端で同じに読む', [(B, 'useS = Transport.SailTimeOf(Wg, seaKmA, seaWait[snA], c);', 'useS = useT;')], 'H24'),
 'm16a': ('順番待ちの倍を落とす（売り手の通らなかった荷の km）', [(B, 'seaWantH[ps] += q * potW * ks.SeaKm(', 'seaWantH[ps] += q * ks.SeaKm(')], 'H25b'),
 'm16b': ('順番待ちの倍を落とす（買い手の通らなかった荷の運び）', [(B, 'seaHaulNew[t] += q * Wg * potW * kmP * 0.5;', 'seaHaulNew[t] += q * Wg * kmP * 0.5;')], 'H25b'),
 'm16c': ('順番待ちの倍を落とす（通った荷の運び）', [(B, 'double hS = wA * seaKmA * 0.5;', 'double hS = qA * Wg * seaKmA * 0.5;')], 'H25b'),
 'm17': ('海の残りの塵を残す', [(B, 'q >= SeaRoom(left, use) - 1e-12 ? 0.0 : left - q * use;', 'left - q * use;')], 'H27(buyerEnd: False)・H27(buyerEnd: True)'),
 'x1': ('買い手の海が開いていても買い手の側へ書く', [(B, 'needB = !buyerSea && want - wantBuyQ > 0;', 'needB = want - wantBuyQ > 0;')], 'H27(buyerEnd: False)・SeaLandFreightTests.B4'),
 'x2': ('番でない行の眠りの印を付けない', [(B, 'if (ts is not null) ts.Outcome(Instruments.TsOutIdle); m.ClearFailLp = lp; continue;', 'if (ts is not null) ts.Outcome(Instruments.TsOutIdle); m.ClearFailLp = 0; continue;')], 'ClearingScopeTests.番でない'),
 'x3': ('値上がりでも起きない', [(B, 'm.ClearFailLp > 0 && !(lp > m.ClearFailLp)) continue;', 'm.ClearFailLp > 0) continue;')], 'ClearingScopeTests.番でない'),
 'x4': ('月の列を 1 つずらす', [(V, '.Value = monthAbs;', '.Value = monthAbs - 1;')], 'InstrumentsPeaceVaTests.月の列'),
 'x5': ('計器が世界を動かす', [(V, 'if (!PvWanted()) return;\n        PvMonths', 'if (!PvWanted()) return; if (Wants("wars_s")) foreach (var p in d.Powers) p.Military *= 1.0000001;\n        PvMonths')], 'InstrumentsPeaceVaTests.月の列'),
}
GRP = {'n0': ('SeaHaulTests.', 'SeaLandFreightTests.', 'SupplyShipTests.'), 'x0': ('SeaHaulTests.H27', 'SeaLandFreightTests.B4', 'ClearingScopeTests.番でない', 'InstrumentsPeaceVaTests.月の列')}
CASES = [('n0', '壊さない（組 A の対照）', [], '')] + [(k, *v) for k, v in N.items() if k[0] == 'm'] + [('x0', '壊さない（組 B の対照）', [], '')] + [(k, *v) for k, v in N.items() if k[0] == 'x']
def run(*c): return subprocess.run(c, cwd=W, capture_output=True, text=True, encoding='utf-8', errors='replace')
KEEP = {f: open(W + f, 'rb').read() for f in (T, B, D, M, G, V)}
def restore():
    for f, b in KEEP.items():
        if open(W + f, 'rb').read() != b: open(W + f, 'wb').write(b)
def hit(want, bad):
    """予定の盤の名（〈組.番号〉か〈番号〉、括弧は引数の値）が、赤の名の中に在るか"""
    head, _, arg = want.partition('('); head = head if '.' in head else 'SeaHaulTests.' + head; cls, no = head.split('.', 1)
    return any(x.startswith(cls + '.') and re.search(r'(^|_)' + re.escape(no) + (r'(_|$|\()' if no[0] == 'H' or no[0] == 'B' else ''), x.split('.', 1)[1]) and ('(' + arg in x if arg else True) for x in bad)
def need(want): return sorted({x.split('.')[0] + '.' if '.' in x.partition('(')[0] else 'SeaHaulTests.' for x in want.split('・')}) if '番でない' not in want else ('ClearingScopeTests.番でない',)
def judge(want, bad, total, green):
    """(数えるか, 当たったか, 字)"""
    miss = [w for w in want.split('・') if not hit(w, bad)]
    if not green: return False, False, '数えない（対照が緑でない）'
    return (True, False, '走った試験が 0 本＝外れ') if not total else (True, not miss, '予定の盤が赤' if not miss else '★予定の盤が緑のまま：' + '・'.join(miss))
if __name__ == '__main__':
    green = {}; n = C.Counter()
    with open(OUT, 'a', encoding='utf-8') as o:
        def say(x): o.write(x + '\n'); o.flush()
        for k, name, ed, want in CASES:
            g = 'n0' if k[0] in 'nm' else 'x0'; ctl = k == g
            if only and k not in only and k not in ('n0', 'x0') or only and ctl and not any(x[0] == ('m' if k == 'n0' else 'x') or x == k for x in only): continue
            restore(); wrong = ''; n['壊し'] += not ctl
            for f, a, b in ed:
                s = open(W + f, 'rb').read().decode('utf-8')
                if s.count(a) != 1: wrong = f'{a[:50]} の場所が {s.count(a)} 件＝台本の誤り'; break
                open(W + f, 'wb').write(s.replace(a, b).encode('utf-8'))
            if wrong: say(f'{k} {name}\t★{wrong}'); continue
            r = run('dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '-v', 'q', '-nodeReuse:false', '-m:2')
            if r.returncode: say(f'{k} {name}\t★ビルドの誤り {sorted(set(re.findall("error [^[]*", r.stdout)))[:3]}'); green[g] = green.get(g, False); continue
            r = run('dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--no-build', '--filter', '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + x for x in (GRP[g] if ctl else need(want)))); t = r.stdout + r.stderr
            bad = sorted(set(re.findall(r'PriceOfBread\.Tests\.(\w+\.\w+(?:\([^\n]*\))?) \[FAIL\]', t))); m = re.search(r'Total:\s*(\d+)', t); total = int(m[1]) if m else 0
            if ctl: green[g] = total > 0 and not bad and r.returncode == 0; say(f'{k} {name}\t試験 {total}・赤 {len(bad)}\t{"緑" if green[g] else "★緑でない＝この組の壊しは数えない"}\t{"・".join(bad)}'); continue
            c, h, w = judge(want, bad, total, green.get(g, False)); n['数えた'] += c; n['当たり'] += h; say(f'{k} {name}（予定 {want}）\t試験 {total}・赤 {len(bad)}\t{w}\t{"・".join(bad)}')
        restore(); ok = n['壊し'] == n['数えた'] == n['当たり'] > 0
        say(f'結び：壊し {n["壊し"]}・数えた {n["数えた"]}・予定の盤が赤 {n["当たり"]}・対照 {"・".join(f"{k} " + ("緑" if v else "緑でない") for k, v in green.items())}＝{"期待どおり" if ok else "★期待どおりでない"}')
