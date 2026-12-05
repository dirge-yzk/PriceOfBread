#!/usr/bin/env python3
# (1521) c169g7：突然変異の台本（使い捨ての木で、触れた試験のクラスだけを回す）。
#   python scripts/instruments/c169g7/mut.py <使い捨ての木> <artifacts> <出力のフォルダ> [名,...]
# 1 本ずつ：ソースを書き換える → ビルド → 触れたクラスを回す → 元へ戻す（git checkout -- PriceOfBread.SimCore）。
# 結果は <出力のフォルダ>/mutation.txt（名・書き換えた所・終了の値・合計の行・赤の試験の名）。
import os, subprocess, sys
TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
ONLY = sys.argv[4].split(',') if len(sys.argv) > 4 else None
SC = 'PriceOfBread.SimCore/'
CLASSES = ['LaborWeightTests', 'TradeSkipC4dTests', 'LandSaleTests', 'LandShareTests', 'LandsaleInstrumentTests', 'ColonyPettyEntryTests',
           'UbiquitousMineralTests', 'ResourceRowsTests', 'DormantIdentityTests', 'PopulationInstrumentTests']
FILTER = '|'.join('FullyQualifiedName~' + c for c in CLASSES)
MUTS = [
    ('mu0', None, None, None, '突然変異なし（対照）'),
    ('mu1', SC + 'EconomyStep.cs', 'bool lwW = (lwRole[lp] & 3) != 0;', 'bool lwW = (lwRole[lp] & 3) != 0 && lp < 0;', '重みの道へ入らない（旧の旗 0 の式）'),
    ('mu1b', SC + 'EconomyStep.cs', '        // 役割の器を POP の数まで伸ばし、役割と m を数える。\n', '        if (npops < 0)\n', '役割と m の塊を回さない'),
    ('mu2', SC + 'Fiscal.cs', 'if (rp < 1.0 && kLand > 0) (landSales', 'if (rp < 1.0 && kLand > 0 && kLand < 0) (landSales', '公売の Add を外す'),
    ('mu3', SC + 'Meritocracy.cs', 'if (t.Size <= Eps && idx != r.MerchantPopIndex) continue;', 'if (t.Size <= Eps) continue;', '空の商人の行き先の例外を外す'),
    ('mu3b', SC + 'Meritocracy.cs', 'if (t.Size <= Eps && idx != r.MerchantPopIndex) continue;', 'if (t.Size <= Eps && idx < 0) continue;', '例外を職人にも広げる'),
    ('mu4', SC + 'Catalog.cs', '=> id is LimestoneId or SilicaSandId or ClayId;', '=> id < 0 && id is LimestoneId or SilicaSandId or ClayId;', '遍在の財の述語を常に偽'),
    ('mu5', SC + 'Simulation.cs', '= p;   // resources〔履歴 Simulation.cs#56〕\n',
     '= p;   // resources〔履歴 Simulation.cs#56〕\n        resources = System.Array.FindAll(resources, g => !((city == "ビルバオ" && g == Catalog.IronOreId) || (city == "マンチェスター" && g == Catalog.SaltId)));\n',
     '旧の枝を戻す（足した 10 行のうち 2 行を配列から外す）'),
    ('mu6', SC + 'Instruments/InstrumentsPop.cs', 'double childWork = cl.ClrW > 0 ?', 'double childWork = cl.ClrW < 0 ?', '計器の影の子の重みを旧の道（ChildWorkFactor）へ'),
]
def run(cmd, log):
    env = dict(os.environ, MSBUILDDISABLENODEREUSE='1', AVALONIA_TELEMETRY_OPTOUT='1')
    with open(log, 'wb') as f:
        return subprocess.call(cmd, cwd=TREE, stdout=f, stderr=subprocess.STDOUT, env=env)
os.makedirs(OUT, exist_ok=True)
res = os.path.join(OUT, 'mutation.txt')
with open(res, 'ab') as fo:
    for name, path, old, new, what in MUTS:
        if ONLY and name not in ONLY: continue
        orig = None
        if path:
            fp = os.path.join(TREE, path); orig = open(fp, 'rb').read()
            o = old.encode('utf-8'); n = orig.count(o)
            if n != 1:
                fo.write(f'{name}\tSKIP 置き換えの字が {n} 件\t{what}\n'.encode('utf-8')); continue
            open(fp, 'wb').write(orig.replace(o, new.encode('utf-8')))
        try:
            rb = run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '-v', 'q', '-nologo'], os.path.join(OUT, name + '.build.txt'))
            if rb != 0:
                fo.write(f'{name}\tBUILDFAIL\t{what}\n'.encode('utf-8')); continue
            tl = os.path.join(OUT, name + '.test.txt')
            rc = run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '--no-build', '--filter', FILTER], tl)
            txt = open(tl, 'rb').read().decode('utf-8', 'replace').splitlines()
            tot = [l.strip() for l in txt if '合計:' in l]
            red = sorted({l.strip().split(' [')[0].replace('失敗 PriceOfBread.Tests.', '') for l in txt if l.strip().startswith('失敗 PriceOfBread.Tests.')})
            fo.write(f'{name}\t{what}\t{path or "-"}\trc={rc}\t{tot[-1] if tot else "合計の行なし"}\n'.encode('utf-8'))
            for r in red: fo.write(f'\t赤\t{r}\n'.encode('utf-8'))
            fo.flush()
        finally:
            if orig is not None: open(os.path.join(TREE, path), 'wb').write(orig)
