"""(1489) c162tr 突然変異の台本（使い捨ての木で回す・事前登録 measurements/m1489_20261201_prereg_tr.txt [3]）。
  python -I -X utf8 mut.py <使い捨ての木> <artifacts の道> <出力の txt>
1 本ずつ：字を置き換える → 絞った試験を回す → 失敗の数と失敗した試験の名を書く → git checkout で戻す。最初に置き換えなしの対照（緑）を回す。
"""
import subprocess, sys, re, os

tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
INS = 'PriceOfBread.SimCore/Instruments/InstrumentsTransport.cs'
TR = 'PriceOfBread.SimCore/Transport.cs'
NEW = 'FullyQualifiedName~線路の門の写しは世界の和も未発見なら閉じ'
OLD = 'FullyQualifiedName~RailByRegionTests|FullyQualifiedName~FuelOperatingCostTests'
MUTS = [
    ('対照（置き換えなし）', None, None, None, NEW + '|' + OLD, 0),
    ('μ1 trnation_s の写しを "1" に固定', INS, '(Transport.RailBuyGate(w) ? "1" : "0") + "\\t" + F(RailGoodProducedAcc(w))', '"1" + "\\t" + F(RailGoodProducedAcc(w))', NEW, 1),
    ('μ2 RailMonth の門を true に固定', INS, 'bool gate = Transport.RailBuyGate(w);   // (1477) 門の bool だけはエンジンの関数を読む', 'bool gate = true;', NEW, 1),
    ('μ2b TrRailRows の門を true に固定', INS, 'bool gate = Transport.RailBuyGate(w);   // (1477)\n', 'bool gate = true;\n', NEW, 1),
    ('μ3 畳みの rail と船を入れ替える', TR, 'if (rail) w.RailCapacity += add; else w.ShipCapacity += add;', 'if (rail) w.ShipCapacity += add; else w.RailCapacity += add;', OLD, 1),
]
lines = ['# (1489) c162tr 突然変異 木 HEAD=' + subprocess.run(['git', '-C', tree, 'rev-parse', '--short', 'HEAD'], capture_output=True, text=True).stdout.strip()]
ok = True
for name, f, a, b, flt, want_red in MUTS:
    if f:
        p = os.path.join(tree, f)
        s = open(p, 'rb').read()
        n = s.count(a.encode('utf8'))
        if n != 1:
            lines.append(f'{name}\t置き換えの当たり {n}（1 でない）＝回さない'); ok = False; continue
        open(p, 'wb').write(s.replace(a.encode('utf8'), b.encode('utf8')))
    r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '--filter', flt, '-nologo', '-v', 'q'],
                       cwd=tree, capture_output=True, text=True, encoding='utf8', errors='replace')
    txt = r.stdout + r.stderr
    m = re.search(r'失敗:\s*(\d+)、合格:\s*(\d+)', txt)
    failed = sorted(set(re.findall(r'\]\s+(\S+) \[FAIL\]', txt)))
    msgs = [x.strip()[:160] for x in re.findall(r'エラー メッセージ:\s*[\r\n]+\s*(.+)', txt)]
    failed = failed + ['｜'] + msgs if msgs else failed
    built = ' error CS' not in txt
    if f:
        subprocess.run(['git', '-C', tree, 'checkout', '--', f], check=True)
    if not built or not m:
        lines.append(f'{name}\tビルドか試験の出力が読めない rc={r.returncode}'); ok = False; continue
    red = int(m.group(1)) > 0
    lines.append(f'{name}\t失敗 {m.group(1)}・合格 {m.group(2)}\t{"赤" if red else "緑"}（予言 {"赤" if want_red else "緑"}）\t{" ".join(failed)}')
    if red != bool(want_red):
        ok = False
lines.append('結果: ' + ('予言のとおり' if ok else '予言と違う'))
open(out, 'wb').write(('\n'.join(lines) + '\n').encode('utf8'))
print(lines[-1])
