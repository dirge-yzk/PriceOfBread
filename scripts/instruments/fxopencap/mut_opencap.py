"""fx/opencap 突然変異の台本。python -I -X utf8 mut_opencap.py <使い捨ての木（この枝の写し）> <出力の表> [番号の並び 例 0,1,2]
1 つずつ入れて OpeningCapacityTests を回し、赤になった試験が予定（事前登録 measurements/opencap_20261229_prereg.txt [3]）を含むかを見て、元へ戻す。"""
import re, subprocess, sys
T, OUT = sys.argv[1:3]; S = 'PriceOfBread.SimCore/'; SIM = S + 'Simulation.cs'; MN = S + 'MultiNationSim.cs'
LIVING = 'double living = CapacityOf(1.0, World, SanitationMean(World), 1.0, CareTerm(World, out _));'
WRITE = 'if (r.AnchorPopulation > 0) r.AnchorPopulation = r.SumPopulation() / living;'; CALL = '   foreach (var n in Nations) n.PlaceOpeningAnchor();'
MUT = [
 ('壊さない（対照）', '', []),
 ('書き込みを消す', 'T1 T2 T3 T4 T6 T8b T8c T9', [(SIM, 'foreach (var r in World.Regions) ' + WRITE, '')]),
 ('割る数から労働時間を抜く', 'T1 T2 T8b', [(SIM, LIVING, LIVING.replace('CapacityOf(', '1.0 / WorkHoursCapacity(World.WorkHoursValue, World.Coef) * CapacityOf('))]),
 ('衛生の中立を〈水道なし〉へ替える', 'T1 T3', [(SIM, 'w.UrbanShare * (sanitation - 1.0)', 'w.UrbanShare * sanitation')]),
 ('割る数に食の充足を入れる', 'T4', [(SIM, LIVING, LIVING.replace('SanitationMean(World), 1.0,', 'SanitationMean(World), World.FoodFill,'))]),
 ('耕地も割る', 'T5', [(SIM, WRITE, '{ ' + WRITE + ' r.ArableLand /= living; }')]),
 ('全ての州に書く', 'T6 T8b', [(SIM, WRITE, WRITE.replace('if (r.AnchorPopulation > 0) ', ''))]),
 ('構築の側で書く', 'T7', [(SIM, 'if (scenario.PrebuiltRegions is null) foreach (var (_, p) in World.AllPopsWithRegion()) p.SchoolingConvStock', 'PlaceOpeningAnchor(); if (scenario.PrebuiltRegions is null) foreach (var (_, p) in World.AllPopsWithRegion()) p.SchoolingConvStock')]),
 ('前の元の人口を割り続ける', 'T8', [(SIM, WRITE, WRITE.replace('r.SumPopulation() / living', 'r.AnchorPopulation / living'))]),
 ('助走の終わりの呼び出しを消す', 'T8b', [(MN, CALL, '')]),
 ('助走の始めに呼ぶ', 'T8b', [(MN, CALL, ''), (MN, '        DiplomacyFrozen = true;\n        _calendarFrozen = true;', '        DiplomacyFrozen = true; foreach (var n in Nations) n.PlaceOpeningAnchor();\n        _calendarFrozen = true;')]),
 ('医者の効きを計器の欄から読む', 'T8c', [(SIM, LIVING, LIVING.replace('CareTerm(World, out _)', 'World.DiagHealthcare'))]),
 ('州が移る時に元の人口を書き直す', 'T9', [(S + 'Territory.cs', None, None)]),
 ('守りの行を消す', 'T10', [(SIM, 'if (!(living > 1e-9)) return;', '')]),
]
def edit(b, f, o, n):
    if o is not None: assert b.count(o.encode()) == 1, (f, o, b.count(o.encode())); return b.replace(o.encode(), n.encode())
    s = b.decode('utf-8'); m = re.search(r'^( *)to\w*\.Regions\.Add\(\w+\);', s, re.M); assert m, '州を受け手へ足す行が無い'
    v = re.search(r'Regions\.Add\((\w+)\)', m[0])[1]; return (s[:m.end()] + f' {v}.AnchorPopulation = {v}.SumPopulation();' + s[m.end():]).encode('utf-8')
sel = [int(x) for x in sys.argv[3].split(',')] if len(sys.argv) > 3 else range(len(MUT))
for i in sel:
    name, want, ed = MUT[i]; keep = {}
    try:
        for f, o, n in ed:
            p = f'{T}/{f}'; b = open(p, 'rb').read(); keep.setdefault(p, b); open(p, 'wb').write(edit(b, f, o, n))
        r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '--filter', 'FullyQualifiedName~PriceOfBread.Tests.OpeningCapacityTests'], capture_output=True)
    finally:
        for p, b in keep.items(): open(p, 'wb').write(b)
    s = r.stdout.decode('utf-8', 'replace'); hits = [m.group(1) for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.([^\s_]+)', l))]; red = sorted(set(hits))
    tail = [l.strip() for l in s.splitlines() if '合計:' in l or 'Total:' in l or 'error CS' in l][-1:]; w = set(want.split()); ok = tail and 'error' not in tail[0] and (w <= set(red) if w else not red)
    line = f'm{i} {name}\t予定 {want or "無し"}\t赤 {" ".join(f"{g}×{hits.count(g)}" for g in red) or "無し"}\t{"予定どおり" if ok else "違う"}\t{tail[0] if tail else "?"}'
    print(line, flush=True); open(OUT, 'a', encoding='utf-8', newline='\n').write(line + '\n')
