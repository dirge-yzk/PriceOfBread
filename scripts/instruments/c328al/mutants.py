# (2155) c328al 突然変異の台本：使い捨ての木で 1 つずつ変異を入れ、隔離ビルドで名指した試験だけを回し、trx から赤の試験を数える。
# 使い方: python -I -X utf8 mutants.py <使い捨ての木> <artifacts の道> <出力の表> [変異名 ...]
# 変異の表は事前登録 measurements/m2155_20261221_prereg_al.txt 6.（mu1〜mu6）。ファイルはバイトで読み書き（CR を保つ）・終わったら元へ戻す。
import os, re, subprocess, sys, xml.etree.ElementTree as ET
CAT = 'PriceOfBread.SimCore/Catalog.cs'
ECO = 'PriceOfBread.SimCore/EconomyStep.cs'
LT = 'PriceOfBread.Tests/LaborPerOutputOfTests.cs'
FARM = 'public static double FarmLaborPerOutputOf(int id) => IsMineral(id) ? 0.4 : id switch { RiceId => 1.75, PreservedMeatId => 2.0, DriedFishId => 1.5, _ => 0.75 };'
MUT = {
    'mu1': (CAT, FARM, FARM.replace('RiceId => 1.75', 'RiceId => 0.88'), '米を 0.88 に戻す'),
    'mu2': (CAT, FARM, FARM.replace('_ => 0.75', '_ => 0.4'), '作物を 0.4 に戻し米だけ新しい値'),
    'mu3': (CAT, FARM, FARM.replace('id switch { ', 'id switch { ClothingId or FurnitureId or LiquorId or CheeseId or LeatherGoodsId or LumberId or PaperId => 0.4, '), '家内工業の 7 財だけ 0.4'),
    'mu4': (CAT, FARM, FARM.replace('IsMineral(id) ? 0.4', 'IsMineral(id) ? 0.75'), '鉱物にも 0.75'),
    'mu5': (ECO, 'SubsQ[gd.Id] = Catalog.FarmLaborPerOutputOf(g) * y;', 'SubsQ[gd.Id] = 0.4 * y;', 'SubsQ を 0.4 の定数で組む写し'),
    'mu6': (LT, 'double expect = Mineral13.Contains(g.Name) ? 0.4 : g.Name switch { "米" => 1.75, "加工肉" => 2.0, "干物" => 1.5, _ => 0.75 };',
            'double expect = Mineral13.Contains(g.Name) ? 0.4 : g.Name switch { "米" => 1.75, "加工肉" => 2.0, "干物" => 1.5, _ => 0.4 };', '期待の側を壊す（T5 の作物 0.75→0.4）'),
}
FILTER = 'FullyQualifiedName~LaborPerOutputOfTests|FullyQualifiedName~HouseholdLumberRingTests|FullyQualifiedName~MeatPriceDataTests|FullyQualifiedName~HouseholdPaperTests'

def trx(path):
    ns = {'t': 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
    root = ET.parse(path).getroot()
    res = [(r.get('testName'), r.get('outcome')) for r in root.iter('{%s}UnitTestResult' % ns['t'])]
    return res

def main():
    tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
    names = sys.argv[4:] or list(MUT)
    rows = []
    for m in names:
        f, old, new, what = MUT[m]
        p = os.path.join(tree, f)
        b = open(p, 'rb').read()
        ob, nb = old.encode('utf-8'), new.encode('utf-8')
        assert b.count(ob) == 1, (m, f)
        open(p, 'wb').write(b.replace(ob, nb))
        try:
            log = os.path.join(art, f'{m}.log'); tx = os.path.join(art, f'{m}.trx')
            if os.path.exists(tx): os.remove(tx)
            with open(log, 'wb') as lf:
                rb = subprocess.call(['dotnet', 'build', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--artifacts-path', art], cwd=tree, stdout=lf, stderr=subprocess.STDOUT)
                if rb != 0:
                    rows.append(f'{m}\t{what}\tビルド失敗\t-'); continue
                subprocess.call(['dotnet', 'test', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', FILTER, '--logger', f'trx;LogFileName={tx}'], cwd=tree, stdout=lf, stderr=subprocess.STDOUT)
            res = trx(tx)
            red = sorted(n.split('.')[-1] if '.' in n else n for n, o in res if o != 'Passed')
            rows.append(f"{m}\t{what}\t回した {len(res)}・赤 {len(red)}\t{'・'.join(red) if red else '（赤なし）'}")
        finally:
            open(p, 'wb').write(b)
        print(rows[-1], flush=True)
    with open(out, 'wb') as o:
        o.write(('変異\t中身\t数\t赤の試験\n' + '\n'.join(rows) + '\n').encode('utf-8'))

if __name__ == '__main__':
    main()
