# fx/waterprice の突然変異（登録 measurements/fx_waterprice_20270102_prereg.txt の [3]）：1 件ずつ当て、赤のはずの組だけを回して、必ず元のバイトへ戻す
#   python -I -X utf8 mut_waterprice.py <この枝の木> <出力の置き場> <all か 番の並び 例 n0,m1> ／ check＝宛て先の字が 1 か所ずつ在るかだけを見る
# 空きメモリが 8GB を割ったら〈未実行〉と書いて次へ。終了：0＝全部予定どおり・1＝違い・2＝台本の誤りか未実行
import os, re, subprocess, sys
W, OUT, pick = sys.argv[1:4]
S = 'PriceOfBread.SimCore/'; K, J, E, F, Q = S + 'Catalog.cs', S + 'goods.json', S + 'EconomyStep.cs', S + 'MarketFlow.cs', S + 'Simulation.cs'
n = lambda *c: '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + x for x in c)
SB = n('SewerBureauInputsTests.'); WP = n('WaterPriceTests.'); WO = n('WaterOrderTests.'); JSON = 'FullyQualifiedName~埋め込みgoodsJson'
ROW = ('[I(CementId,0.4), I(IronId,0.25)], NonTradeable', '[I(CementId,0.4), I(SteelId,0.2)], NonTradeable')
JROW = ('"goodId": 27,\r\n        "qtyPerOutput": 0.25', '"goodId": 28,\r\n        "qtyPerOutput": 0.2')   # goods.json は上下水道の行の中だけを替える
FIND, STOP, PLAN = 'region.Producers.Find(EconomyStep.MakesToOrder);', 'if (p < stop != p1 < stop) return stop;', 'Math.Max(target, output));'
M = [('n0', '壊さない（対照・全部の組）', [], '|'.join((SB, JSON, WP, WO)), ''),
 ('m1', '水に賃金の帯を戻す', [(F, 'else if (toOrder is not null && toOrder.GoodId == gi)', 'else if (toOrder is not null && toOrder.GoodId == -gi)')], WP, 'P1_'),
 ('m2', '止まり所で止めない', [(F, STOP, '')], WP, 'P1_ P3_'),
 ('m3', '計画から材料の届きを外す', [(E, 'double target = s.Capacity * s.LastInputFill * profitFactor;', 'double target = s.Capacity * profitFactor;')], WP + '|' + WO, 'P2_ W4b_'),
 ('m4', '物価の更新を計画の前へ', [(Q, 'if (Calendar.IsMonthEndDay(_dayInQuarter)) { long tMs', 'World.UpdatePriceLevel(World.Coef); if (Calendar.IsMonthEndDay(_dayInQuarter)) { long tMs')], WP, 'P5_'),
 ('m4b', '値段の歩に国を渡さない（費用の側の物価を 1 と読む）', [(Q, 'hPrice, cost, World.MinimumWage, World);', 'hPrice, cost, World.MinimumWage);')], WP, 'P5_'),
 ('m5', '全ての役務へ広げる', [(F, FIND, 'region.Producers.Find(q => Catalog.Goods[q.GoodId].Tier == GoodTier.Service && !Catalog.IsLaborGood(q.GoodId));')], WP, '両側_ほかの役務'),
 ('m7', '財布の min を外す', [(E, 'double afford = est > Eps ? Math.Min(1.0, budget / est) : 0.0;', 'double afford = 1.0;')], WP, 'P4_'),
 ('m8', '能力 0 の月の休みを外す', [(F, 'if (toOrder.Capacity > 0)', 'if (gi >= 0)')], WP, 'P8_'),
 ('m9', '値段の歩に材料の届きを掛ける', [(F, 'double capacity = maker.Capacity;', 'double capacity = maker.Capacity * maker.LastInputFill;')], WP, 'P9_'),
 ('w1', '前の線：計画の行を外す', [(E, 'if (MakesToOrder(s)) output = Math.Min(region.Markets[s.GoodId].LastDemand, ' + PLAN, '')], WO, 'W3c_ W4_ W4c_'),
 ('w2', '前の線：上がりも月 15% ずつにする', [(E, PLAN, 'output);')], WO, 'W3c_ W4_ W4c_'),
 ('w3', '前の線：先月の注文でなく先月に作った量を読む', [(E, 'output = Math.Min(region.Markets[s.GoodId].LastDemand, ' + PLAN, 'output = Math.Min(region.Markets[s.GoodId].LastProduced, ' + PLAN)], WO, 'W4_ W4c_'),
 ('m6', '鉄を鋼へ戻す（2 か所とも）', [(K, *ROW), (J, *JROW)], SB, 'T2_'),
 ('m6a', '鉄を鋼へ戻す（Catalog.cs だけ）', [(K, *ROW)], SB + '|' + JSON, '埋め込みgoodsJson'),
 ('m6b', '鉄を鋼へ戻す（goods.json だけ）', [(J, *JROW)], SB + '|' + JSON, 'T2_ 埋め込みgoodsJson')]
def read(f): return open(f'{W}/{f}', 'rb').read()
def cut(f, t):   # 置き換える範囲：goods.json は上下水道の行の中だけ
    if f != J: return 0, len(t)
    i = t.index('"name": "上下水道"'); return i, t.index('"name"', i + 8)
def hit(f, a): t = read(f).decode('utf-8'); i, j = cut(f, t); return t[i:j].count(a)
bad = [f'{k}：{a[:60]!r} が {hit(f, a)} か所' for k, _, ed, _, _ in M for f, a, _ in ed if hit(f, a) != 1]
if bad: print('台本の誤り', *bad, sep='\n'); sys.exit(2)
if pick == 'check': print(f'壊し {sum(bool(m[2]) for m in M)} 件・宛て先は全て 1 つ'); sys.exit(0)
free = lambda: int(re.search(r'MemAvailable:\s*(\d+)', open('/proc/meminfo').read())[1]) / 2**20 if os.path.exists('/proc/meminfo') else float(subprocess.run(['powershell', '-NoProfile', '-Command', '(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB'], capture_output=True, text=True).stdout)
ok_all = True; skipped = False; env = {**os.environ, 'DOTNET_CLI_UI_LANGUAGE': 'en'}
for k, name, ed, flt, want in M:
    if pick != 'all' and k not in pick.split(','): continue
    if (g := free()) < 8: print(k, name, f'未実行（空きメモリ {g:.1f}GB）', sep='\t', flush=True); skipped = True; continue
    keep = {f: read(f) for f, _, _ in ed}
    try:
        for f, a, b in ed: t = read(f).decode('utf-8'); i, j = cut(f, t); open(f'{W}/{f}', 'wb').write((t[:i] + t[i:j].replace(a, b) + t[j:]).encode('utf-8'))
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--nologo', '--disable-build-servers', '-m:2', '--filter', flt], cwd=W, capture_output=True, env=env)
    finally:
        for f, b in keep.items(): open(f'{W}/{f}', 'wb').write(b)
    s = (r.stdout + r.stderr).decode('utf-8', 'replace'); open(f'{OUT}/mut_{k}.log', 'w', encoding='utf-8', newline='\n').write(s)
    red = sorted({m[1] for l in s.splitlines() if (m := re.match(r'\s*Failed PriceOfBread\.Tests\.\w+\.([^\s(]+)', l))}); tot = re.search(r'Total:\s*(\d+)', s); err = sorted(set(re.findall(r'error CS[^\[]*', s)))[:2]
    good = bool(tot) and not err and (all(any(x.startswith(w) for x in red) for w in want.split()) if want else not red and r.returncode == 0); ok_all &= good
    print(k, name, '予定 ' + (want or '緑'), f'試験 {tot[1] if tot else 0}', '赤 ' + ('・'.join(x[:22] for x in red) or '無し'), '予定どおり' if good else '★違う', *err, sep='\t', flush=True)
sys.exit(2 if skipped else 0 if ok_all else 1)
