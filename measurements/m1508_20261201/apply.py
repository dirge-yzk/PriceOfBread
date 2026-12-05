# (1508) c166za：台帳の錨の書き直し（1 本ずつの決め）。propose.py の表と下の手書きの表から、錨の列だけを書き直す。
#   python -X utf8 apply.py <repo> <propose.tsv> <注だけ|引けない> <記録.tsv>
# 決め方：
#   名が今のコードにある錨＝今の file:line:名 へ（Coefficients.cs は部品の定義の行・Runner の Program.cs は道まで書く・注だけの錨は同じファイルの一番近いコードの行）。
#   名がコードに無い錨＝〈—（名 は消した＝(番号) 線・コミット）〉の印へ。式の切れ端は〈—（〈字〉の行は消えた＝…）〉。
#   式が書き換わって機構が残る錨・注が docs/history へ移った錨は、下の手書きの表 OV で今の行へ。
#   .cs でないファイル・SimCore の外の注の錨・日本語の注の字を指す錨（初めから注を指す）は動かさない。
import sys, re, subprocess
repo, prop, which, rec = sys.argv[1:5]
NL = chr(10); TAB = chr(9)
LEDGER = repo + '/docs/機能の台帳.md'
def git(*a):
    return subprocess.run(['git', '-C', repo, '-c', 'core.quotepath=off'] + list(a), capture_output=True).stdout.decode('utf-8', errors='replace')
def label(h):
    s = git('log', '-1', '--format=%h%x09%ad%x09%s', '--date=short', h).strip().split(TAB)
    m = re.match(r'^\((\d+)\)\s*(c\d+[a-z0-9]+)?', s[2])
    if m: return '(' + m.group(1) + ')' + (' ' + m.group(2) if m.group(2) else '') + '・' + s[0]
    return s[1] + '・' + s[0]
def gone(tok, h): return '—（' + tok + ' は消した＝' + label(h) + '）'
def gone_line(tok, h): return '—（〈' + tok + '〉の行は消えた＝' + label(h) + '）'
def gone_in(fn, tok, h): return '—（' + fn + ' の ' + tok + ' の読み手は消した＝' + label(h) + '）'
H = 'docs/history/'
OV = {   # (行, 前の錨) → 後の錨
 ('S16-31', 'Politics.cs:653:c.ModernEliteSubCensusVoice'): 'InterestGroups.cs:72:c.ModernEliteSubCensusVoice',
 ('S16-31', 'Politics.cs:657:double strength = f.Size * f.AvgMilitancy * f.Cohesion * silenced'): 'Politics.cs:622:double strength = heads * f.AvgMilitancy * f.Cohesion * silenced',
 ('S19-31', 'Diplomacy.cs:3162:bool ratifyRefused ='): 'Diplomacy.cs:2748:bool ratifyRefused =',
 ('S19-42', 'Government.cs:555:double net = w.PoliticalLockEnabled'): 'Government.cs:403:double net = w.PoliticalLockEnabled',
 ('S18-18', 'Parliament.cs:13:Bloc'): H + 'Parliament.cs.md:22:Bloc',
 ('S18-13', 'Parliament.cs:128:墓標'): H + 'Parliament.cs.md:193:墓標',
 ('S18-14', 'Parliament.cs:128:墓標'): H + 'Parliament.cs.md:193:墓標',
 ('S18-15', 'Parliament.cs:128:墓標'): H + 'Parliament.cs.md:193:墓標',
 ('S10-H039b', 'CrownParliament.cs:122:RadioFill'): gone_in('CrownParliament.cs', 'RadioFill', '41d0540c4'),
 ('S04-47', 'CrownParliament.cs:122:RadioFill'): gone_in('CrownParliament.cs', 'RadioFill', '41d0540c4'),
 ('S12-H006d', 'Meritocracy.cs:337:return double.PositiveInfinity'): gone_line('return double.PositiveInfinity', '47d6f1ab5'),
 ('S06-14', 'Diplomacy.cs:1257:d.GdpPerMonth'): 'Diplomacy.cs:1270:d.GdpPerMonth',
 ('S13-05', 'SelfPlay.cs:528:ImmigrationRestrictionPrefScale'): 'PolicyPreferences.cs:283:ImmigrationRestrictionPrefScale',
 ('S13-29', 'MultiNationSim.cs:1410:Territory.Holding'): gone_in('MultiNationSim.cs', 'Territory.Holding', 'e042ab55d'),
 ('S03-08', 'EconomyStep.cs:1141:ProfitFactor(s, price, mc, coef)'): 'EconomyStep.cs:2634:ProfitFactor(s, price, mc, coef)',
 ('S03-08', 'EconomyStep.cs:1147:coef.SupplyAdjustSpeed'): 'EconomyStep.cs:2640:coef.SupplyAdjustSpeed',
 ('S03-09', 'EconomyStep.cs:1146:InventoryAdjust(region, s.GoodId, coef)'): 'EconomyStep.cs:2638:InventoryAdjust(region, s.GoodId, coef)',
 ('S03-14', 'EconomyStep.cs:1160:coef.TargetStockFloor'): 'EconomyStep.cs:2647:coef.TargetStockFloor',
 ('S09-05', 'BilateralMarket.cs:812:IsolationExportFactor'): 'BilateralMarket.cs:26:IsolationExportFactor',
 ('S09-17', 'BilateralMarket.cs:813:LeakFraction'): 'BilateralMarket.cs:27:LeakFraction',
 ('S09-28', 'Simulation.cs:2548:TradeAccess'): gone_in('Simulation.cs', 'TradeAccess', '47e2c4fa1'),
 ('S16-15', 'MultiNationSim.cs:1252:反乱国の国債を統一後の国が引き継ぐ'): H + 'MultiNationSim.cs.md:844:反乱国の国債を統一後の国が引き継ぐ',
 ('S29-82', 'Simulation.cs:60:Simulation.Probe と Runner の drift'): H + 'Simulation.cs.md:13:Simulation.Probe と Runner の drift',
 ('S29-83', 'MechanismProbe.cs:19:Eval＝「その機構を試した回数」'): H + 'MechanismProbe.cs.md:23:Eval＝「その機構を試した回数」',
 ('S29-90', 'Coefficients.p10_ai_silver_overrides.cs:371:PopBudgetRelax（POP'): H + 'Coefficients.p10_ai_silver_overrides.cs.md:824:PopBudgetRelax（POP',
 ('S29-94', 'SaveGame.cs:85:再帰深度'): H + 'SaveGame.cs.md:65:再帰深度',
 ('S16-17', 'Simulation.cs:1769:WarArmsDemandPerContact（MilitaryWarMultFromContact は消した＝(1281) c132kx）'): 'Simulation.cs:1747:WarArmsDemandPerContact;—（MilitaryWarMultFromContact は消した＝(1281) c132kx）',
 ('S23-H024', 'Simulation.cs:1769:WarArmsDemandPerContact（MilitaryWarMult・WarMobilizationDepth は (1289) で消した）'): 'Simulation.cs:1747:WarArmsDemandPerContact;—（MilitaryWarMult・WarMobilizationDepth は (1289) で消した）',
 ('S14-H013', 'Coefficients.p02_borrow_polity_epidemic.cs:225:UnemploymentMilitancy'): H + 'Coefficients.p02_borrow_polity_epidemic.cs.md:696:UnemploymentMilitancy',
 ('S14-H016', 'Coefficients.cs:258:FamineAbsoluteMilitancy'): H + 'Coefficients.cs.md:617:FamineAbsoluteMilitancy',
 # 式が書き換わって機構が残る錨
 ('S15-21', 'Politics.cs:289:w.Coercion = w.BaseCoercion'): 'Politics.cs:285:w.Coercion = CoercionNow(w, c)',
 ('S15-03', 'Politics.cs:281:w.DefeatShock *= c.DefeatShockKeepPerQuarter'): 'Politics.cs:281:w.DefeatShock = c.DefeatShockDecayPerQuarter.Remaining(w.DefeatShock)',
 ('S02-H001b', 'Simulation.cs:1436:bool spanStart = _dayInQuarter % hFlow == 0'): 'Simulation.cs:1429:bool spanStart = Calendar.IsSpanStartDay(_dayInQuarter, hFlow)',
 ('S02-H006a', 'MarketFlow.cs:394:double soft = t / System.Math.Pow'): 'MarketFlow.cs:392:private static double SoftT(',
 ('S11-H014b', 'TechEducation.cs:65:w.TechLevel += adoptRate * (catchupTarget - w.TechLevel)'): 'TechEducation.cs:65:w.TechLevel = PoliticalQuantities.Toward(w.TechLevel, catchupTarget, adoptRate)',
 ('S25-42', 'Diplomacy.cs:1285:CountDependents'): 'Diplomacy.cs:1296:DependentCount',
 ('S25-51', 'Diplomacy.cs:1285:CountDependents'): 'Diplomacy.cs:1296:DependentCount',
 ('S24-H057', 'Diplomacy.cs:1285:CountDependents'): 'Diplomacy.cs:1296:DependentCount',
 ('S27-H001', 'Coefficients.p08_audit_soldiers.cs:106:DominanceSpeed'): '—（DominanceSpeed は消した＝(1408)・6484740ab）;Coefficients.p08_audit_soldiers.cs:107:DominanceIntegralSpeed',
 ('S27-H009', 'Coefficients.p08_audit_soldiers.cs:106:DominanceSpeed'): '—（DominanceSpeed は消した＝(1408)・6484740ab）;Coefficients.p08_audit_soldiers.cs:107:DominanceIntegralSpeed',
 ('S27-H012', 'Politics.cs:962:DominanceSpeed'): '—（DominanceSpeed は消した＝(1408)・6484740ab）;Politics.cs:948:RuleRelaxSpeed',
 ('S03-19', 'EconomyStep.cs:2521:coef.GridKeepPerMonth'): 'EconomyStep.cs:2077:coef.GridReplaceRate',
 ('S19-16', 'Government.cs:835:bool ok = net > -MandateMargin(w, a, targetLevel) / costMul'): 'Government.cs:405:bool ok = net > -MandateMargin(w, a, targetLevel)',
 ('S15-35', 'Politics.cs:433:bool ratchet ='): 'Politics.cs:423:IsReactionaryPolity(w.Polity)',
 ('S12-H009', 'EconomyStep.cs:2528:sp.UnemploymentRate = new Share(PoliticalQuantities.Clamp01(coef.ServiceUnemployment * unsold))'): 'EconomyStep.cs:2441:sp.UnemploymentRate = new Share(PoliticalQuantities.Clamp01(unsold))',
 ('S14-H005', 'FactionSnapshot.cs:67:Math.Max(DiscontentOf(w, p, coord, lawGap), p.Militancy)'): 'FactionSnapshot.cs:90:return Math.Max(d, p.Militancy)',
 # 注だけの錨で、名のコードが別のファイルにある物・注が履歴へ移った物
 ('S25-26', 'Coefficients.p04_trade.cs:117:AISubmitMilRatio'): 'Coefficients.p06_rank_discovery.cs:90:AISubmitMilRatio',
 ('S25-73', 'Coefficients.p04_trade.cs:117:AISubmitMilRatio'): 'Coefficients.p06_rank_discovery.cs:90:AISubmitMilRatio',
 ('S24-H003', 'Coefficients.p04_trade.cs:117:AISubmitMilRatio'): 'Coefficients.p06_rank_discovery.cs:90:AISubmitMilRatio',
 ('S13-39', 'MultiNationSim.cs:1409:ImmigrationReceiveCapPerQuarter'): 'Territory.cs:142:ImmigrationReceiveCapPerQuarter',
 ('S13-41', 'Territory.cs:71:EraFactor'): 'Coefficients.p10_ai_silver_overrides.cs:57:EraFactor',
 ('S14-H014', 'Coefficients.p02_borrow_polity_epidemic.cs:18:InequalityMilitancy'): H + 'Coefficients.p02_borrow_polity_epidemic.cs.md:131:InequalityMilitancy',
}
def ascii_only(s): return all(ord(ch) < 128 for ch in s)
plan = []   # (行, 前, 後, 決め方)
used = set()
for l in open(prop, 'rb').read().decode('utf-8').split(NL):
    c = l.split(TAB)
    if len(c) < 7 or c[2] != which: continue
    rid, a, cls, kind, n, cand, info = c[:7]
    m = re.match(r'^([^:]+):(\d+):(.+)$', a)
    fn, ln, tok = m.group(1), int(m.group(2)), m.group(3)
    k = (rid, a)
    if k in OV:
        used.add(k); plan.append((rid, a, OV[k], '消した印と今の行（名が変わった）' if OV[k].startswith('—') and ';' in OV[k] else '消した印（手書き）' if OV[k].startswith('—') else ('履歴の行へ' if OV[k].startswith(H) else '今の行へ（手書き）'))); continue
    if cls == '注だけ':
        simcore = bool(git('ls-files', 'PriceOfBread.SimCore/' + fn.split('/')[-1]).strip()) and '/' not in fn
        if not simcore or not ascii_only(tok): plan.append((rid, a, a, '動かさない（初めから注を指す錨か SimCore の外）')); continue
    if kind == '有':
        first = cand.split(' ')[0]
        if fn == 'Program.cs': plan.append((rid, a, 'PriceOfBread.Runner/' + first + ':' + tok, '今の行へ（Runner の道つき）'))
        elif fn == 'Coefficients.cs' and first.startswith('Coefficients.p'): plan.append((rid, a, first + ':' + tok, '今の行へ（部品の定義）'))
        elif cls == '注だけ' and first.split(':')[0] == fn: plan.append((rid, a, first + ':' + tok, '今の行へ（同じファイルの一番近いコードの行）'))
        else: raise SystemExit('決めが無い: ' + rid + ' ' + a)
    elif kind == '消':
        h = info.split(' ')[0]
        ident = re.match(r'^[A-Za-z_][A-Za-z0-9_.]*$', tok) is not None
        plan.append((rid, a, gone(tok, h) if ident else gone_line(tok, h), '消した印'))
    else: raise SystemExit('決めが無い（注の字）: ' + rid + ' ' + a)
text = open(LEDGER, 'rb').read().decode('utf-8'); L = text.split(NL)
idx = {}
for i, l in enumerate(L):
    m = re.match(r'^\| (S\d\d-[^ ]+) \|', l)
    if m: idx.setdefault(m.group(1), []).append(i)
done = 0; other = 0
for rid, a, na, how in plan:
    if na == a: continue
    assert '|' not in na, na
    hit = 0
    for i in idx[rid]:
        cells = L[i].split('|')
        parts = [x.strip() for x in cells[5].split(';')]
        if a not in parts: continue
        before = cells[:5] + cells[6:]
        parts = [na if x == a else x for x in parts]
        seen = []; [seen.append(x) for x in parts if x and x not in seen]   # 同じ錨が 2 本になったら 1 本に
        cells[5] = ' ' + ';'.join(seen) + ' '
        if before != cells[:5] + cells[6:]: other += 1
        L[i] = '|'.join(cells); hit += 1
    if not hit: raise SystemExit('台帳に錨が無い: ' + rid + ' ' + a)
    done += 1
open(LEDGER, 'wb').write(NL.join(L).encode('utf-8'))
with open(rec, 'wb') as fh:
    fh.write(('行\t前\t後\t決め方' + NL).encode('utf-8'))
    for r in plan: fh.write((TAB.join(r) + NL).encode('utf-8'))
import collections
print(which, '決めた錨', len(plan), '書き直した錨', done, '錨の列の外が変わった行', other)
print(dict(collections.Counter(r[3] for r in plan)))
