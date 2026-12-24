"""(2254) c349pi 突然変異の台本（事前登録 [3]）。
使い方：python -I -X utf8 mut_pi.py <木（この枝の worktree）> <出力の表> [M1,M2…]
木の SimCore を 1 か所ずつ壊してビルドし、試験 InstrumentsPriceelasTests を回して、赤になった盤を表へ書く。緑のままの変異は〈★外れ〉。壊した後は必ず元へ戻す。"""
import os, subprocess, sys
TREE, OUT = sys.argv[1], sys.argv[2]
ONLY = sys.argv[3].split(',') if len(sys.argv) > 3 else None
S = 'PriceOfBread.SimCore/'
PE, BM = S + 'Instruments/InstrumentsPriceelas.cs', S + 'BilateralMarket.cs'
MU = [
 ('M0 対照（字を変えない）', None, []),
 ('M1 予算に縛られた印を逆にする', '盤1', [(PE, 'bool bound = demand < desired - 1e-12;', 'bool bound = !(demand < desired - 1e-12);')]),
 ('M2 2 回目の注文を数える（p2 の戻りを外す）', '盤5', [(PE, 'if (!Tg.Pe || p2) return;', 'if (!Tg.Pe) return;')]),
 ('M3 往復の向きの替わりを 1 回で数える', '盤4', [(PE, 'width > 1.0 && changes >= 2', 'width > 1.0 && changes >= 1')]),
 ('M4 清算の後の品不足を 0 にする（清算の前に読むのと同じ）', '盤7', [(BM, 'Instruments.PeRowExit(nations[ni].World, g, tsWhy, dealtRow, m.LastShortage,', 'Instruments.PeRowExit(nations[ni].World, g, tsWhy, dealtRow, 0.0,')]),
 ('M5 持ち寄りの和を層でなく先頭の層へ足す', '盤2', [(PE, 'a.Bring[pIdx] += val;', 'a.Bring[0] += val;')]),
]
def rd(f): return open(os.path.join(TREE, f), 'rb').read().decode('utf-8')
def wr(f, s): open(os.path.join(TREE, f), 'wb').write(s.encode('utf-8'))
rows = []
for name, want, edits in MU:
    if ONLY and not any(name.startswith(o + ' ') for o in ONLY): continue
    saved = {}
    try:
        for f, a, b in edits:
            s = rd(f); saved.setdefault(f, s)
            assert s.count(a) == 1, (name, a); wr(f, s.replace(a, b))
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--nologo', '--filter', 'FullyQualifiedName~InstrumentsPriceelasTests'], cwd=TREE, capture_output=True, text=True, encoding='utf-8', errors='replace')
        txt = r.stdout + r.stderr
        red = sorted({l.split('InstrumentsPriceelasTests.')[1].split(' [')[0][:40] for l in txt.splitlines() if l.strip().startswith('失敗 PriceOfBread') and 'InstrumentsPriceelasTests.' in l})
        err = 'ビルド失敗' if ' error ' in txt and not red else ''
        ok = (want is None and not red) or (want is not None and any(x.startswith(want) for x in red))
        rows.append(f'{name}\t{want}\t{"はい" if ok else "★外れ"}\t{len(red)}\t{",".join(red)}{err}')
    finally:
        for f, s in saved.items(): wr(f, s)
    print(rows[-1], flush=True)
open(OUT, 'w', encoding='utf-8', newline='\n').write('突然変異\t予言の赤\t予言どおりか\t赤の件数\t赤の盤\n' + '\n'.join(rows) + '\n')
