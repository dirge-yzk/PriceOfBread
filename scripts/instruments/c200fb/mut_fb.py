# (1673) c200fb 突然変異（㉚）：使い捨ての木（git archive）に 1 か所ずつ変異を入れ、試験を回して赤と緑を書く（バイトで読み書き・隔離ビルド）。
# 使い方: python -I -X utf8 mut_fb.py <コミット> <作業フォルダ（D:/…）> <出力の表> [変異の名,...]
import sys, os, subprocess, shutil, re
commit, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
REPO = 'D:/PoB_work/wt_c200fb'
SC = 'PriceOfBread.SimCore/'; TS = 'PriceOfBread.Tests/'
PARL = SC + 'Parliament.cs'
CR, LF = b'\r' + b'\n', b'\n'
M = {
 'M1': (SC + 'Formations.cs', 'if (Qualifies(d, p, r, c)) continue;', 'var UnificationSkipFormed = 1; if (Qualifies(d, p, r, c)) continue;', 'RetiredNameRosterTests', '名を書き戻す'),
 'M1b': (None, None, None, 'RetiredNameRosterTests', '名簿の行から UnificationSkipFormed を抜いて書き戻す（予言＝緑）'),
 'M2': (SC + 'Diplomacy.cs', 'if (suzerain.Nation is not null)', 'if (false)', 'DependencyCycleTests', '輪を切る枝を消す'),
 'M3': (PARL, '            w.PartySeats[0] = 0; w.PartySeats[1] = 0; w.PartySeats[2] = 0;\n', '            SnapshotSeats(w);\n', 'NonElectiveSeatsTests', '非選挙の議席を空にしない'),
 'M4': (SC + 'Formations.cs', ': (c.WarExitFromCapacity > 0 ? p.Nation is { } pcw && pcw.InCivilWar : p.WarExhaustion > c.WarWearyThreshold) ? UnificationBlock.Weary', ': false ? UnificationBlock.Weary', 'NationalismUnificationTests', '厭戦の塞ぎを外す'),
 'M5': (SC + 'Formations.cs', 'if (FormedElsewhere(d, p, r)) continue;', 'if (false && FormedElsewhere(d, p, r)) continue;', 'UnificationSkipFormedTests', '成立済みの規則を候補から外さない'),
 'M6': (SC + 'Discovery.cs', 's = FasStrength(crisis, popMil, decline); }', 's = crisis * popMil; }', 'IdeaNeedBoardTests', 'ファシズムの落ち込みを掛けない'),
 'M7': (SC + 'Discovery.cs', 'if (x[g] >= 0 && nat[g] >= 0) s0[g] = nat[g] + a0 * (x[g] - nat[g]);', 'if (false && x[g] >= 0 && nat[g] >= 0) s0[g] = nat[g] + a0 * (x[g] - nat[g]);', 'DiscoveryScoreTests', '値段の始めを自然価格にしない'),
 'M8': (PARL, 'if (seatsEmpty && HasIdeology(w)', 'if (seatsEmpty && w.QuartersSinceElection >= 1', 'ParliamentSeatsWithoutGapTests', '開院の条件を旧へ'),
 'M9': (SC + 'MultiNationSim.cs', 'if (Ideologies.BuildCultureSplit(ws)) splitWorlds = ws;', 'if (false && Ideologies.BuildCultureSplit(ws)) splitWorlds = ws;', 'NationalismUnificationTests', '文化の分断の表を作らない'),
 'mu2': (SC + 'Instruments/InstrumentsArrears.cs', 'if (!On || !Tg.Arrears) return;', 'if (!On) return;', 'InstrumentHookClosureTests', '入口の閉じを外す'),
 'mu3': (TS + 'InstrumentHookClosureTests.cs', 'n.World.GovAvgCouponPerYear = new RatePerYear(3.0);', '', 'InstrumentHookClosureTests', '滞納を出す係数（クーポン）を外す'),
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
