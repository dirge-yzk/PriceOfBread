# (2389) c378wb の突然変異：使い捨ての木で 1 件ずつ当てて、赤のはずのクラスだけを回し、戻す（事前登録 measurements/m2389_20261229_prereg_wb.txt の [A5]）
#   python -I -X utf8 mut_wb.py <使い捨ての木> <出力の置き場> <番か all>
# a〜o と p〜w は元の枝の台本（E:/PoB_work/waterbudget67 の mut.py・mut67.py）と同じ変え方。z と対照 0 を足した。w の予定は、点検の後に足した試験〈水の請求の分だけ支払い率が下がる〉で緑から赤へ替えた・x も点検の後に足した
import re, subprocess, sys
W, OUT, pick = sys.argv[1:4]
F = 'PriceOfBread.SimCore/Fiscal.cs'; S = 'PriceOfBread.SimCore/Simulation.cs'; D = 'PriceOfBread.Display/FiscalTables.cs'; E_ = 'PriceOfBread.SimCore/EconomyStep.cs'; I = 'PriceOfBread.SimCore/Instruments/Instruments.cs'; R = 'PriceOfBread.SimCore/Instruments/InstrumentsRelief.cs'; T = 'PriceOfBread.Tests/ReliefInstrumentTests.cs'
CALL = 'r.InfraBudget = Fiscal.WaterBudget(World, r, World.AdminSpending, spendableRevenue, nationPop);'
PURSE = 'double purse = adminLevel * c.AdminBudgetFrac.Value * spendable * (need / adminNeed);'
RET = 'return Math.Min(need * Math.Max(r.Markets[Catalog.InfrastructureId].Price, 1e-9), purse);'
PAY = 'r.AdminBudget *= payRate; r.InfraBudget *= payRate;'
C = '(World.LastInterestPerMonth + World.LastWelfareCostPerMonth + World.LastPensionCostPerMonth + World.LastColonialUpkeepPerMonth).Value;'
WT = 'r.AdminBudget + r.InfraBudget + r.SoldierPayBudget   //'; W0 = WT.replace(' + r.InfraBudget', ''); IW = ' c[(int)Item.Infra] += r.InfraBudget;'
GOLD = 'w.MonetaryLaw = MonetaryStandardLaw.Gold; w.Policy.MonetaryTarget = (int)MonetaryStandardLaw.Gold; '
n = lambda *c: '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + x + '.' for x in c)
WAT = n('WaterBudgetTests') + '|FullyQualifiedName~行政費の'; WEL = n('WelfareNeedBehaviorTests'); REL = n('ReliefInstrumentTests'); TRK = 'FullyQualifiedName~計器を出しても軌道は変わらず'
CAND = n(*'ArrearsOpenedRoomTests ForeignInterestArrearsTests CurrencyMemoryFadeTests DevaluationCapReliefTests PriceLevelPressureTests SubsidyMarkupTests SoldierFoodPriceTests SoldierPayFoodTests RecruitWageLaborPriceTests TreasuryLedgerTests WelfareNeedTests WelfareNeedBehaviorTests WaterBudgetTests MilitaryTests FiscalTests FsxTests ReliefInstrumentTests ConservationTests'.split()) + '|' + TRK + '|FullyQualifiedName~借入の門の周りの列が|FullyQualifiedName~借越'
W1, W2, W3, W45, WT_, W6, W78, W9 = '残りの歳入が変わっても', '財布が縛る時は', '財布が余る時は', '水の予算は都市の人の比で', '国庫が厚い月は', '払えない月の支払い率は', '段と使えるお金に比例し', '行政費の見込みに上下水道'
M = [('0 壊さない（対照・全部のクラス）', [], WAT + '|' + WEL + '|' + REL + '|' + TRK, []),
 ('z 着手前の式を丸ごと戻す（何もしない実装）', [(S, CALL, 'r.InfraBudget = nationPop > 1e-9 ? (World.AdminSpending * 0.15 * World.FiscalCapacityPerMonth * popShare).Value : 0;')], WAT, [W1, W45, WT_]),
 ('a 元を残りの歳入へ戻す', [(S, CALL, CALL.replace('spendableRevenue', 'World.FiscalCapacityPerMonth.Value'))], WAT, [W1]),
 ('b 財布を外す', [(F, RET, 'return need * Math.Max(r.Markets[Catalog.InfrastructureId].Price, 1e-9) + 0 * purse;')], WAT, [W2]),
 ('c 必要×値段で切らない', [(F, RET, 'return purse;')], WAT, [W3]),
 ('d 人口の割合で配る', [(F, PURSE, 'double purse = adminLevel * c.AdminBudgetFrac.Value * spendable * (r.SumPopulation() / nationPop);')], WAT, [W45]),
 ('e .5 と別の割合を置く', [(F, PURSE, PURSE.replace('c.AdminBudgetFrac.Value', '0.15'))], WAT, [W45]),
 ('f 率を掛け忘れる', [(S, PAY, 'r.AdminBudget *= payRate;')], WAT, [W6]),
 ('g 率を 2 度掛ける', [(S, PAY, 'r.AdminBudget *= payRate; r.InfraBudget *= payRate * payRate;')], WAT, [W6]),
 ('h 0 の下の端を外す', [(F, ' || !(spendable > 0)', '')], WAT, [W78]),
 ('i 必要 0 の門を外す', [(F, ' || !(adminNeed > 0)', '')], WAT, [W78]),
 ('j 水道局の門を外す', [(F, ' || !EconomyStep.HasProducerOf(r, Catalog.InfrastructureId, r.Markets.Length)', '')], WAT, [W78]),
 ('k 段を読まない', [(F, PURSE, PURSE.replace('adminLevel * ', ''))], WAT, [W78]),
 ('l 画面に水を足さない', [(D, 'admin += Fiscal.WaterBudget(', '_ = Fiscal.WaterBudget(')], WAT, [W9]),
 ('m 画面が今の段を読む', [(D, 'Fiscal.WaterBudget(w, rg, w.Policy.AdminSpendingTarget,', 'Fiscal.WaterBudget(w, rg, w.AdminSpending,')], WAT, [W9]),
 ('n 画面が国庫の溜まりを落とす', [(D, 'spendable = w.SpendableRevenueOf(budgetBase);', 'spendable = budgetBase;')], WAT, [W9]),
 ('o 水だけに先月の歳入を渡す', [(S, CALL, CALL.replace('spendableRevenue', 'World.LastRevenuePerMonth.Value'))], WAT, [WT_]),
 ('p 請求の和から社会保障と年金を外す', [(S, C, '(World.LastInterestPerMonth + World.LastColonialUpkeepPerMonth).Value;')], WEL, ['law: PoorLaw', 'law: Pension']),
 ('q 請求の和から年金だけを外す', [(S, C, C.replace(' + World.LastPensionCostPerMonth', ''))], WEL, ['law: Pension']),
 ('r 計器が支払い率を掛け忘れる', [(R, '(plan.Welfare[pi] + plan.Pension[pi]) * payRate; pi++;', '(plan.Welfare[pi] + plan.Pension[pi]); pi++;')], REL, ['支払い率が1を割る盤では']),
 ('s 請求の和からだけ水を外す', [(S, WT, W0)], TRK, ['計器を出しても軌道は変わらず']),
 ('v 給付の計器の盤で通貨の法を元に戻す', [(T, GOLD, '')], REL, ['支払い率が1を割る盤では']),
 ('w 請求の和と計器の項目の両方から水を外す', [(S, WT, W0), (I, IW, '')], WAT, ['水の請求の分だけ']),
 ('x 水の決済だけ 2 倍払う', [(E_, 'double pay = got * clearPrice * mul;', 'double pay = got * clearPrice * mul * (gid == Catalog.InfrastructureId ? 2 : 1);')], WAT, [W6])]
free = lambda: float(subprocess.run(['powershell', '-NoProfile', '-Command', '(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB'], capture_output=True, text=True).stdout)
for k, E, flt, want in M:
    if pick != 'all' and k[0] not in pick.split(','): continue
    if free() < 4: print(k, '未実行（空きメモリ）', sep='\t', flush=True); continue
    O = {f: open(f'{W}/{f}', 'rb').read() for f, _, _ in E}
    for f, a, _ in E: assert O[f].count(a.encode()) == 1, (k, f, O[f].count(a.encode()))
    try:
        for f, a, b in E: open(f'{W}/{f}', 'wb').write(O[f].replace(a.encode(), b.encode()))
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--nologo', '-m:2', '--filter', flt], cwd=W, capture_output=True, text=True, encoding='utf-8', errors='replace')
        t = r.stdout + r.stderr; open(f'{OUT}/mut_{k[0]}.log', 'w', encoding='utf-8', newline='\n').write(t)
        red = sorted(set(re.findall(r'^\s+(?:失敗|Failed) (?:PriceOfBread\.Tests\.)?(.+?) \[', t, re.M))); end = re.findall(r'(?:成功|失敗|Passed|Failed)!.*', t)[-1:]
        built = bool(end) and ' error ' not in t; ok = built and (all(any(x in y for y in red) for x in want) if want else not red and r.returncode == 0)
        print(k, '予定 ' + ('・'.join(want) or '緑'), ('緑' if not red else f'赤 {len(red)}：' + '・'.join(red)) if built else 'ビルド誤りか試験 0', '一致' if ok else '★不一致', *end, sep='\t', flush=True)
    finally:
        for f, o in O.items(): open(f'{W}/{f}', 'wb').write(o)
