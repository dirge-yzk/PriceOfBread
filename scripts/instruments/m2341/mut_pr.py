"""(2341) c367pr 突然変異の台本。python -I -X utf8 mut_pr.py <使い捨ての木（この枝の写し）> <出力の表>
1 つずつ入れて PressReachTests と AdminServesRuleTests（G4）を回し、赤になった試験の名を事前登録の表の予定と比べ、元へ戻す。"""
import re, subprocess, sys
T, OUT = sys.argv[1:3]
PO, CO = 'PriceOfBread.SimCore/Politics.cs', 'PriceOfBread.SimCore/Coefficients.cs'
REACH = 'RegionStateReach(Region r) => RuleReach(r) * PoliticalQuantities.Clamp01(r.AdminFill);'
READ = 'double readable = p.NewsFill * (1.0 - reach * PressBannedShare(w.Censorship, p.IdeologyShares, w.GoverningParty));'
OLD = 'double newsReach = 0.3 + (1.0 - 0.3) * p.NewsFill; double readable = PressFreedom(w.Censorship) * newsReach;'
MUT = [
 ('m0 壊さない（対照）', '', []),
 ('m1 充足を掛けない', 'T1 T5 T7 G4', [(PO, REACH, 'RegionStateReach(Region r) => RuleReach(r);')]),
 ('m2 中央の支配を掛けない', 'T1 T7 G4', [(PO, REACH, 'RegionStateReach(Region r) => PoliticalQuantities.Clamp01(r.AdminFill);')]),
 ('m3 検閲の 1− を外す', 'T2 T3', [(PO, '1.0 - own / sum;', 'own / sum;')]),
 ('m4 与党でなく保守の族を読む', 'T2 T3', [(PO, 'PoliticalQuantities.FamilyOf(k) == governingFamily)', 'PoliticalQuantities.FamilyOf(k) == 0)')]),
 ('m5 床 0.3 を戻す', 'T1 T4', [(PO, READ, READ.replace('p.NewsFill *', '(0.3 + 0.7 * p.NewsFill) *'))]),
 ('m6 国の平均の届きを全ての州に使う', 'T5', [(PO, 'reach = RegionStateReach(milReg);', 'reach = StateReach(w, c);')]),
 ('m7 四半期の歩で意識へ目標を直に入れる', 'T6', [(PO, 'StepConsciousness(w, c, p, reach, momentum, c.ConsciousnessSpeed);', 'StepConsciousness(w, c, p, reach, momentum, 1.0);')]),
 ('m8 開幕の置きだけ州の届きを 0 にする', 'T8', [(PO, '{ double reach = RegionStateReach(r); foreach', '{ double reach = 0; foreach')]),
 ('m9 検閲を思想の和で割らない', 'T2', [(PO, '1.0 - own / sum;', '1.0 - own;')]),
 ('m10 着手前の式へ丸ごと戻す（何もしない実装）', 'T1 T2 T4 T5 T6 T8', [(PO, READ, OLD)]),
]
R = ['# (2341) 突然変異の表（木＝この枝の写し・PressReachTests と AdminServesRuleTests）']
for name, want, ed in MUT:
    keep = {}
    for f, o, n in ed:
        p = f'{T}/{f}'; b = open(p, 'rb').read(); keep.setdefault(p, b); assert b.count(o.encode()) == 1, (name, b.count(o.encode())); open(p, 'wb').write(b.replace(o.encode(), n.encode()))
    try: r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--filter', 'FullyQualifiedName~PressReachTests|FullyQualifiedName~AdminServesRuleTests'], capture_output=True)
    finally:
        for p, b in keep.items(): open(p, 'wb').write(b)
    s = r.stdout.decode('utf-8', 'replace'); names = [m.group(1) for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.(\w+)', l))]
    red = sorted({x.split('_')[0] for x in names}); tail = [l.strip() for l in s.splitlines() if '合計:' in l or 'error CS' in l][-1:]
    w = set(want.split()); verdict = '一致' if set(red) == w else '予定は全て赤・ほかにも赤 ' + ' '.join(sorted(set(red) - w)) if w and w <= set(red) else '予定が緑 ' + ' '.join(sorted(w - set(red)))
    R.append(f'{name}\t予定 {want or "無し"}\t赤 {" ".join(red) or "無し"}\t{verdict}\t{tail[0] if tail else "?"}')
    open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(R) + '\n')
