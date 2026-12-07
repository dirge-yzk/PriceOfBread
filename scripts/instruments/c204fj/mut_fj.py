# (1690) c204fj 突然変異（㉚・c200fb/mut_fb.py の形）：使い捨ての木（git archive）に 1 か所ずつ変異を入れ、試験を回して赤と緑を書く（バイトで読み書き・隔離ビルド）。
# 使い方: python -I -X utf8 mut_fj.py <コミット> <作業フォルダ（D:/…）> <出力の表> [変異の名,...]
import sys, os, subprocess, shutil, re
commit, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
REPO = 'D:/PoB_work/wt_c204fj'
SC = 'PriceOfBread.SimCore/'; TS = 'PriceOfBread.Tests/'
PARL = SC + 'Parliament.cs'
CR, LF = b'\r' + b'\n', b'\n'
M = {
 'mu1': (SC + 'MarketFlow.cs', 'double capD = totalDemand;', 'var DepositInitFromCapacity = 1; double capD = totalDemand;', 'RetiredNameRosterTests', '名を 1 つ SimCore へ書き戻す（予言＝赤）'),
 'mu2a': (TS + 'PriceSupplyImportOnceImTests.cs', 'Near(Rest(BC, 140), x1', 'Near(Rest(BC, 100), x1', 'PriceSupplyImportOnceImTests', '移した番人の期待 供給 140 を 100 へ（予言＝赤）'),
 'mu2b': (TS + 'EquipFillPeaceNeedTests.cs', 'Assert.True(K * after.Readiness >= before.Readiness * (1 - 1e-9),', 'Assert.True(K * after.Readiness >= before.Readiness * 2.0,', 'EquipFillPeaceNeedTests', '移した番人の期待の式を壊す（予言＝赤）'),
 'mu2c': (TS + 'ConscriptTargetByEnvelopeTests.cs', 'Assert.Equal(System.Math.Max(seats, econ), Col("newWarTargetK")', 'Assert.Equal(System.Math.Max(seats, econ) * 1.5, Col("newWarTargetK")', 'ConscriptTargetByEnvelopeTests', '移した番人の期待を 1.5 倍（予言＝赤）'),
 'mu3a': (SC + 'MarketFlow.cs', '            stockSide += m.LastExport;', '', 'PriceSupplyImportOnceImTests', '備蓄の項の LastExport の足しを外す（予言＝赤）'),
 'mu3b': (SC + 'MarketFlow.cs', 'if (good.Tier != GoodTier.Service) capD += m.LastExport;', 'if (false) capD += m.LastExport;', 'PriceSupplyImportOnceImTests|FullyQualifiedName~TradeClearingTests', '供給の上限の LastExport の足しを外す（予言＝赤）'),
 'mu3c': (SC + 'Military.cs', 'return Math.Max(seat, econ < warMan ? econ : warMan);', 'return Math.Max(seat, warMan);', 'ConscriptTargetByEnvelopeTests', '器の min を外す（予言＝赤）'),
 'mu3d': (SC + 'EconomyStep.cs', 'double want = region.MilitaryScalePeace * milRates[b] * mul;', 'double want = region.MilitaryScale * milRates[b] * mul;', 'EquipFillPeaceNeedTests', '平時の必要を戦時の必要へ（予言＝赤）'),
 'mu3e': (SC + 'Simulation.cs', 'Calendar.PerMonthToPerYear(desSum) * c.DepositYearsAtBirth;', 'Calendar.PerMonthToPerYear(outSum) * c.DepositYearsAtBirth;', 'DepositInitFromCapacityTests', '鉱脈の初めの量を産出へ（予言＝赤）'),
 'mu3f': (SC + 'MarketFlow.cs', 'm.TargetStock = coef.TargetStockBuffer * totalDemand;', 'm.TargetStock = System.Math.Max(coef.TargetStockFloor, coef.TargetStockBuffer * totalDemand);', 'TargetStockByDemandTests', '在庫の目標に床を戻す（予言＝赤）'),
 'mu3g': (SC + 'MarketFlow.cs', 'double stockSide = m.LastProduced + m.Stock;', 'double stockSide = flowIn + m.Stock;', 'PriceSupplyImportOnceImTests', '備蓄の項で輸入を 2 度数える（予言＝赤）'),
 'mu3h': (SC + 'EconomyStep.cs', 'double desiredInv = coef.DesiredInventoryCover * im.LastDemand;', 'double desiredInv = System.Math.Max(coef.TargetStockFloor, coef.DesiredInventoryCover * im.LastDemand);', 'TargetStockByDemandTests', '望ましい在庫に床を戻す（予言＝赤）'),
}
tree = work + '/mt'
def sh(cmd): return subprocess.run(cmd, shell=True, capture_output=True)
def fresh():
    if os.path.exists(tree): shutil.rmtree(tree)
    os.makedirs(tree)
    r = sh(f'git -C {REPO} archive {commit} | tar -x -C {tree}')
    assert r.returncode == 0, r.stderr
    import time
    now = time.time()
    for dp, dn, fn in os.walk(tree):   # 取り出した字の更新時刻をそろえて今にする（古い時刻だと差分ビルドが再コンパイルを飛ばす）
        for x in fn: os.utime(os.path.join(dp, x), (now, now))
def edit(path, old, new):
    p = f'{tree}/{path}'; d = open(p, 'rb').read(); crlf = CR in d
    o = old.encode('utf8'); n = new.encode('utf8')
    if crlf: o = o.replace(LF, CR); n = n.replace(LF, CR)
    assert d.count(o) == 1, (path, d.count(o), old[:50]); open(p, 'wb').write(d.replace(o, n))
open(out, 'w', encoding='utf8').write(f'(1690) c204fj 突然変異の結果（木＝{commit}・scripts/instruments/c204fj/mut_fj.py）' + chr(10))
for name, (path, old, new, cls, what) in M.items():
    if only and name not in only: continue
    fresh()   # 変異ごとに木を作り直す（隔離ビルドの置き場は共有＝差分ビルド）
    edit(path, old, new)
    cmd = f'cd {tree} && dotnet test PriceOfBread.Tests -c Release --artifacts-path {work}/mt_art -nologo --filter "FullyQualifiedName~{cls}" 2>&1'
    lines = sh(cmd).stdout.decode('utf8', 'replace').splitlines()
    summ = [l.strip() for l in lines if re.search(r'(失敗!|成功!|Failed!|Passed!|error )', l)][:3]
    fails = [l.strip()[:200] for l in lines if re.match(r'\s*(失敗|Failed) PriceOfBread', l)][:8]
    with open(out, 'a', encoding='utf8') as f:   # 1 本ごとに追記（途中で落ちても残す）
        f.write(f'{name} {what}［{cls}］ ' + ' / '.join(summ) + chr(10))
        for l in fails: f.write('  ' + l + chr(10))
