# (2323) c363af の突然変異：使い捨ての写し（git archive で出した木）で 1 つずつ字を変え、新しい試験のクラスと InstrumentsArmsTests を回す（走らせる形は c362em/mut_em.py と同じ）
# python -I -X utf8 mut_af.py <使い捨ての写し> <線の木（頭を名乗る用）> <出力> [番号…]
import subprocess, sys, re
T, G, OUT = sys.argv[1:4]; ONLY = sys.argv[4:]; S = T + '/PriceOfBread.SimCore/'
E, IA = 'EconomyStep.cs', 'Instruments/InstrumentsArms.cs'
CL = ('ConsumableFillByNeedTests', 'InstrumentsArmsTests')
CAP = 'if (stock is null || !(wear < 1.0)) return Math.Min(want, got);'
DUR = 'return want * (target > Eps ? PoliticalQuantities.Clamp01(a / target) : 1.0);'
INS = ': System.Math.Min(wantPeace, got);'
PAY = '                    got = militaryDemand[gi] * ration[gi];\n                    double pay = got * clearPrice[gi];\n                    revenue[gi] += pay;\n                    region.StateSpent[(int)TreasuryCat.Army] += pay;\n                }\n                // 消耗品の寄与'
M = [('m0 対照（字を変えない）', '無し', CL, []),
('m1 消耗品を納入そのものへ戻す（着手前の式）', 'G1・G1b・G1c・G4・G5・G7', CL, [(E, CAP, 'if (stock is null || !(wear < 1.0)) return got;')]),
('m2 耐久品の寄与を 0 に', 'G1b・G2', CL, [(E, DUR, 'return 0.0;')]),
('m3 国軍の必要を戦時の量に', 'G1c', CL, [(E, 'double want = region.MilitaryScalePeace * milRates[b] * mul;', 'double want = region.MilitaryScale * milRates[b] * mul;')]),
('m4 切りだけ戦時の量に', 'G1・G5・G7', CL, [(E, CAP, 'if (stock is null || !(wear < 1.0)) return Math.Min(want * Math.Max(1.0, region.MilitaryWarMultLast), got);')]),
('m5 払いも必要までに切る', 'G6', CL, [(E, PAY, PAY.replace('ration[gi];', 'ration[gi]; if (gi == Catalog.AmmunitionId || gi == Catalog.HorseId) got = Math.Min(got, want);', 1))]),
('m6 計器だけ旧の式', 'G7', CL, [(IA, INS, ': got;')]),
('m7 割って掛け直す', 'G3', CL, [(E, CAP, 'if (stock is null || !(wear < 1.0)) return want > 0 ? want * PoliticalQuantities.Clamp01(got / want) : 0.0;')]),
]
def gate(x):
    c, t = x.split('.')[-2:] if x.count('.') else ('', x)
    t = t.split('_')[0]
    return 'G7' if t == 'A4' else t
out = open(OUT, 'w', encoding='utf-8', newline='\n'); det = []
def w(s): out.write(s + '\n'); out.flush(); print(s, flush=True)
w('木 ' + subprocess.run(['git', '-C', G, 'rev-parse', 'HEAD'], capture_output=True).stdout.decode().strip() + '・門の字＝試験の名の頭の字（G7＝InstrumentsArmsTests の A4）'); w('突然変異\t予言の門\t見た門\t判定\t赤の数\t赤の試験\t件数の行')
for n, exp, cl, ed in M:
    if ONLY and n.split()[0] not in ONLY: continue
    keep = {f: open(S + f, 'rb').read() for f, *_ in ed}
    try:
        for f, o, r in ed:
            x = open(S + f, 'rb').read().decode('utf-8'); assert x.count(o) == 1, (n, f, o, x.count(o)); open(S + f, 'wb').write(x.replace(o, r).encode('utf-8'))
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--logger', 'console;verbosity=normal', '--filter', '|'.join('FullyQualifiedName~' + c for c in cl)], capture_output=True)
        L = r.stdout.decode('utf-8', 'replace').splitlines()
        red = [re.sub(r' \[[^\]]*\]$', '', l.strip()[len('失敗 '):]) for l in L if re.match(r'\s+失敗 ', l)]
        names = [re.match(r'(?:PriceOfBread\.Tests\.)?([^(]*)', x)[1] for x in red]; seen = sorted({gate(x) for x in names}); want = set() if exp == '無し' else set(exp.split('・'))
        err = [l for l in L if ' error ' in l][:2]; cnt = ' '.join(l.strip() for l in L if re.search(r'^\s*(テストの合計数|成功|失敗|スキップ)\s*:', l))
        ok = 'ビルドか走りの誤り' if err or not cnt else '対照は緑' if not ed and not red else '★対照が赤' if not ed else '★緑' if not red else '赤・予言どおり' if set(seen) == want else '赤・予言の門は全て赤（ほかも赤）' if want <= set(seen) else '赤・★予言の門の一部が緑 ' + '・'.join(sorted(want - set(seen)))
        w(f'{n}\t{exp}\t{"・".join(seen) or "無し"}\t{ok}\t{len(red)}\t{"｜".join(x.split("PriceOfBread.Tests.")[-1] for x in red) or "無し"}{" 誤り " + err[0] if err else ""}\t{cnt}')
        for i, l in enumerate(L):
            if 'エラー メッセージ' in l: det.append(n.split()[0] + ' ' + ' '.join(x.strip() for x in L[i + 1:i + 5])[:240])
    finally:
        for f, b in keep.items(): open(S + f, 'wb').write(b)
w('\n赤の文'); [w(d) for d in det]
