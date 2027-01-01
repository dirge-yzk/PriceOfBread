# (2430) c388sho 突然変異：使い捨ての写しで 1 つずつ変え、事前登録 m2430 [5] の試験のクラスだけを回す。
# 使い方：python -I -X utf8 mut_sho.py <写しの木> <出力> [番…]。写しの木はこの台本が毎回元へ戻す。
import sys, subprocess, re, os, datetime
root, out = sys.argv[1], sys.argv[2]; only = sys.argv[3:]
E = 'PriceOfBread.SimCore/EconomyStep.cs'; S = 'PriceOfBread.Display/ProblemScan.cs'; T = 'PriceOfBread.Display/MarketTables.cs'
ONE = 'ShortOf(0, coreDemand + effDemand[gi], available)'
TWO = 'ShortOf(m.LastShortage, m.LastDemand, scratch.F2Avail1[gi])'
FN = '=> Math.Max(before, ordered - available);'
DEM = 'm.LastDemand = p2 ? m.LastDemand + totalDemand : totalDemand;'
RATIO = 'double miss = l.Shortage / (l.Sold + l.Shortage);'
GATE = '|| shortage[g] > eps)) continue;'
OLD1 = 'Math.Max(0, totalDemand - available)'; OLD2 = 'Math.Max(0, m.LastDemand - scratch.F2Avail1[gi])'
M = [
 ('0', '対照（何も変えない）', [], ''),
 ('m0', '着手前の式へ戻す（何もしない実装）', [(E, ONE, OLD1), (E, TWO, OLD2)], 'S1 S2 S4 R C'),
 ('m1', '1 回目を totalDemand へ戻す', [(E, ONE, 'ShortOf(0, totalDemand, available)')], 'S1 S2 S4 R C'),
 ('m2', '2 回目を足し算にする', [(E, TWO, '(m.LastShortage + ' + OLD2 + ')')], 'S2 S7'),
 ('m3', '2 回目を今の式だけにする', [(E, TWO, OLD2)], 'S1 S2 S4 R C'),
 ('m4', '需要の欄にも 1 回目に届かない分を足す', [(E, DEM, 'm.LastDemand = p2 ? m.LastDemand + totalDemand : food ? coreDemand + effDemand[gi] : totalDemand;')], 'S1 S2 S4'),
 ('m5', '食でない財の式から効率化の注文を落とす', [(E, ONE, 'ShortOf(0, food ? coreDemand + effDemand[gi] : coreDemand, available)')], 'S9'),
 ('m6', 'ShortOf から max を外す（後の値だけ）', [(E, FN, '=> ordered - available;')], 'S1 S2 S6'),
 ('m7', 'ShortOf が前の量だけを返す', [(E, FN, '=> before;')], 'S1 S2 S3 S4 S7 R C'),
 ('m8', '画面の不足率を 不足÷需要の欄 へ戻す', [(S, RATIO, 'if (!(l.Demand > 0)) continue; double miss = Math.Min(1.0, l.Shortage / l.Demand);')], 'D1 D2'),
 ('m9', '値段の表の行の条件を戻す', [(T, GATE, ')) continue;')], 'D2'),
]
F = 'FullyQualifiedName~FoodFirstOrderShortageTests'
log = open(out, 'a', encoding='utf-8', newline='\n')
def tag(x):
    r = re.search(r'name: "([SD]\d)', x)
    return r.group(1) if r else re.sub(r'_.*', '', x.split('.')[-1] if '(' not in x else x.split('(')[0].split('.')[-1])
for no, name, ed, want in M:
    if only and no not in only: continue
    keep = {}
    for f, a, b in ed:
        p = os.path.join(root, f); s = keep.setdefault(p, open(p, 'rb').read()) if p not in keep else open(p, 'rb').read()
        assert s.count(a.encode()) == 1, (no, s.count(a.encode()), a)
        open(p, 'wb').write(s.replace(a.encode(), b.encode()))
    try:
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--nologo', '--filter', F, '--logger', 'console;verbosity=normal'], cwd=root, capture_output=True)
        t = (r.stdout + r.stderr).decode('utf-8', 'replace')
        red = sorted({tag(x) for x in re.findall(r'^\s*(?:失敗|Failed) PriceOfBread\.Tests\.(.+?)(?: \[.*)?$', t, re.M)})
        green = len(set(re.findall(r'^\s*(?:成功|Passed) PriceOfBread\.Tests\.(.+?)(?: \[.*)?$', t, re.M)))
        miss = [w for w in want.split() if w not in red]; extra = [x for x in red if x not in want.split()]
        err = ' ビルドの誤り' if 'error CS' in t else ''
        log.write(f'| {no} | {name} | 予定 {want or "全部緑"} | 赤 {"・".join(red) or "なし"}・緑 {green} 本{err} | {"予定の赤が欠けた " + "・".join(miss) if miss else "対照" if no == "0" else "当たり"}{"（予定の外の赤 " + "・".join(extra) + "）" if extra else ""} |\n'); log.flush()
    finally:
        for p, s in keep.items(): open(p, 'wb').write(s)
log.write('終わり ' + datetime.datetime.now().isoformat(timespec='seconds') + '\n'); log.close()
