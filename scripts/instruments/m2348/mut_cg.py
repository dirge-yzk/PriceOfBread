"""(2348) c368cg 突然変異の台本。python -I -X utf8 mut_cg.py <使い捨ての木（この枝の写し）> <出力の表>
1 つずつ入れて OffGoldCreditTests・RefactorBundle1Tests・RetiredNameRosterTests を回し、赤になった試験を事前登録の表の予定と比べ、元へ戻す。"""
import re, subprocess, sys
T, OUT = sys.argv[1:3]
CM, W = 'PriceOfBread.SimCore/CapitalMarket.cs', 'PriceOfBread.SimCore/World.cs'
CR = 'double cr = debtTerm * fxCredit * bondConf;'
MUT = [
 ('m0 壊さない（対照）', '', []),
 ('m1 兌換の項を戻す（何もしない実装）', 'T1 T2 T3 T4', [(CM, CR, 'double cr = debtTerm * (0.5 + (1.0 - 0.5) * w[i].Convertibility) * fxCredit * bondConf;')]),
 ('m2 為替の項を 1 にする', 'T2 T3 T4', [(CM, 'double fxCredit = System.Math.Min(1.0, w[i].ExchangeRate);', 'double fxCredit = 1.0;')]),
 ('m3 掛ける順を替える', 'T3', [(CM, CR, 'double cr = debtTerm * (fxCredit * bondConf);')]),
 ('m4 外資の率から国債の上乗せをもう 1 度引く', 'T5', [(CM, 'double facRate = fac.RatePerYear(credit);', 'double facRate = fac.RatePerYear(credit) - bondSpread;')]),
 ('m7 工場の率の中で国債の利回りを引く（0 の 274 の元の形）', 'T5', [(W, '/ Worth - Wear) : 0.0;', '/ Worth - Hold - Wear) : 0.0;')]),
 ('m5 受け手の入りの為替の換算を外す', 'T4b', [(CM, 'double k = kg / e[i];', 'double k = kg;')]),
 ('m6 消した欄の名を World へ戻す', '名簿', [(W, '    public double CreditDebtTerm {', '    public double CreditGoldTerm { get; internal set; } = 1.0;\n    public double CreditDebtTerm {')]),
]
NAME = {'与信の評価は3項の積と左からの順でビットまで同じ': 'T3', '廃止した名を読む行の数は名簿の許可表のとおり': '名簿'}
F = '|'.join('FullyQualifiedName~' + c for c in ('OffGoldCreditTests', 'RefactorBundle1Tests', 'RetiredNameRosterTests'))
R = ['# (2348) 突然変異の表（木＝この枝の写し・OffGoldCreditTests と RefactorBundle1Tests〔T3〕と RetiredNameRosterTests〔名簿〕）']
for name, want, ed in MUT:
    keep = {}
    for f, o, n in ed:
        p = f'{T}/{f}'; b = open(p, 'rb').read(); keep.setdefault(p, b); assert b.count(o.encode()) == 1, (name, b.count(o.encode())); open(p, 'wb').write(b.replace(o.encode(), n.encode()))
    try: r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--filter', F], capture_output=True)
    finally:
        for p, b in keep.items(): open(p, 'wb').write(b)
    s = r.stdout.decode('utf-8', 'replace'); names = {m.group(1) for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.(\w+)', l))}
    red = sorted({NAME.get(x, x.split('_')[0]) for x in names}); tail = [l.strip() for l in s.splitlines() if '合計:' in l or 'error CS' in l][-1:]
    w = set(want.split()); verdict = '一致' if set(red) == w else '予定は全て赤・ほかにも赤 ' + ' '.join(sorted(set(red) - w)) if w <= set(red) else '予定が緑 ' + ' '.join(sorted(w - set(red)))
    R.append(f'{name}\t予定 {want or "無し"}\t赤 {" ".join(red) or "無し"}\t{verdict}\t{tail[0] if tail else "?"}')
    open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(R) + '\n')
