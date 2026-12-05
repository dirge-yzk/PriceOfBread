#!/usr/bin/env python3
# (1526) c170g8：突然変異の台本（使い捨ての木で、触れた試験のクラスと計器の試験のクラスだけを回す）。c169g7/mut.py の型。
#   python scripts/instruments/c170g8/mut.py <使い捨ての木> <artifacts> <出力のフォルダ> [名,...]
# 1 本ずつ：ソースを書き換える → ビルド → クラスを回す → 元へ戻す。結果は <出力のフォルダ>/mutation.txt（名・書き換えた所・終了の値・合計の行・赤の試験の名）。
import os, subprocess, sys
TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
ONLY = sys.argv[4].split(',') if len(sys.argv) > 4 else None
SC = 'PriceOfBread.SimCore/'; IN = SC + 'Instruments/'
CLASSES = ['LandTaxFixedBasisTests', 'LandTaxPhiTests', 'LandfixInstrumentTests', 'BasisxInstrumentTests', 'LandShareCrownTests', 'CorncfInstrumentTests', 'DormantIdentityTests',
           'LandbaseInstrumentTests', 'LandsaleInstrumentTests', 'PopPreferenceTests', 'SubstInstrumentTests', 'LandShareTests']
FILTER = '|'.join('FullyQualifiedName~' + c for c in CLASSES)
LB = 'p.LandRentPerMonth + p.LandTaxBasisAdjPerMonth'
LV = 'double landBase = p.LandRentPerMonth.Value + p.LandTaxBasisAdjPerMonth.Value;'
PP = 'System.Math.Max(0, Fiscal.LandTaxBase(c, p).Value);'
# （名・ファイル・旧の字・新の字・何番目の出現か・説明）
MUTS = [
    ('mu0', None, None, None, 0, '突然変異なし（対照）'),
    ('mu1', SC + 'Fiscal.cs', '=> ' + LB + ';', '=> p.LandRentPerMonth;', 0, 'Fiscal.LandTaxBase の差分の項を外す（旧の旗 0 の式）'),
    ('mu2', SC + 'EconomyStep.cs', 'if (world is not null && world.LandTaxBasisFixed && s.IsRgo)', 'if (world is not null && world.LandTaxBasisFixed && s.IsRgo && rent < -1e300)', 0, 'PayOwnerRent の凍結の枝を外す'),
    ('mu3', SC + 'EconomyStep.cs', 'bool crown = ls is { Length: 5 };', 'bool crown = ls is { Length: 55 };', 0, 'PayOwnerRent の crown を偽に（5 個目を持ち主へ寄せる旧の道）'),
    ('mu4', SC + 'World.cs', 'if (p.LandShares is { Length: 5 } ls) f +=', 'if (p.LandShares is { Length: 55 } ls) f +=', 0, 'StateProfitShare の国家の枠の足しを外す'),
    ('mu5', SC + 'EconomyStep.cs', 'bool crown = ls.Length == 5;', 'bool crown = ls.Length == 55;', 0, 'AddRentRecipients の crown を偽に'),
    ('mu6', SC + 'Simulation.cs', '(ls0.Length == 5 ? 4 : ls0.Length)', '(ls0.Length == 55 ? 4 : ls0.Length)', 0, '構築の地代の種の枠の数を旧の道へ'),
    ('mu7', SC + 'PolicyPreferences.cs', 'double lb = System.Math.Max(0, Fiscal.LandTaxBase(w.Coef, p).Value);', 'double lb = rn;', 0, '選好の土台の土地税の基数を地代へ'),
    ('mu8', IN + 'InstrumentsLandbase.cs', 'bool on = true;', 'bool on = false;', 0, '計器 landbase の on を偽に'),
    ('mu9', IN + 'InstrumentsLandsale.cs', LV, 'double landBase = p.LandRentPerMonth.Value;', 0, '計器 landsale の基数（1 つ目＝:145）を地代へ'),
    ('mu9b', IN + 'InstrumentsLandsale.cs', LV, 'double landBase = p.LandRentPerMonth.Value;', 1, '計器 landsale の基数（2 つ目＝:281）を地代へ'),
    ('mu10', IN + 'InstrumentsPopPref.cs', 'tl += ' + PP, 'tl += rn;', 0, '計器 poppref の国の和の基数を地代へ'),
    ('mu10b', IN + 'InstrumentsPopPref.cs', 'double lb = ' + PP, 'double lb = rn;', 0, '計器 poppref の POP の基数を地代へ'),
    ('mu11', IN + 'InstrumentsSubst.cs', 'double lb = (' + LB + ').Value;', 'double lb = (p.LandRentPerMonth).Value;', 0, '計器 subst の基数を地代へ'),
    ('mu12', IN + 'InstrumentsCorncf.cs', 'if (ls.Length == 5 && ls[4] > 0) crown +=', 'if (ls.Length == 55 && ls[4] > 0) crown +=', 0, '計器 corncf の国家の枠を数えない'),
    ('mu13', IN + 'InstrumentsLandshare.cs', '=> ls.Length == 5 ? 4 : ls.Length;', '=> ls.Length;', 0, '計器 landshare の枠の数を旧の道へ'),
    ('mu13b', IN + 'InstrumentsLandshare.cs', '=> ls.Length == 5 ? ls[k] / (1.0 - ls[4]) : ls[k];', '=> ls[k];', 0, '計器 landshare の枠の重みを旧の道へ'),
]
def run(cmd, log):
    env = dict(os.environ, MSBUILDDISABLENODEREUSE='1', AVALONIA_TELEMETRY_OPTOUT='1')
    with open(log, 'wb') as f:
        return subprocess.call(cmd, cwd=TREE, stdout=f, stderr=subprocess.STDOUT, env=env)
os.makedirs(OUT, exist_ok=True)
res = os.path.join(OUT, 'mutation.txt')
with open(res, 'ab') as fo:
    for name, path, old, new, nth, what in MUTS:
        if ONLY and name not in ONLY: continue
        orig = None
        if path:
            fp = os.path.join(TREE, path); orig = open(fp, 'rb').read()
            o = old.encode('utf-8'); parts = orig.split(o)
            if len(parts) - 1 <= nth or (nth == 0 and len(parts) - 1 > 1 and name not in ('mu9',)):
                fo.write(f'{name}\tSKIP 置き換えの字が {len(parts) - 1} 件\t{what}\n'.encode('utf-8')); fo.flush(); continue
            open(fp, 'wb').write(o.join(parts[:nth + 1]) + new.encode('utf-8') + o.join(parts[nth + 1:]))
        try:
            rb = run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '-v', 'q', '-nologo'], os.path.join(OUT, name + '.build.txt'))
            if rb != 0:
                fo.write(f'{name}\tBUILDFAIL\t{what}\n'.encode('utf-8')); fo.flush(); continue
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
