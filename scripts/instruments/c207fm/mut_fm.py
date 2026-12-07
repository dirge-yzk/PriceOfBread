# (1702) c207fm 突然変異（㉚）：使い捨ての木（git archive）に 1 か所ずつ変異を入れ、試験を回して赤と緑を書く（バイトで読み書き・隔離ビルド）。
# 使い方: python -I -X utf8 mut_fm.py <コミット> <作業フォルダ（D:/…）> <出力の表> [変異の名,...]
import sys, os, subprocess, shutil, re
commit, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
REPO = 'D:/PoB_work/wt_c207fm'
SC = 'PriceOfBread.SimCore/'; TS = 'PriceOfBread.Tests/'
PARL = SC + 'Parliament.cs'
CR, LF = b'\r' + b'\n', b'\n'
M = {
 'M1': (SC + 'Transport.cs', 'foreach (var r in w.Regions) r.RailTrack = System.Math.Max(0, r.RailTrack * (1 - c.TransportDecay));', 'var RailByRegion = 1; foreach (var r in w.Regions) r.RailTrack = System.Math.Max(0, r.RailTrack * (1 - c.TransportDecay));', 'RetiredNameRosterTests', '名を書き戻す'),
 'M2a': (TS + 'TreatyPortHomeOnlyTests.cs', 'Assert.Equal(0.0, Politics.ForeignPortShare(w), 15);', 'Assert.Equal(0.1, Politics.ForeignPortShare(w), 15);', 'TreatyPortHomeOnlyTests', '移した番人の主張の行を壊す（条約港の目減り）'),
 'M2b': (TS + 'SummonByInterestShareTests.cs', 'Assert.True(System.Math.Abs(w.ParliamentControl - 0.204) <= 1e-12', 'Assert.True(System.Math.Abs(w.ParliamentControl - 0.205) <= 1e-12', 'SummonByInterestShareTests', '移した番人の主張の行を壊す（召集の項）'),
 'M3a': (SC + 'CrownParliament.cs', 'double t = PowerShares.DebtGrip(w);', 'double t = 1.0;', 'SummonByInterestShareTests', '召集の目標を DebtGrip から 1.0 へ'),
 'M3b': (SC + 'Transport.cs', 'foreach (var r in w.Regions) r.RailTrack *= 1.0 - wear;', '', 'RailByRegionTests', '州の線路の戦災の摩耗を外す（M3b は初回に緑＝穴・戦災の摩耗の番人 RailByRegionTests を足して赤を確かめた）'),
 'M3c': (SC + 'Politics.cs', '            if (r.Tier == RegionTier.Colonial) continue;   // 植民地格の港を本国の関税の母集合に入れない\n', '', 'TreatyPortHomeOnlyTests|FullyQualifiedName~RuleSharesFormTests', '植民地格の港を数える'),
 'M3d': (SC + 'Discovery.cs', 'if (!freeUse[tmp[i]] && downOf[tmp[i]] is { } ds)', 'if (false && !freeUse[tmp[i]] && downOf[tmp[i]] is { } ds)', 'DiscoveryScoreTests', '下流の運び手を外す'),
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
open(out, 'w', encoding='utf8').write(f'(1702) c207fm 突然変異の結果（木＝{commit}・scripts/instruments/c207fm/mut_fm.py）' + chr(10))
for name, (path, old, new, cls, what) in M.items():
    if only and name not in only: continue
    fresh()   # 変異ごとに木を作り直す（隔離ビルドの置き場は共有＝差分ビルド）
    if name == 'M1b':
        edit(SC + 'Formations.cs', 'if (Qualifies(d, p, r, c)) continue;', 'var UnificationSkipFormed = 1; if (Qualifies(d, p, r, c)) continue;')
        edit(TS + 'RetiredNameRosterTests.cs', '|UnificationSkipFormed|', '|')
    else:
        edit(path, old, new)
    cmd = f'cd {tree} && dotnet test PriceOfBread.Tests -c Release --artifacts-path {work}/mt_art -nologo --filter "FullyQualifiedName~{cls}" 2>&1'
    lines = sh(cmd).stdout.decode('utf8', 'replace').splitlines()
    summ = [l.strip() for l in lines if re.search(r'(失敗!|成功!|Failed!|Passed!|error )', l)][:3]
    fails = [l.strip()[:200] for l in lines if re.match(r'\s*(失敗|Failed) PriceOfBread', l)][:8]
    with open(out, 'a', encoding='utf8') as f:   # 1 本ごとに追記（途中で落ちても残す）
        f.write(f'{name} {what}［{cls}］ ' + ' / '.join(summ) + chr(10))
        for l in fails: f.write('  ' + l + chr(10))
