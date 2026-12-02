#!/usr/bin/env python3
# (1531) c171gw：突然変異の台本（使い捨ての木で、新しい試験のクラス InstrumentLandBaseCopyTests だけを回す）。c170g8/mut.py の型。
#   python scripts/instruments/c171gw/mut.py <使い捨ての木> <artifacts> <出力のフォルダ> [名,...]
# 1 本ずつ：ソースを書き換える → ビルド → クラスを回す → 元へ戻す。結果は <出力のフォルダ>/mutation.txt（名・説明・書き換えた所・終了の値・合計の行・赤の試験の名）。
# mu9b・mu10・mu10b・mu11 は (1526) の同じ名の突然変異と同じ形（計器の写しの基数を地代だけへ）。引数を外した後の木でも当たるよう、LandTaxBase の呼びは両方の字を試す。
import os, subprocess, sys
TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
ONLY = sys.argv[4].split(',') if len(sys.argv) > 4 else None
SC = 'PriceOfBread.SimCore/'; IN = SC + 'Instruments/'
FILTER = 'FullyQualifiedName~InstrumentLandBaseCopyTests'
LB = 'p.LandRentPerMonth + p.LandTaxBasisAdjPerMonth'
LV = 'double landBase = p.LandRentPerMonth.Value + p.LandTaxBasisAdjPerMonth.Value;'
PPS = ['System.Math.Max(0, Fiscal.LandTaxBase(c, p).Value);', 'System.Math.Max(0, Fiscal.LandTaxBase(p).Value);']
# （名・ファイル・旧の字の候補・新の字・何番目の出現か・説明）
MUTS = [
    ('mu0', None, None, None, 0, '突然変異なし（対照）'),
    ('mu9b', IN + 'InstrumentsLandsale.cs', [LV], 'double landBase = p.LandRentPerMonth.Value;', 1, '計器 landsale の基数（2 つ目＝:281）を地代へ'),
    ('mu10', IN + 'InstrumentsPopPref.cs', ['tl += ' + s for s in PPS], 'tl += rn;', 0, '計器 poppref の国の和の基数（:23）を地代へ'),
    ('mu10b', IN + 'InstrumentsPopPref.cs', ['double lb = ' + s for s in PPS], 'double lb = rn;', 0, '計器 poppref の POP の基数（:47）を地代へ'),
    ('mu11', IN + 'InstrumentsSubst.cs', ['double lb = (' + LB + ').Value;'], 'double lb = (p.LandRentPerMonth).Value;', 0, '計器 subst の基数（:302）を地代へ'),
    ('mu1', SC + 'Fiscal.cs', ['=> ' + LB + ';'], '=> p.LandRentPerMonth;', 0, 'Fiscal.LandTaxBase の差分の項を外す（記録）'),
]
def run(cmd, log):
    env = dict(os.environ, MSBUILDDISABLENODEREUSE='1', AVALONIA_TELEMETRY_OPTOUT='1')
    with open(log, 'wb') as f:
        return subprocess.call(cmd, cwd=TREE, stdout=f, stderr=subprocess.STDOUT, env=env)
os.makedirs(OUT, exist_ok=True)
res = os.path.join(OUT, 'mutation.txt')
with open(res, 'ab') as fo:
    for name, path, olds, new, nth, what in MUTS:
        if ONLY and name not in ONLY: continue
        orig = None
        if path:
            fp = os.path.join(TREE, path); orig = open(fp, 'rb').read()
            hit = [o.encode('utf-8') for o in olds if orig.count(o.encode('utf-8')) > nth]
            if len(hit) != 1 or orig.count(hit[0]) != nth + 1:
                fo.write(f'{name}\tSKIP 置き換えの字が合わない\t{what}\n'.encode('utf-8')); fo.flush(); continue
            parts = orig.split(hit[0])
            open(fp, 'wb').write(hit[0].join(parts[:nth + 1]) + new.encode('utf-8') + hit[0].join(parts[nth + 1:]))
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
