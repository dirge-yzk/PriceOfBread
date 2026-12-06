# (1677) c201fc 突然変異（㉚）：使い捨ての木（git archive）に 1 か所ずつ変異を入れ、試験を回して赤と緑を書く（バイトで読み書き・隔離ビルド）。
# 使い方: python -I -X utf8 mut_fc.py <コミット> <作業フォルダ（D:/…）> <出力の表> [変異の名,...]
import sys, os, subprocess, shutil, re
commit, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
REPO = 'D:/PoB_work/wt_c201fc'
SC = 'PriceOfBread.SimCore/'; TS = 'PriceOfBread.Tests/'
PARL = SC + 'Parliament.cs'
CR, LF = b'\r' + b'\n', b'\n'
M = {
 'mu1': (SC + 'Coefficients.p07_wiring_prewarm.cs', 'public double ClearingIdleSearchQuarters = 4;', 'public double ClearingIdleThrottledScan = 1; public double ClearingIdleSearchQuarters = 4;', 'RetiredNameRosterTests', '名を 1 つ SimCore へ書き戻す'),
 'mu2a': (SC + 'EconomyStep.cs', 'ovf > 0 && dfc > Eps * foodNeed ?', 'ovf > 0 && dfc > 0 ?', 'FoodLedgerTests', '台帳の丸めの許容を外す（移した T1・T2c の主張）'),
 'mu2b': (SC + 'BilateralMarket.cs', 'bool wakeThr = !(tr[t].r.LastTradeThrottle >= 1.0);', 'bool wakeThr = false;', 'ClearingThrottleScanTests', '律速の州の行を起こさない'),
 'mu2c': (SC + 'BilateralMarket.cs', 'if (inTurn && !wakeThr) potW = idleN;', '', 'ClearingThrottleScanTests', '番の標本の行の重みを落とす'),
 'mu3a': (SC + 'PolicyPreferences.cs', 'LordStake(w, a, e, increasing) + IntermediaryStake(w, a, e, increasing))', 'LordStake(w, a, e, increasing))', 'LordStakeD1bD2Tests', '地主の利害の枝（仲介の取り分）を外す'),
 'mu3b': (SC + 'PolicyPreferences.cs', 'a == PolicyAxis.Bureaucracy || a == PolicyAxis.StateReligion', 'a == PolicyAxis.Bureaucracy', 'LordStakeD1bD2Tests', '国教を向きのある軸から外す'),
 'mu3c': (SC + 'PolicyPreferences.cs', 'if (trad) return -StatusScale * (0.5 + ReligionStake(w, e, increasing));', 'if (trad) return -1.0;', 'LordStakeD1bD2Tests', '地主の利害の枝（国教）を外す'),
 'mu4': (SC + 'Simulation.cs', 'DetMath.Pow(ratio, 1.0)', 'DetMath.Pow(ratio, 0.0)', 'RecipeCostTests', '動力の自己費用を生産性の比で割らない'),
 'mu5': (SC + 'EconomyStep.cs', 'self[id] = double.IsFinite(f) ? Math.Max(0.0, f) : 1.0;', 'self[id] = 1.0;', 'FoodLedgerTests', '凶作の不足を市場へ回さない'),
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
open(out, 'w', encoding='utf8').write(f'(1677) c201fc 突然変異の結果（木＝{commit}・scripts/instruments/c201fc/mut_fc.py）' + chr(10))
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
