"""fx/germspread 突然変異の台本。python -I -X utf8 mut_germspread.py <使い捨ての木（この枝の写し）> <出力の表> [番号の並び 例 0,1,2]
1 つずつ入れて BookReachTests を回し、赤になった試験が予定（事前登録 measurements/germspread_20261230_prereg.txt [3]）を含むかを見て、元へ戻す。"""
import re, subprocess, sys
T, OUT = sys.argv[1:3]; S = 'PriceOfBread.SimCore/'; DIS = S + 'Discovery.cs'; CAT = S + 'Catalog.cs'; MN = S + 'MultiNationSim.cs'; W = S + 'World.cs'; IDN = S + 'Instruments/InstrumentsIdn.cs'
SRC = 'Known(a.Discovered, BookRows[slot - SpreadRows.Length]) ? 1.0 : 0.0;'; X = 'double x = (contact is not null && row < contact.Length ? contact[row] : 0) + BookReach(reach, row);'
LINK = 'double link = c.DiffusionWeight * (pf[a][b] / worldFlow) * media[a] * media[b];'; READ = 'reach is not null && s < reach.Length ? reach[s] : 0.0;'
SLOT = 'Select(r => System.Array.IndexOf(SpreadRows, r)).ToArray();'
MUT = [
 ('壊さない（対照）', '', []),
 ('印を細菌学だけにする', 'B1 B5', [(CAT, 'new("電動機", LaborId, "電動", DiscoveryField.Process, 1880, ByBook: true)', 'new("電動機", LaborId, "電動", DiscoveryField.Process, 1880)')]),
 ('蒸気機関にも印を付ける', 'B1', [(CAT, 'new("蒸気機関", LaborId, "蒸気機関", DiscoveryField.Process, 1780)', 'new("蒸気機関", LaborId, "蒸気機関", DiscoveryField.Process, 1780, ByBook: true)')]),
 ('製法の場合分けを思想の関数へ入れる', 'B1b', [(DIS, 'int row = SpreadRows[slot];', 'if (slot >= SpreadRows.Length) return BookSource(a, slot); int row = SpreadRows[slot];')]),
 ('放つ強さを 0 にする', 'B2 B6', [(DIS, SRC, '0.0;')]),
 ('知らない国も 1 で放つ', 'B2', [(DIS, SRC, '1.0;')]),
 ('自国の種を到達へ書き戻す', 'B2', [(MN, 'prev[i2] = (double[])wr.SpreadReach.Clone();', 'prev[i2] = wr.SpreadReach;')]),
 ('到達を読まない', 'B3 B4', [(DIS, X, X.replace(' + BookReach(reach, row)', ''))]),
 ('接触と到達の大きい方だけを取る', 'B3', [(DIS, X, X.replace('double x = (contact', 'double x = System.Math.Max((contact').replace(': 0) + BookReach(reach, row);', ': 0), BookReach(reach, row));'))]),
 ('全ての行に細菌学の到達を足す', 'B4', [(DIS, X, X.replace('BookReach(reach, row)', '(reach is not null && reach.Length > 5 ? reach[5] : 0)'))]),
 ('到達の並びを発見の表の順に組み直す', 'B5', [(DIS, SLOT, 'Select(r => System.Array.IndexOf(Enumerable.Range(0, Catalog.Discoveries.Length).Where(q => IsSpread(Catalog.Discoveries[q].Field) || Catalog.Discoveries[q].ByBook).ToArray(), r)).ToArray();')]),
 ('売り手の新聞と識字だけを掛ける', 'B6', [(MN, LINK, LINK.replace(' * media[b]', ''))]),
 ('買い手の新聞と識字だけを掛ける', 'B6', [(MN, LINK, LINK.replace(' * media[a]', ''))]),
 ('点の読みから並びの長さの確かめを外す', 'B7', [(DIS, READ, 'reach is not null ? reach[s] : 0.0;')]),
 ('到達を保存で落とす', 'B7', [(W, 'public double[] SpreadReach =', '[System.NonSerialized] public double[] SpreadReach =')]),
 ('計器の列に電動機のマスを書く', 'B8', [(IDN, 'F(Discovery.BookReach(w.SpreadReach, rg))', 'F(Discovery.BookReach(w.SpreadReach, Catalog.DiscoveryRowNamed("電動機")))')]),
 ('広がりの段から買い手の並びの長さの確かめを外す', 'B7', [(MN, 'k < ra.Length && k < rb.Length', 'k < ra.Length')]),
]
sel = [int(x) for x in sys.argv[3].split(',')] if len(sys.argv) > 3 else range(len(MUT))
for i in sel:
    name, want, ed = MUT[i]; keep = {}
    for f, o, n in ed:
        p = f'{T}/{f}'; b = open(p, 'rb').read(); keep.setdefault(p, b); assert b.count(o.encode()) == 1, (i, f, o, b.count(o.encode())); open(p, 'wb').write(b.replace(o.encode(), n.encode()))
    try: r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '--filter', 'FullyQualifiedName~PriceOfBread.Tests.BookReachTests.'], capture_output=True)
    finally:
        for p, b in keep.items(): open(p, 'wb').write(b)
    s = r.stdout.decode('utf-8', 'replace'); red = sorted({m[1] for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.([^\s_]+)', l))})
    tail = [l.strip() for l in s.splitlines() if re.search(r'合計:|Total:|error CS', l)][-1:]; w = set(want.split()); ok = tail and 'error CS' not in tail[0] and (w <= set(red) if w else not red)
    line = f'm{i} {name}\t予定 {want or "無し"}\t赤 {" ".join(red) or "無し"}\t{"予定どおり" if ok else "違う"}\t{tail[0] if tail else "?"}'
    print(line, flush=True); open(OUT, 'a', encoding='utf-8', newline='\n').write(line + '\n')
