# (2247) c348al 突然変異の台本（(2155) c328al の台本の載せ直し）：使い捨ての木で 1 つずつ変異を入れ、ビルドして名指した試験だけを回し、trx から赤の試験を数える。
# 使い方: python -I -X utf8 mutants.py <使い捨ての木> <出力の表> [変異名 ...]   （muold は環境変数 OLDCORE＝着手前の SimCore のフォルダ）
# 変異の表は事前登録 measurements/m2247_20261224_prereg_al.txt 6.。ファイルはバイトで読み書き・終わったら元へ戻す。
import os, re, shutil, subprocess, sys, xml.etree.ElementTree as ET
CAT = 'PriceOfBread.SimCore/Catalog.cs'; ECO = 'PriceOfBread.SimCore/EconomyStep.cs'; SIM = 'PriceOfBread.SimCore/Simulation.cs'
TT = 'PriceOfBread.Tests/'
FARM = 'public static double FarmLaborPerOutputOf(int id) => IsMineral(id) ? 0.4 : id switch { RiceId => 1.75, PreservedMeatId => 2.25, DriedFishId => 1.5, _ => 0.75 };'
FACT = 'public static double LaborPerOutputOf(int id) => id switch { FlourId => 0.05, BreadId => 0.25, PreservedMeatId => 2.25, DriedFishId => 1.5, _ => 0.5 };'
EXPT = 'double expect = Mineral13.Contains(g.Name) ? 0.4 : g.Name switch { "米" => 1.75, "加工肉" => 2.25, "干物" => 1.5, _ => 0.75 };'
RUB = 'new Input(Catalog.LimestoneId, 0.5), new Input(Catalog.ElectricityId, 0.5), new Input(Catalog.LaborId, Catalog.LaborPerOutputOf(Catalog.RubberId))'
MUT = {
    'mu0': (CAT, FARM, FARM, '対照（字を変えない）'),
    'mu1': (CAT, FARM, FARM.replace('RiceId => 1.75', 'RiceId => 0.88'), '米を 0.88 に戻す'),
    'mu2': (CAT, FARM, FARM.replace('_ => 0.75', '_ => 0.4'), '作物を 0.4 に戻し米だけ新しい値'),
    'mu3': (CAT, FARM, FARM.replace('id switch { ', 'id switch { ClothingId or FurnitureId or LiquorId or CheeseId or LeatherGoodsId or LumberId or PaperId => 0.4, '), '家内工業の 7 財だけ 0.4'),
    'mu4': (CAT, FARM, FARM.replace('IsMineral(id) ? 0.4', 'IsMineral(id) ? 0.75'), '鉱物にも 0.75'),
    'mu5': (ECO, 'SubsQ[gd.Id] = Catalog.FarmLaborPerOutputOf(g) * y;', 'SubsQ[gd.Id] = 0.4 * y;', '自給の計算だけ 0.4 の定数で組む写し'),
    'mu6': (TT + 'LaborPerOutputOfTests.cs', EXPT, EXPT.replace('_ => 0.75', '_ => 0.4'), '期待の側を壊す（T5 の作物 0.75→0.4）'),
    'mu7': (CAT, FACT, FACT.replace('PreservedMeatId => 2.25', 'PreservedMeatId => 2.0'), '加工肉の工場の口だけ 2.0'),
    'mu8': (CAT, FARM, FARM.replace('PreservedMeatId => 2.25', 'PreservedMeatId => 2.0'), '加工肉の農の口だけ 2.0'),
    'mu9': (SIM, RUB, RUB.replace('ElectricityId, 0.5', 'ElectricityId, 0.25'), '合成ゴムの電力 0.25'),
    'mu10': (TT + 'StapleTwoTierTests.cs', 's.GoodId == g || s.Inputs.Any(x => x.GoodId == g));', 's.GoodId == g);', '飼料の作り手を外す直しを外す'),
    'mu11': (TT + 'ColonialPopTests.cs', '        col.Producers.RemoveAll(p => Colonial.AbsenteeRgo(col, p) && p.GoodId != Catalog.CoffeeId);\n', '', '植民地の盤の直しを外す'),
    'mu12': (TT + 'OpportunityUnempOnceTests.cs', 'var food = labor.ToDictionary(k => k, k => FoodCost(a, k.Item1, k.Item2));', 'var food = labor.ToDictionary(k => k, k => a.World.Regions[k.Item1].Pops[k.Item2].LastEarnedPerMonth.Value);', '失業の層の盤の直しを外す（貯蓄の基準を稼ぎへ戻す）'),
    'muold': (None, None, None, '着手前の SimCore'),
}
CLS = ['LaborPerOutputOfTests', 'MeatPriceDataTests', 'RecipeOrderLine1Tests', 'HouseholdLumberRingTests', 'HouseholdPaperTests', 'HouseholdProductionTests', 'BuildingGoodBundleTests',
       'SubsistenceFirstTests', 'FullChainTests.畳んだ中間財', 'SulfuricAcidSodaAshTests', 'StapleTwoTierTests.T10', 'StapleTwoTierTests.T12', 'ColonialPopTests.植民地の月の決算', 'OpportunityUnempOnceTests.U5']
FILTER = '|'.join('FullyQualifiedName~' + c for c in CLS)
def trx(path):
    root = ET.parse(path).getroot()
    return [(r.get('testName'), r.get('outcome')) for r in root.iter('{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}UnitTestResult')]
def main():
    tree, out = sys.argv[1], sys.argv[2]; names = sys.argv[3:] or list(MUT); rows = []
    logs = os.path.join(tree, 'mutlogs'); os.makedirs(logs, exist_ok=True)
    env = dict(os.environ, DOTNET_CLI_UI_LANGUAGE='en')
    for m in names:
        f, old, new, what = MUT[m]; keep = {}
        if f is None:
            src = os.environ['OLDCORE']
            for n in ('Catalog.cs', 'Simulation.cs'):
                p = os.path.join(tree, 'PriceOfBread.SimCore', n); keep[p] = open(p, 'rb').read(); shutil.copyfile(os.path.join(src, n), p); os.utime(p)
        else:
            p = os.path.join(tree, f); b = open(p, 'rb').read(); keep[p] = b
            assert b.count(old.encode()) == 1, (m, f, b.count(old.encode())); open(p, 'wb').write(b.replace(old.encode(), new.encode()))
        try:
            tx = os.path.join(logs, f'{m}.trx')
            if os.path.exists(tx): os.remove(tx)
            with open(os.path.join(logs, f'{m}.log'), 'wb') as lf:
                if subprocess.call(['dotnet', 'build', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '-nodeReuse:false'], cwd=tree, stdout=lf, stderr=subprocess.STDOUT, env=env):
                    rows.append(f'{m}\t{what}\tビルド失敗\t-'); print(rows[-1], flush=True); continue
                subprocess.call(['dotnet', 'test', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--no-build', '--filter', FILTER, '--logger', f'trx;LogFileName={tx}'], cwd=tree, stdout=lf, stderr=subprocess.STDOUT, env=env)
            res = trx(tx); red = sorted(re.sub(r'^PriceOfBread\.Tests\.', '', n) for n, o in res if o != 'Passed')
            rows.append(f"{m}\t{what}\t回した {len(res)}・赤 {len(red)}\t{'・'.join(red) if red else '（赤なし）'}")
        finally:
            for p, b in keep.items(): open(p, 'wb').write(b)
        print(rows[-1], flush=True)
    with open(out, 'ab') as o: o.write(('\n'.join(rows) + '\n').encode('utf-8'))
if __name__ == '__main__':
    main()
