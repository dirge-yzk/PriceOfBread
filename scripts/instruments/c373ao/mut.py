# (2367) c373ao 突然変異：使い捨ての写し <写しの親>/src を 1 つずつ壊して、表の試験のクラスだけを回す
# (2377) 使い方：python -I -X utf8 mut.py <木> <写しの親> <出力> <この線のコミット> <着手前のコミット> <名…>（写しの src は git archive でこの線のコミットから先に作る・台本の頭の定数は引数へ移した）
import subprocess, sys, os, re, shutil
T, P, OUT, HEAD, OLD = sys.argv[1:6]; M = P + '/src'
ES = 'PriceOfBread.SimCore/EconomyStep.cs'; IA = 'PriceOfBread.SimCore/Instruments/InstrumentsArms.cs'; PO = 'PriceOfBread.App/ViewModels/GameViewModel.Politics.cs'
git = lambda rev, f: subprocess.run(['git', '-C', T, 'show', f'{rev}:{f}'], capture_output=True, check=True).stdout
pris = {f: git(HEAD, f) for f in (ES, IA, PO)}
WC, AO, NP = 'WarConsumableOrderTests', 'ArmsOrderOnceTests', 'NavalPortProcurementTests'
RET = 'BudgetShare(budget, needWant), BudgetShare(Math.Max(0, budget - needWant), warWant));'
MUT = {
 'm0': ([], [WC, AO, NP], True),
 'old': (None, [WC, AO, NP], True),
 'm1': ([(ES, RET, 'BudgetShare(budget, need), BudgetShare(Math.Max(0, budget - need), war));')], [WC], True),
 'm2': ([(ES, 'BaseArmsWarQty(region, coef, b, milRates[b], bMul)) * PriceAfford(bg);', 'BaseArmsWarQty(region, coef, b, milRates[b], bMul));')], [WC], False),
 'm3': ([(ES, RET, '1.0, 1.0);')], [WC], False),
 'm4': ([(IA, 'needCost += scalePeace * rate[b] * p * gates[b];', 'needCost += scalePeace * rate[b] * p;'), (IA, 'warCost += (scale - scalePeace) * rate[b] * p * gates[b];', 'warCost += (scale - scalePeace) * rate[b] * p;')], [WC], False),
 'm5': ([(ES, 'Math.Max(0, budget - needWant)', 'Math.Max(0, budget - need)')], [WC], False),
 'm6': ([(ES, 'PaidCost => NeedWantCost * NeedShare + WarWantCost * WarShare;', 'PaidCost => NeedCost * NeedShare + WarCost * WarShare;')], [AO], False),
 'm7': ([(ES, 'cost += tierQ[b] * region.Markets[goods[b]].Price;', 'cost += TierQty(region, coef, goods[b], rates[b], true, LandMul(coef, goods[b])) * region.Markets[goods[b]].Price;')], [AO], False),
 'm8': ([(ES, 'coef.MilitaryAirGoods, airRates, false, true);', 'coef.MilitaryAirGoods, airRates, false);'), (ES, 'aCost += airFuelNeed * PriceAfford(Catalog.CrudeOilId) * region', 'aCost += airFuelNeed * region')], [AO], False),
 'm9': ([(ES, 'FleetOrderCost(region, coef, fleetQ, true)', 'FleetOrderCost(region, coef, fleetQ)')], [AO], False),
 'm10': ([(ES, 'budgetShare[i] = share[i] * FleetOrderCost(r, coef, q, true)', 'budgetShare[i] = share[i] * FleetOrderCost(r, coef, q)')], [NP], False),
 'm11': ([(ES, 'FleetOrderCost(world.Regions[i], coef, q, true)', 'FleetOrderCost(world.Regions[i], coef, q)')], [NP], False),
 'm12': ([(ES, 'motorFuelWant = basePlan.Order(region.MilitaryScalePeace * coef.MotorFuelRate, (region.MilitaryScale - region.MilitaryScalePeace) * coef.MotorFuelRate) * ', 'motorFuelWant = (region.MilitaryScale > region.MilitaryScalePeace ? basePlan.Order(region.MilitaryScalePeace * coef.MotorFuelRate, (region.MilitaryScale - region.MilitaryScalePeace) * coef.MotorFuelRate) : mfNeed * signalBudget / basePlan.NeedWantCost) * ')], [WC], False),
 'm13': ([(ES, '        return new BaseArmsPlan(need, war, needWant', '        double gs = 0; int gn = 0; for (int b = 0; b < rates.Length; b++) if (rates[b] * LandMul(coef, coef.MilitaryGoods[b]) > 0) { gs += StatePriceAfford(region, coef, coef.MilitaryGoods[b]); gn++; }\n        if (gn > 0) { needWant = need * gs / gn; warWant = war * gs / gn; }\n        return new BaseArmsPlan(need, war, needWant')], [WC], False),
 'm14': ([(ES, 'BaseArmsWarQty(region, coef, b, milRates[b], bMul)) * PriceAfford(bg);', 'BaseArmsWarQty(region, coef, b, milRates[b], bMul)) * PriceAfford(bg) * PriceAfford(bg);')], [WC], False),   # (2377) 値段の門をもう 1 度
 'm15': ([(ES, RET, 'BudgetShare(budget, needWant + warWant), BudgetShare(budget, needWant + warWant));')], [WC], False),   # (2377) 平時の分を先に賄わない
}
for _n, (_e, _, _) in MUT.items():
    for _f, _a, _ in _e or []: assert pris[_f].count(_a.encode()) == 1, (_n, pris[_f].count(_a.encode()), _a[:60])
out = open(OUT, 'a', encoding='utf-8', newline='\n')
for name in sys.argv[6:]:
    ed, cls, ui = MUT[name]
    src = dict(pris) if ed is not None else {f: git(OLD, f) for f in pris}
    for f, a, b in ed or []:
        a, b = a.encode(), b.encode(); assert src[f].count(a) == 1, (name, src[f].count(a), a[:70]); src[f] = src[f].replace(a, b)
    for f, d in src.items():
        if open(f'{M}/{f}', 'rb').read() != d: open(f'{M}/{f}', 'wb').write(d)
    flt = '|'.join('FullyQualifiedName~' + c for c in cls)
    p = subprocess.run(['C:/Program Files/Git/bin/bash.exe', os.path.dirname(os.path.abspath(__file__)).replace('\\', '/') + '/t.sh', M, P + '/art', f'{P}/{name}', flt, 'FullyQualifiedName~WarConsumableScreenTests' if ui else ''], capture_output=True)
    txt = p.stdout.decode('utf-8', 'replace')
    out.write(f'== {name}（{"・".join(cls)}{"・WarConsumableScreenTests" if ui else ""}）rc={p.returncode}\n' + re.sub(r'、期間.*', '', txt) + '\n')
    if name in ('m12', 'old'):   # 落ちた行の番号
        log = open(f'{P}/{name}.t.txt', encoding='utf-8', errors='replace').read()
        for l in re.findall(r'(\w+Tests\.cs:line \d+|\w+Tests\.cs:行 \d+)', log): out.write('   ' + l + '\n')
    out.flush()
