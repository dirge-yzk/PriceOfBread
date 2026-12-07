# (1686) c203fh 突然変異（㉚）：使い捨ての木（git archive）に 1 か所ずつ変異を入れ、試験を回して赤と緑を書く（バイトで読み書き・隔離ビルド・取り出した字の更新時刻を今へそろえる）。
# 使い方: python -I -X utf8 mut_fh.py <コミット> <作業フォルダ（D:/…）> <出力の表> [変異の名,...]
import sys, os, subprocess, shutil, re, time
commit, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
REPO = 'D:/PoB_work/wt_c203fh'
SC = 'PriceOfBread.SimCore/'; TS = 'PriceOfBread.Tests/'
CR, LF = b'\r' + b'\n', b'\n'
M = {
 'mu1': ([(SC + 'Territory.cs', 'dv[i] = MoveValue(r, opp[i]);', 'var DestFoodSymmetric = 1; dv[i] = MoveValue(r, opp[i]);')], 'RetiredNameRosterTests', '名を 1 つ SimCore へ書き戻す（予言＝赤）'),
 'mu2a': ([(TS + 'HungerFlightTests.cs', 'double formula = Territory.Opportunity(src, c) * Territory.Holding(src, c) * src.FoodFill;', 'double formula = Territory.Opportunity(src, c) * Territory.Holding(src, c);')], 'HungerFlightTests', '移した番人の期待の式から食の充足を外す（予言＝赤）'),
 'mu2b': ([(TS + 'FactionFloorRegionTests.cs', 'new HashSet<(int, int, int)> { (a.Id, 2, Lib) }, made', 'new HashSet<(int, int, int)> { (a.Id, 1, Lib) }, made')], 'FactionFloorRegionTests', '移した番人の足切りの期待の組を替える（予言＝赤）'),
 'mu2c': ([(TS + 'CapSkipSellerPotentialTests.cs', 'Assert.Equal(1.0, r1[7] / unmetB0, 9);', 'Assert.Equal(1.0, r1[7] / (unmetB0 * 1.5), 9);')], 'CapSkipSellerPotentialTests', '移した前提（引く前の未充足）の期待を 1.5 倍にする（予言＝赤）'),
 'mu3a': ([(SC + 'Territory.cs', 'opportunity * Holding(r, c) * r.FoodFill;', 'opportunity * Holding(r, c);')], 'HungerFlightTests', 'StayValue の食の充足の掛けを外す（予言＝赤）'),
 'mu3b': ([(SC + 'BilateralMarket.cs', 'potNew[sn] += addW; skipQ += qS; }', 'potNew[sn] += addW; }')], 'CapSkipSellerPotentialTests', '飛ばした売り手へ足した量を行の残りから引かない（予言＝赤）'),
 'mu3c': ([(SC + 'FactionSnapshot.cs', 'internal static double Floor(double regionPop) => MinSizeFraction * regionPop;', 'internal static double Floor(double regionPop) => MinSizeFraction * regionPop * 0.0;')], 'FactionFloorRegionTests', '勢力の足切りを 0 にする（予言＝赤）'),
 'mu3d': ([(SC + 'Politics.cs', 'double heads = f.FightHeads;', 'double heads = f.Size;')], 'FactionFloorRegionTests', '勢力の強さの頭数を Size へ戻す（予言＝赤）'),
 'mu3e': ([(SC + 'PopDecision.cs', 'if (g < 0) flow = coef.Mobility * g * urban.Size;', '')], 'FamineGateReturnsRuralTests', '飢えの門で都市から農村へ戻す枝を外す（予言＝赤）'),
 'mu3f': ([(SC + 'InternationalMarket.cs', 'm.LastSold += buy;   // 国家の購入', 'm.LastExport += buy;   // 国家の購入')], 'StateProcureLedgerTests', '国家の購入を輸出に積む（予言＝赤）'),
 'mu3g': ([(SC + 'PolicyPreferences.cs', 'bool back = !increasing;', 'bool back = false;')], 'LawPreferenceDirectionTests', '後退の好みを 1 段下から読まない（予言＝赤）'),
 'mu3h': ([(SC + 'MultiNationSim.cs', 'double ov = Territory.MoveValue(r, o);', 'double ov = o;')], 'DestFoodSymmetryTests', '越境の行き先の値打ちから食の充足を外す（予言＝赤）'),
}
tree = work + '/mt'
def sh(cmd): return subprocess.run(cmd, shell=True, capture_output=True)
def fresh():
    if os.path.exists(tree): shutil.rmtree(tree)
    os.makedirs(tree)
    r = sh(f'git -C {REPO} archive {commit} | tar -x -C {tree}')
    assert r.returncode == 0, r.stderr
    now = time.time()
    for dp, dn, fn in os.walk(tree):
        for x in fn: os.utime(os.path.join(dp, x), (now, now))
def edit(path, old, new):
    p = f'{tree}/{path}'; d = open(p, 'rb').read(); crlf = CR in d
    o = old.encode('utf8'); n = new.encode('utf8')
    if crlf: o = o.replace(LF, CR); n = n.replace(LF, CR)
    assert d.count(o) == 1, (path, d.count(o), old[:50]); open(p, 'wb').write(d.replace(o, n))
open(out, 'w', encoding='utf8').write(f'(1686) c203fh 突然変異の結果（木＝{commit}・scripts/instruments/c203fh/mut_fh.py）' + chr(10))
for name, (edits, cls, what) in M.items():
    if only and name not in only: continue
    fresh()
    for (path, old, new) in edits: edit(path, old, new)
    cmd = f'cd {tree} && dotnet test PriceOfBread.Tests -c Release --artifacts-path {work}/mt_art -nologo --filter "FullyQualifiedName~{cls}" 2>&1'
    lines = sh(cmd).stdout.decode('utf8', 'replace').splitlines()
    summ = [l.strip() for l in lines if re.search(r'(失敗!|成功!|Failed!|Passed!|error )', l)][:3]
    fails = [l.strip()[:200] for l in lines if re.match(r'\s*(失敗|Failed) PriceOfBread', l)][:8]
    with open(out, 'a', encoding='utf8') as f:
        f.write(f'{name} {what}［{cls}］ ' + ' / '.join(summ) + chr(10))
        for l in fails: f.write('  ' + l + chr(10))
