# fx/waterorder の突然変異（事前登録 measurements/fx_waterorder_20270101_prereg.txt の [3]）：使い捨ての木で 1 件ずつ当て、赤のはずの組だけを回して戻す
#   python -I -X utf8 mut_waterorder.py <使い捨ての木（この枝の写し）> <出力の置き場> <all か 番の並び 例 n0,m1> ／ check＝宛て先の字が 1 か所ずつ在るかだけを見る
# 空きメモリが 8GB を割ったら、そこから先は〈未実行〉と書いて止める。終了：0＝全部予定どおり・1＝違い・2＝台本の誤りか未実行
import os, re, subprocess, sys
W, OUT, pick = sys.argv[1:4]
S = 'PriceOfBread.SimCore/'; E, K, J, B, I = S + 'EconomyStep.cs', S + 'Catalog.cs', S + 'goods.json', S + 'Instruments/InstrumentsBuyShadow.cs', S + 'Instruments/InstrumentsEpi.cs'
LINE = 'if (MakesToOrder(s)) output = Math.Min(region.Markets[s.GoodId].LastDemand, Math.Max(target, output));'
WANT = '=> MakesToOrder(s) ? Math.Min(s.Capacity * profitFactor, region.Markets[s.GoodId].LastDemand) : s.Capacity * profitFactor;'
WHO = '=> s.BuysLabor && s.GoodId >= 0 && s.GoodId < Catalog.Goods.Length && Catalog.Goods[s.GoodId].Tier == GoodTier.Service && !Catalog.IsLaborGood(s.GoodId);'
COPY = 'if (s.BuysLabor && Catalog.Goods[s.GoodId].Tier == GoodTier.Service && s.GoodId is not (Catalog.LaborId or Catalog.FarmLaborId or Catalog.AdvLaborId)) o = '
n = lambda *c: '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + x for x in c)
WO = n('WaterOrderTests.'); DUR = n('GoodDurabilityTests.'); JSON = 'FullyQualifiedName~埋め込みgoodsJson'; CP = n('BuyShadowInstrumentTests.T1_P_hat_', 'TradeT1Tests.M1_')
M = [('n0', '壊さない（対照・全部の組）', [], '|'.join((WO, DUR, JSON, CP)), ''),
 ('m1', '計画の行を外す', [(E, LINE, '')], WO, 'W1_ W3_ W7_'),
 ('m2', '再開の注文の元を能力×採算へ戻す', [(E, WANT, '=> s.Capacity * profitFactor;')], WO, 'W2_ W5_'),
 ('m3', '上がりも月 15% ずつにする', [(E, LINE, LINE.replace('Math.Max(target, output)', 'output'))], WO, 'W3_ W4_'),
 ('m4', '先月の注文でなく先月に作った量を読む', [(E, LINE, LINE.replace('LastDemand', 'LastProduced'))], WO, 'W2_ W4_ W4b_'),
 ('m5', 'goods.json の傷みだけを .005 へ戻す', None, '|'.join((WO, DUR, JSON)), 'W5_ 埋め込みgoodsJson'),
 ('m6', 'Catalog.cs の傷みだけを .005 へ戻す', [(K, 'I(SteelId,0.2)], NonTradeable: true, WearRatePerMonth: 1.0)', 'I(SteelId,0.2)], NonTradeable: true, WearRatePerMonth: 0.005)')], '|'.join((WO, DUR, JSON)), '埋め込みgoodsJson'),
 ('m7', '人を雇わない役務にも掛ける', [(E, WHO, WHO.replace('s.BuysLabor && ', ''))], WO, 'W6_'),
 ('m8', '役務でない作り手（発電所・工場）にも掛ける', [(E, WHO, WHO.replace(' && Catalog.Goods[s.GoodId].Tier == GoodTier.Service', ''))], WO, 'W6_'),
 ('m9', '下がりも待たない', [(E, LINE, LINE.replace('Math.Max(target, output)', 'target'))], WO, 'W1b_'),
 ('m10', '計器の写しの行を外す', [(B, COPY, 'if (false) o = ')], CP, 'T1_P_hat_'),
 ('m11', '疫病の表の水と石鹸を入れ違える', [(I, 'F(r.InfraFill), F(r.SoapFill)', 'F(r.SoapFill), F(r.InfraFill)')], WO, 'W8_'),
 ('m12', '起こりの倍率を 1 に固定する', [(I, 'F(urban > 0 ? open / urban : double.NaN)', 'F(1.0)')], WO, 'W8_')]
def water(t):   # goods.json の上下水道の傷み（同じ字が財の数だけ在るので、名前の後の 1 つ目を替える）
    i = t.index('"wearRatePerMonth": 1,', t.index('"name": "上下水道"')); assert '"name"' not in t[t.index('"name": "上下水道"') + 8:i]; return t[:i] + '"wearRatePerMonth": 0.005,' + t[i + 22:]
def read(f): return open(f'{W}/{f}', 'rb').read().decode('utf-8')
bad = [f'{k}：{a[:50]} が {c} か所' for k, _, ed, _, _ in M for f, a, _ in ed or () if (c := read(f).count(a)) != 1]; water(read(J))
if bad: print('台本の誤り', *bad, sep='\n'); sys.exit(2)
if pick == 'check': print(f'壊し {len(M) - 1} 件・宛て先は全て 1 つ'); sys.exit(0)
free = lambda: int(re.search(r'MemAvailable:\s*(\d+)', open('/proc/meminfo').read())[1]) / 2**20 if os.path.exists('/proc/meminfo') else float(subprocess.run(['powershell', '-NoProfile', '-Command', '(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB'], capture_output=True, text=True).stdout)
ok_all = True; skipped = False; env = {**os.environ, 'DOTNET_CLI_UI_LANGUAGE': 'en'}
for k, name, ed, flt, want in M:
    if pick != 'all' and k not in pick.split(','): continue
    if (g := free()) < 8: print(k, name, f'未実行（空きメモリ {g:.1f}GB）', sep='\t', flush=True); skipped = True; continue
    files = [J] if ed is None else sorted({f for f, _, _ in ed}); keep = {f: open(f'{W}/{f}', 'rb').read() for f in files}
    try:
        for f in files:
            t = keep[f].decode('utf-8')
            if ed is None: t = water(t)
            else:
                for f2, a, b in ed: t = t.replace(a, b) if f2 == f else t
            open(f'{W}/{f}', 'wb').write(t.encode('utf-8'))
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--nologo', '--disable-build-servers', '-m:2', '--filter', flt], cwd=W, capture_output=True, env=env)
    finally:
        for f, b in keep.items(): open(f'{W}/{f}', 'wb').write(b)
    s = (r.stdout + r.stderr).decode('utf-8', 'replace'); open(f'{OUT}/mut_{k}.log', 'w', encoding='utf-8', newline='\n').write(s)
    red = sorted({m[1] for l in s.splitlines() if (m := re.match(r'\s*Failed PriceOfBread\.Tests\.\w+\.([^\s(]+)', l))}); tot = re.search(r'Total:\s*(\d+)', s); err = sorted(set(re.findall(r'error CS[^\[]*', s)))[:2]
    good = bool(tot) and not err and (all(any(x.startswith(w) for x in red) for w in want.split()) if want else not red and r.returncode == 0); ok_all &= good
    print(k, name, '予定 ' + (want or '緑'), f'試験 {tot[1] if tot else 0}', '赤 ' + ('・'.join(x[:22] for x in red) or '無し'), '予定どおり' if good else '★違う', *err, sep='\t', flush=True)
sys.exit(2 if skipped else 0 if ok_all else 1)
