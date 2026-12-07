# (1694) c205fl 突然変異（㉚）：使い捨ての木（git archive）に 1 か所ずつ変異を入れ、試験を回して赤と緑を書く（バイトで読み書き・隔離ビルド）。
# 使い方: python -I -X utf8 mut_fl.py <コミット> <作業フォルダ（D:/…）> <出力の表> [変異の名,...]
import sys, os, subprocess, shutil, re
commit, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
REPO = 'D:/PoB_work/wt_c205fl'
SC = 'PriceOfBread.SimCore/'; TS = 'PriceOfBread.Tests/'
CR, LF = b'\r' + b'\n', b'\n'
NL = chr(10)
M = {
 'mu1': (SC + 'Territory.cs', '        RegionTier top = RegionTier.Colonial;' + NL, '        RegionTier top = RegionTier.Colonial; var NextCapitalCoreFirst = 1;' + NL, 'RetiredNameRosterTests', '名を 1 つ SimCore へ書き戻す'),
 'mu2': (TS + 'NextCapitalHomeFirstTests.cs', 'Assert.Same(c, fr.Regions[0]); Assert.Equal(0, c.Id); Assert.Single(fr.Regions, r => r.Id == 0);' + NL + '        Assert.NotSame(b, fr.Regions[0]);', 'Assert.Same(b, fr.Regions[0]); Assert.Equal(0, c.Id); Assert.Single(fr.Regions, r => r.Id == 0);' + NL + '        Assert.NotSame(b, fr.Regions[0]);', 'NextCapitalHomeFirstTests', '移した番人 T1 の主張の行を壊す（期待を C から B へ）'),
 'mu3a': (SC + 'Territory.cs', '            if (q.Tier != top) continue;' + NL, '', 'NextCapitalHomeFirstTests', 'Territory.NextCapital の格の順を外す'),
 'mu3b': (SC + 'Diplomacy.cs', '            if (r.Tier == RegionTier.Colonial) continue;   // 植民地格', '            if (false) continue;   // 植民地格', 'ColonyLabelsFromDataTests', 'Diplomacy.MajorityCultureReligion が植民地格を数える'),
 'mu3c': (SC + 'BilateralMarket.cs', 'Discovery.CarriersByRow(ws, true)', 'Discovery.CarriersByRow(ws, false)', 'DiscoveryScoreTests|FullyQualifiedName~DiscoveryContactMechanismTests', 'BilateralMarket の運び手の表の下流を外す'),
 'mu3d': (SC + 'Diplomacy.cs', '        if (ct.Count == 0 || rt.Count == 0)' + NL, '        if (false)' + NL, 'MajorityLabelTierOrderTests', 'Diplomacy の格の順（植民地格で補う）を外す'),
 'mu3e': (SC + 'Simulation.cs', 'Culture = Places.CultureOf(col.Name) ?? "",', 'Culture = w.Region.Culture,', 'ColonyLabelsFromDataTests', '昇格した州の文化の札を首都の写しへ戻す'),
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
open(out, 'w', encoding='utf8').write(f'(1673) c200fb 突然変異の結果（木＝{commit}・scripts/instruments/c200fb/mut_fb.py）' + chr(10))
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
