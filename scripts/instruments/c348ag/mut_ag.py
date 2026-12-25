"""(2250) c348ag 突然変異の台本（事前登録 [3]）。
使い方：python -I -X utf8 mut_ag.py <使い捨ての木（この枝の写し）> <出力の表>
使い捨ての木の SimCore を 1 か所ずつ壊してビルドし、試験 ArtisanFamineInstrumentTests を回して、赤になった盤と文を表へ書く。緑のままの変異は〈★緑〉。
壊した後は必ず元へ戻す（木は使い捨て＝本線の木ではない）。"""
import os, subprocess, sys
TREE, OUT = sys.argv[1], sys.argv[2]
ONLY = sys.argv[3].split(',') if len(sys.argv) > 3 else None   # 名の頭（M4 など）だけ回す
S = 'PriceOfBread.SimCore/'
ART, ECO, POP = S + 'Instruments/InstrumentsArtfam.cs', S + 'EconomyStep.cs', S + 'Instruments/InstrumentsPop.cs'
MU = [
 ('M0 対照（字を変えない）', None, []),
 ('M1 稼ぎを 0 で切る', '盤2', [(ART, 'a.Cur.Earned = p.EarnedPerMonth.Value;', 'a.Cur.Earned = System.Math.Max(0, p.EarnedPerMonth.Value);')]),
 ('M2 月初の手持ちの替わりに月末の貯金を書く', '盤1', [(ART, 'a.Cur.SavingsEnd = p.Savings.Value;', 'a.Cur.SavingsEnd = p.Savings.Value; a.Cur.B = p.Savings.Value;')]),
 ('M3 cMin を必要の全量の費用（高い方の買い値）にする', '盤1', [(ECO, 'Instruments.ArtfamHead(region, p, mNeed, b, cMin, cUnit);', 'Instruments.ArtfamHead(region, p, mNeed, b, nNeed * sc.F2HoldBp, cUnit);')]),
 ('M4 植民地格の州を飛ばす', '盤5', [(ART, '        var p = r.Pops[k];\n        if (!(p.Size > 0))', '        if (r.Tier == RegionTier.Colonial) return;\n        var p = r.Pops[k];\n        if (!(p.Size > 0))')]),
 ('M5 飢えの死を平常の死と足す', '盤3', [(POP, 'internal static void DemoPop(', 'internal static void DemoPop(')]),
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
            if name.startswith('M5'):   # DemoPop の本体の頭に 1 行（引数の名は本体から読む）
                i = s.index('internal static void DemoPop('); j = s.index('{', i) + 1
                s = s[:j] + '\n        ArtfamFamine(w, p, deaths);' + s[j:]
            else:
                assert s.count(a) == 1, (name, a); s = s.replace(a, b)
            wr(f, s)
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--nologo', '--filter', 'FullyQualifiedName~ArtisanFamineInstrumentTests'], cwd=TREE, capture_output=True, text=True, encoding='utf-8', errors='replace')
        txt = r.stdout + r.stderr
        red = sorted({l.split('ArtisanFamineInstrumentTests.')[1].split(' [')[0][:40] for l in txt.splitlines() if l.strip().startswith('失敗 PriceOfBread') and 'ArtisanFamineInstrumentTests.' in l})
        err = 'ビルド失敗' if ' error ' in txt and not red else ''
        ok = (want is None and not red) or (want is not None and any(x.startswith(want) for x in red))
        rows.append(f'{name}\t{want}\t{"はい" if ok else "★外れ"}\t{len(red)}\t{",".join(red)}{err}')
    finally:
        for f, s in saved.items(): wr(f, s)
    print(rows[-1], flush=True)
open(OUT, 'w', encoding='utf-8', newline='\n').write('突然変異\t予言の赤\t予言どおりか\t赤の件数\t赤の盤\n' + '\n'.join(rows) + '\n')
