# (1582) c179th 突然変異の台本：使い捨ての木 D:/PoB_work/c179th_mut（git worktree・--detach）で 1 本ずつ字を置き換え、試験を回して赤の名を書く。
# 使い方：python -I -X utf8 mut_th.py <木> <出力の tsv> [キー...]   各回の後に git checkout で戻す。
import subprocess, sys, os, re
tree, out = sys.argv[1], sys.argv[2]; only = set(sys.argv[3:])
ART = 'D:/PoB_work/c179th_art_mut'
F_BM = 'PriceOfBread.SimCore/BilateralMarket.cs'; F_DP = 'PriceOfBread.SimCore/Diplomacy.cs'
F_GV = 'PriceOfBread.SimCore/Government.cs'; F_CM = 'PriceOfBread.SimCore/CapitalMarket.cs'
ONE = 'unitA = Math.Min(lp, double.IsPositiveInfinity(secondDelA) ? lp : secondDelA);'
def rep(old, new):
    return lambda s: (s.replace(old, new) if s.count(old) == 1 else (_ for _ in ()).throw(Exception('一致が 1 本でない: ' + old)))
def move_proj(s):
    L = '        using var proj = new ProjectionStep(this);'
    i = s.index(L); j = s.index('\n', i) + 1
    line = s[i:j]; s = s[:i] + s[j:]
    k = s.index('        // 経済を持つ国は軍/GDP/財庫を毎月同期'); return s[:k] + line + s[k:]
CASES = [
 # key, 説明, ファイル, 変換, 狙いの試験（名の一部）, 回す試験の絞り
 ('mua', '外交の歩の ProjectionStep を外す', F_DP, rep('        using var proj = new ProjectionStep(this);', '        // using var proj (外した)'), 'T11_', 'ReuseCacheGuardTests'),
 ('mub', 'Government.Step の PrefShare を作らず null で渡す', F_GV, rep('var prefShare = new PrefShare();', 'PrefShare? prefShare = null;'), 'T12_', 'ReuseCacheGuardTests'),
 ('muc', 'CapitalMarket.Step の InvestorStage を外す', F_CM, rep('        using var stage = new InvestorStage(ws);', '        // using var stage (外した)'), 'T13_', 'ReuseCacheGuardTests'),
 ('mud', 'ProjectionStep を同期の前へ移す（μ12 の型）', F_DP, move_proj, 'T14_', 'ReuseCacheGuardTests|CollapsePeaceTests'),
 ('mue0', 'NameRanks の比べ手を CompareOrdinal から string.Compare（文化依存の既定）へ（InvariantGlobalization の木では同値になりうる）', F_BM, lambda s: s.replace('string.CompareOrdinal(names[x], names[y])', 'string.Compare(names[x], names[y])').replace('string.CompareOrdinal(names[idx[k]], names[idx[k - 1]])', 'string.Compare(names[idx[k]], names[idx[k - 1]])'), 'T15_', 'ReuseCacheGuardTests'),
 ('mue', 'NameRanks の比べ手を CompareOrdinal から大小を区別しない比べ（OrdinalIgnoreCase）へ', F_BM, lambda s: s.replace('string.CompareOrdinal(names[x], names[y])', 'string.Compare(names[x], names[y], StringComparison.OrdinalIgnoreCase)').replace('string.CompareOrdinal(names[idx[k]], names[idx[k - 1]])', 'string.Compare(names[idx[k]], names[idx[k - 1]], StringComparison.OrdinalIgnoreCase)'), 'T15_', 'ReuseCacheGuardTests'),
 ('muf0', '⑳b 元の mu2b の字（IsPositiveInfinity の枝を最良の着値へ・同値＝枝が死んでいる）', F_BM, rep(ONE, 'unitA = Math.Min(lp, double.IsPositiveInfinity(secondDelA) ? bestDelA : secondDelA);'), '覚えだけの行の単価は次善が無い', 'ClearingScopePriceTests'),
 ('muf', '⑳b 置き換えの字（生きた形・次善が無い＝MaxValue のまま）で単価を最良の着値へ', F_BM, rep(ONE, 'unitA = Math.Min(lp, secondDelA >= double.MaxValue ? bestDelA : secondDelA);'), '覚えだけの行の単価は次善が無い', 'ClearingScopePriceTests'),
 ('mug', '⑳b 単価の上限を 0.9×lp へ（既存の帯は通る・狭い幅だけ赤の予言）', F_BM, rep(ONE, 'unitA = Math.Min(0.9 * lp, double.IsPositiveInfinity(secondDelA) ? lp : secondDelA);'), '覚えだけの行の単価は次善が無い', 'ClearingScopePriceTests'),
]
def run(cmd, **k): return subprocess.run(cmd, cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace', **k)
rows = []
for key, what, f, fn, target, flt in CASES:
    if only and key not in only: continue
    p = os.path.join(tree, f); orig = open(p, 'rb').read(); s = orig.decode('utf-8')
    open(p, 'wb').write(fn(s).encode('utf-8'))
    b = run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART])
    ok = ' 0 エラー' in b.stdout or '0 エラー' in b.stdout
    if ok:
        t = run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '--no-build', '--filter', '|'.join('FullyQualifiedName~' + x for x in flt.split('|'))])
        red = sorted(set(re.findall(r'失敗 PriceOfBread\.Tests\.(\S+)', t.stdout)))
        tot = re.search(r'合計:\s*(\d+)', t.stdout)
    else: red = ['(ビルド失敗)']; tot = None
    open(p, 'wb').write(orig)
    hit = any(target in r for r in red)
    others = [r for r in red if target not in r]
    rows.append(f"{key}\t{what}\t{'狙いの試験が赤' if hit else '狙いの試験は緑'}\t他に赤={len(others)}\t{';'.join(red)}\t本数={tot.group(1) if tot else '?'}")
    open(out, 'w', encoding='utf-8').write("\n".join(rows) + "\n")
