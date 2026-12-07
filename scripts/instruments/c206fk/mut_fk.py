# (1699) c206fk 突然変異（㉚）：c200fb/mut_fb.py の形（使い捨ての木に 1 か所ずつ変異を入れ、名指した試験だけを回して赤と緑を書く）。
# 使い方: python -I -X utf8 mut_fk.py <コミット> <作業フォルダ（D:/…）> <出力の表> [変異の名,...]
import sys, os, subprocess, shutil, re
commit, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
REPO = 'D:/PoB_work/wt_c206fk'
SC = 'PriceOfBread.SimCore/'; TS = 'PriceOfBread.Tests/'
CR, LF = b'\r' + b'\n', b'\n'
DIP = SC + 'Diplomacy.cs'
M = {
 'mu1': (DIP, 'double reach = PoliticalQuantities.Clamp01(winPush', 'var CollapseReachPushShare = 1; double reach = PoliticalQuantities.Clamp01(winPush', 'RetiredNameRosterTests', 'μ1 名を 1 つ SimCore へ書き戻す'),
 'mu2': (TS + 'VassalAcceptByForceTests.cs', 'Assert.Same(P(sim, "フランス"), sim.Diplomacy.Suzerain(P(sim, "スペイン")));', 'Assert.Null(sim.Diplomacy.Suzerain(P(sim, "スペイン")));', 'VassalAcceptByForceTests', 'μ2 移した番人の主張の行を壊す（兵の弱い敗者は属国になる→ならない）'),
 'mu3a': (DIP, 'double reach = PoliticalQuantities.Clamp01(winPush / (winPush + losePush + 1e-12));', 'double reach = PoliticalQuantities.Clamp01(2.0 * winPush / (winPush + losePush + 1e-12));', 'CollapseReachTests', 'μ3 崩壊の講和の届きを旧の式（2 倍）へ'),
 'mu3b': (SC + 'MultiNationSim.cs', 'double T = Math.Max(0, pw.Treasury.Value) * (sMoved > 0 && sParent > 0 ? sMoved / sParent : 0);', 'double T = Math.Max(0, pw.Treasury.Value) * (parentPop > 1e-9 ? P / parentPop : 0);', 'SecessionTreasuryShareTests', 'μ3 分離の国庫の分与を人口の比へ'),
 'mu3c': (DIP, '=> ColonizeForce(winner, target, c) >= SubmitLine(target, c);', '=> true;', 'VassalAcceptByForceTests', 'μ3 力による属国の受け入れを常に真へ'),
 'mu3d': (DIP, 'var headCrown = _crownAtPeaceHead is not null && _crownAtPeaceHead.TryGetValue(dw, out var hc) ? hc : dw.Crown;', 'var headCrown = dw.Crown;', 'ImposeCrownFromLoserTests', 'μ3 押し付けの王冠を段の頭でなく今の王冠から'),
 'mu3e': (DIP, '                cpLoser = aLoses ? war.A : war.B;', '                cpLoser = null;', 'CollapsePeaceTests', 'μ3 崩壊の講和の負け手の記帳を外す'),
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
open(out, 'w', encoding='utf8').write(f'(1699) c206fk 突然変異の結果（木＝{commit}・scripts/instruments/c206fk/mut_fk.py）' + chr(10))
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
