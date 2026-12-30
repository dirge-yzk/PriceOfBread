"""fx/taxrep 突然変異の台本。python -I -X utf8 mut_taxrep.py <使い捨ての木（この枝の写し）> <出力の表> [番号の並び 例 0,1,2]
1 つずつ入れて TaxBeforeShortfallTests・ReparationCashTests・FiscalTests〈貢納と賠償〉・ReportUnitsTests〈勝利の文〉・ExportSubsidyClaimTests を回し、予定（事前登録 measurements/taxrep_20261230_prereg.txt [3] と [9]・m2413_20261230_prereg_rep.txt [4]）の試験が赤になるかを見て、元へ戻す。"""
import re, subprocess, sys
T, OUT = sys.argv[1:3]; S = 'PriceOfBread.SimCore/'; F = S + 'Fiscal.cs'; AI = S + 'SelfPlay.cs'; D = S + 'Diplomacy.cs'
RAISE = 'if (fiscalStress > 0 || shortSoon) stateMonopTier = Math.Max(stateMonopTier, curTier + 1);'
WAR = 'if (w.AtWarNow && BorrowGateOpen(w, w.Coef)) return false;'
SUM = '(Calendar.MonthsPerQuarter - 1) * MonthClaims(w, 1, false, 0) + MonthClaims(w, 1, true, w.PortThroughputTotal());'
BORN = 'if (!(w.LastRevenuePerMonth > default(MoneyPerMonth))) return false;'
LAST = 'return (w.Treasury + Calendar.MonthsPerQuarter * Calendar.OneMonthOf(w.LastRevenuePerMonth)).Value < claims;'
PAID = 'double paid = sum > cash ? Math.Min(cash * (claim / sum), left) : claim;'
BOND = 'Fiscal.BookForeignDebt(null, new MoneyStock(claim - paid), lw, ww);'
CASH = 'double cash = lw.Treasury.Value > 0 ? lw.Treasury.Value : 0, left = cash;'
MUT = [
 ('壊さない（対照）', '', []),
 ('甲 判定を消す', '次の決めまでに足りなくなる国だけが1段上げる 借りて払えている間も上がる', [(AI, RAISE, RAISE.replace(' || shortSoon', ''))]),
 ('甲 3 か月を 12 か月にする', '次の決めまでに足りなくなる国だけが1段上げる', [(F, SUM, '4 * (' + SUM[:-1] + ');'), (F, LAST, LAST.replace('Calendar.MonthsPerQuarter *', '12 *'))]),
 ('甲 2 度足す', '払えなくなった後と重なっても上がるのは1段だけ', [(AI, RAISE, 'if (fiscalStress > 0) curTier++; ' + RAISE)]),
 ('甲 借りた後の額で見る', '借りて払えている間も上がる', [(F, LAST, LAST.replace('w.Treasury +', 'w.Treasury + new MoneyStock(Calendar.MonthsPerQuarter * BorrowTicket(w.NominalGdpPerMonth.Value, w.Coef)) +'))]),
 ('甲 歳入がまだ無い国の 1 行を消す', '生まれたばかりの国は最初の決めで専売を上げない 歳入がまだ無い国は足りないと読まない', [(F, BORN, '')]),
 ('甲 四半期の請求を 3 回数える', '四半期の請求は1回だけ数える', [(F, SUM, 'Calendar.MonthsPerQuarter * MonthClaims(w, 1, true, w.PortThroughputTotal());')]),
 ('甲 四半期の請求を数えない', '四半期の請求は1回だけ数える', [(F, SUM, 'Calendar.MonthsPerQuarter * MonthClaims(w, 1, false, 0);')]),
 ('甲 戦争の但し書きを消す', '戦争中は借りの門が開いている間だけ待つ', [(F, WAR, '')]),
 ('甲 戦争中は門を見ずに待つ', '戦争中は借りの門が開いている間だけ待つ', [(F, WAR, 'if (w.AtWarNow) return false;')]),
 ('甲 門が開いていれば平時も待つ', '次の決めまでに足りなくなる国だけが1段上げる 戦争中は借りの門が開いている間だけ待つ', [(F, WAR, 'if (BorrowGateOpen(w, w.Coef)) return false;')]),
 ('甲 数でない値で上げる', '数でない値では上げない', [(F, LAST, 'return !((w.Treasury + Calendar.MonthsPerQuarter * Calendar.OneMonthOf(w.LastRevenuePerMonth)).Value >= claims);')]),
 ('甲 請求から水の予算を落とす', '月の請求の和は全ての項を1回ずつ数える', [(F, 'r.AdminBudget + r.InfraBudget + r.SoldierPayBudget', 'r.AdminBudget + r.SoldierPayBudget')]),
 ('甲 州の行政の予算を保存に載せない', '決めの直前の保存と読み戻しで同じ請求と同じ段', [(S + 'Model.cs', '    public double AdminBudget;', '    [System.NonSerialized] public double AdminBudget;')]),
 ('乙 現金の切りを消す', '国庫に在る分だけ現金で残りは国債', [(D, PAID, 'double paid = claim;')]),
 ('乙 国債を書かない', '国庫に在る分だけ現金で残りは国債 貢納と賠償の払えない分は払い手の対外債と受け手の国の債権になる', [(D, BOND, '')]),
 ('乙 先月の支払い率を残す', '国庫に在る分だけ現金で残りは国債 同じ束の勝者には同じ率で現金を払う', [(D, PAID, PAID[:-1] + '; paid *= lw.FiscalFundingRatio.Value;')]),
 ('乙 負の国庫の 0 の切りを消す', '国庫に在る分だけ現金で残りは国債', [(D, CASH, 'double cash = lw.Treasury.Value, left = cash;')]),
 ('乙 1 国ずつ順に国庫から払う', '同じ束の勝者には同じ率で現金を払う 崩壊の束の講和は全員に同じ率で払いプレイヤーでも同じ', [(D, PAID, 'double paid = Math.Min(claim, left);')]),
 ('乙 束を 1 件ずつ払う', '崩壊の束の講和は全員に同じ率で払いプレイヤーでも同じ', [(D, 'if (cg is null) PayReparations(loser, [(winner, repBase)]);', 'if (cg is null || true) PayReparations(loser, [(winner, repBase)]);')]),
 ('乙 束の末尾の払いを消す', '崩壊の束の講和は全員に同じ率で払いプレイヤーでも同じ', [(D, '        PayReparations(loser, cg.Due);', '')]),
 ('乙 丸めの守りを消す', '割り算の丸めで国庫が0を割らない', [(D, PAID, PAID.replace('Math.Min(cash * (claim / sum), left)', 'cash * (claim / sum)'))]),
 ('乙 受け取りを賠償の額にする', '崩壊の束の講和は全員に同じ率で払いプレイヤーでも同じ 勝者の1国が敗者を併合してもお金の和は変わらない', [(D, 'World.Transfer((lw, null), (ww, null, null), paid, TreasuryCat.WarCost);', 'World.Transfer((lw, null), (ww, null, null), paid, TreasuryCat.WarCost); ww.SetTreasuryRaw(ww.Treasury.Value + claim - paid);')]),
 ('甲 移った州の前の国の予算を残す（艦だけ 0 にする）', '移った州の前の国の予算は請求に入らない', [(S + 'Territory.cs', 'r.MilitaryBudget = r.NavalBudget = r.AdminBudget = r.InfraBudget = r.SoldierPayBudget = 0;', 'r.NavalBudget = 0;')]),
 ('甲 計器の当たりを逼迫の決めでも数える', '計器の当たりは先の読みが決めを変えた時だけ', [(AI, 'bool shortSoon = !(fiscalStress > 0) && ', 'bool shortSoon = ')]),
 ('乙 文の額を現金だけにする', '勝利の文の賠償は現金と国債の和で勝者の通貨の額', [(D, 'repSaid = World.CrossFx(lw, ww, repBase, book: false);', 'repSaid = World.CrossFx(lw, ww, Math.Min(repBase, Math.Max(0, lw.Treasury.Value)), book: false);')]),
 ('請求の和から負の関税の輸出補助を落とす', '月初の請求はこの1本を呼び生の関税から組まない', [(F, 'claims += InternationalMarket.ExportSubsidyClaim(w);', '')]),
 # (2413) で足した 5 本＝請求の項を 1 つずつ落とす
 ('請求の和から港の請求を落とす', '港の請求と国営の持分の赤字も1回ずつ数える', [(F, 'if (payQuarter) claims += w.PortStateRequest(r, portThr);', '')]),
 ('請求の和から国営の持分の赤字を落とす', '港の請求と国営の持分の赤字も1回ずつ数える', [(S + 'Simulation.cs', '        claims += StateLossClaim(pr);', '')]),
 ('請求の和から工事の工賃を落とす', '月の請求の和は全ての項を1回ずつ数える', [(S + 'Simulation.cs', '        claims += StateWageClaim(pr, r, w);', '')]),
 ('請求の和から年金を落とす', '月の請求の和は全ての項を1回ずつ数える', [(F, '(w.LastInterestPerMonth + w.LastWelfareCostPerMonth + w.LastPensionCostPerMonth).Value', '(w.LastInterestPerMonth + w.LastWelfareCostPerMonth).Value')]),
 ('請求の和から先月の民営の補助を落とす', '月の請求の和は全ての項を1回ずつ数える', [(F, ' + Math.Max(0, r.StateSpent[(int)TreasuryCat.Subsidy])', '')]),
]
FILTER = '|'.join('FullyQualifiedName~' + x for x in ('PriceOfBread.Tests.TaxBeforeShortfallTests', 'PriceOfBread.Tests.ReparationCashTests', 'PriceOfBread.Tests.ExportSubsidyClaimTests', '貢納と賠償の払えない分', '勝利の文の賠償'))
sel = [int(x) for x in sys.argv[3].split(',')] if len(sys.argv) > 3 else range(len(MUT))
for i in sel:
    name, want, ed = MUT[i]; keep = {}
    try:
        for f, o, n in ed:
            p = f'{T}/{f}'; b = open(p, 'rb').read(); keep.setdefault(p, b); assert b.count(o.encode()) == 1, (f, o, b.count(o.encode())); open(p, 'wb').write(b.replace(o.encode(), n.encode()))
        r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '--filter', FILTER], capture_output=True)
    finally:
        for p, b in keep.items(): open(p, 'wb').write(b)
    s = r.stdout.decode('utf-8', 'replace'); hits = [m.group(1) for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.([^\s(]+)', l))]; red = sorted(set(hits))
    tail = [l.strip() for l in s.splitlines() if '合計:' in l or 'Total:' in l or 'error CS' in l][-1:]; w = set(want.split()); ok = tail and 'error' not in tail[0] and (w <= set(red) if w else not red)
    line = f'm{i} {name}\t予定 {want or "無し"}\t赤 {" ".join(f"{g}×{hits.count(g)}" for g in red) or "無し"}\t{"予定どおり" if ok else "違う"}\t{tail[0] if tail else "?"}'
    print(line, flush=True); open(OUT, 'a', encoding='utf-8', newline='\n').write(line + '\n')
