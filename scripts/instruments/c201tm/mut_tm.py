# (1679) c201tm 突然変異（㉚）：使い捨ての木（git archive）に 1 か所ずつ変異を入れ、試験を回して赤と緑を書く（バイトで読み書き・隔離ビルド）。
# 使い方: python -I -X utf8 mut_fb.py <コミット> <作業フォルダ（D:/…）> <出力の表> [変異の名,...]
import sys, os, subprocess, shutil, re
commit, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
REPO = 'D:/PoB_work/wt_c201tm'
RN = 'PriceOfBread.Runner/'; SC = 'PriceOfBread.SimCore/'; TS = 'PriceOfBread.Tests/'
PARL = SC + 'Parliament.cs'
CR, LF = b'\r' + b'\n', b'\n'
M = {
 'u1': (RN + 'PlayFacts.cs', 'internal static double LeverTop(World w, string key) => key == nameof(NationPolicy.CoercionTarget) ? w.Coef.CoercionMax : 1.0;', 'internal static double LeverTop(World w, string key) => 1.0;', 'PlayHarnessTp1674Tests', '欄ごとの範囲を 0〜1 に戻す', 'PriceOfBread.Tests.Ui'),
 'u2': (RN + 'PlayFacts.cs', '? w.Coef.CoercionMax : 1.0;', '? 1.0 : 1.0;', 'PlayHarnessTp1674Tests', 'CoercionTarget の上の端を 1 にする', 'PriceOfBread.Tests.Ui'),
 'u3': (RN + 'PlayHarness.cs', 'aim = t.ColonyList.FirstOrDefault(c2 => c2.Name == a[2]);', 'aim = (w.SelfPower!.ColonyList.Concat(t.ColonyList)).FirstOrDefault(c2 => c2.Name == a[2]);', 'PlayHarnessTp1674Tests', 'T15 の狙い先を自国の植民地からも引く', 'PriceOfBread.Tests.Ui'),
 'u4': (RN + 'PlayFacts.cs', 'return $"平時の定員の器（経済の側）： {econ:N0} 人　人口の側の上限 {man:N0} 人";', 'return $"平時の定員の器（経済の側）： {econ:N0} 人　人口の側の上限 {man:N0} 人{(econ < man ? "　★器で止まっている" : "")}";', 'PlayHarnessTp1674Tests', 'T19 に器と上限の比べを戻す', 'PriceOfBread.Tests.Ui'),
 'mu3': (TS + 'InstrumentHookClosureTests.cs', 'n.World.GovAvgCouponPerYear = new RatePerYear(3.0);', '', 'InstrumentHookClosureTests', '滞納を出す係数（クーポン）を外す（単独・取り直し）', 'PriceOfBread.Tests'),
 'mu4': (SC + 'Instruments/InstrumentsArrears.cs', 'bool warm = w.WarmupFrozen;', 'bool warm = w.WarmupFrozen || !Wants("coupgate_s");', 'InstrumentHookClosureTests', 'arrears_s の中身が他の表の選択に依る', 'PriceOfBread.Tests'),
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
open(out, 'w', encoding='utf8').write(f'(1679) c201tm 突然変異の結果（木＝{commit}・scripts/instruments/c200fb/mut_fb.py）' + chr(10))
for name, (path, old, new, cls, what, proj) in M.items():
    if only and name not in only: continue
    tree = work + '/mt_' + name   # 木は変異ごとに別の名（前の変異の dotnet が木を掴んだままだと rmtree が落ちる）
    fresh()   # 変異ごとに木を作り直す（隔離ビルドの置き場は共有＝差分ビルド）
    edit(path, old, new)
    cmd = f'cd {tree} && dotnet test {proj} -c Release --artifacts-path {work}/mt_art_{proj} -nologo --filter "FullyQualifiedName~{cls}" 2>&1'
    lines = sh(cmd).stdout.decode('utf8', 'replace').splitlines()
    summ = [l.strip() for l in lines if re.search(r'(失敗!|成功!|Failed!|Passed!|error )', l)][:3]
    fails = [l.strip()[:200] for l in lines if re.match(r'\s*(失敗|Failed) PriceOfBread', l)][:8]
    with open(out, 'a', encoding='utf8') as f:   # 1 本ごとに追記（途中で落ちても残す）
        f.write(f'{name} {what}［{cls}］ ' + ' / '.join(summ) + chr(10))
        for l in fails: f.write('  ' + l + chr(10))
