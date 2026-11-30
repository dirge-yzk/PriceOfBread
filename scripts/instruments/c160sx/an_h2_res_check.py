"""(1480) c160sx：an_h2.py -res（住民＝populationK−soldierK のピーク比）の検算。python an_h2_res_check.py <an_h2.py のパス> <作業フォルダ>
小さい盤面の region_s1.tsv を作業フォルダに書き、an_h2 を -res つきと無しで回して期待と比べる（期待は手で書いた数）。
  盤面甲＝住民 10 のまま・兵が 0→200→0（兵の抜けだけ）：州の人口の列は 1/10 未満 1 件・住民の列は 0 件。
  盤面乙＝兵 50 のまま・住民 100→5（住民の消失）：州の人口の列は 0 件（55＞15・55＞37.5）・住民の列は 1/10 と 1/4 が 1 件ずつ。
終了コード 0＝期待どおり・1＝違う（-res の列を populationK のままにする突然変異は、住民の 1/10 の事象が乙でなく甲になって 1）。"""
import os, subprocess, sys

AN, WD = sys.argv[1], sys.argv[2]
os.makedirs(WD, exist_ok=True)
H = ['quarter', 'year', 'nationIndex', 'nation', 'region', 'tier', 'activeFlag', 'populationK', 'ruralPopulationK', 'opportunityIndex', 'holdingFactor',
     'wageFactor', 'landFactor', 'employmentShare', 'pushFactor', 'housingFactor', 'wagePremium', 'arableLand', 'migrationOutKPerQuarter', 'migrationInKPerQuarter',
     'crossBorderOutKPerQuarter', 'crossBorderInKPerQuarter', 'warIntensity', 'foodFillShare', 'soldierK']
KO = [(10, 0), (10, 200), (10, 200), (10, 200), (10, 0), (10, 0), (10, 0), (10, 0)]          # 甲（住民, 兵）
OTSU = [(100, 50), (100, 50), (5, 50), (5, 50), (5, 50), (5, 50), (5, 50), (5, 50)]          # 乙
lines = ['\t'.join(H)]
for q in range(8):
    for idx, (name, seq) in enumerate((('盤面甲', KO), ('盤面乙', OTSU))):
        res, sol = seq[q]
        row = {k: '0' for k in H}
        row.update(quarter=str(q), year=str(1800 + q // 4), nationIndex=str(idx), nation='盤面国%d' % idx, region=name, tier='Core', activeFlag='1',
                   populationK=repr(float(res + sol)), ruralPopulationK=repr(float(res)), foodFillShare='1', soldierK=repr(float(sol)))
        lines.append('\t'.join(row[k] for k in H))
with open(os.path.join(WD, 'region_s1.tsv'), 'wb') as fh:
    fh.write(('\n'.join(lines) + '\n').encode('utf-8'))

env = dict(os.environ, PYTHONUTF8='1')
plain = subprocess.run([sys.executable, AN, WD], capture_output=True, env=env).stdout.decode('utf-8')
res = subprocess.run([sys.executable, AN, WD, '-res'], capture_output=True, env=env).stdout.decode('utf-8')
ok = True
def want(cond, msg):
    global ok
    print(('OK  ' if cond else 'NG  ') + msg)
    ok = ok and cond
want('## ピークの1/10 未満: 1 件' in plain, '対照：州の人口の列は 1/10 未満 1 件（甲）')
want('住民' not in plain, '-res 無しの出力に住民の行が無い')
want('## 住民（populationK−soldierK）のピークの1/10 未満: 1 件・1/4 未満: 1 件' in res, '住民の列は 1/10 未満 1 件・1/4 未満 1 件')
ev = [l for l in res.splitlines() if l.startswith('  [住民・1/10')]
want(len(ev) == 1 and '盤面乙' in ev[0], '住民の 1/10 の事象は乙だけ（%s）' % [e.strip()[:40] for e in ev])
want(res.replace('\n', '').startswith(plain.split('\n')[0]), '-res つきの頭の行は無しと同じ')
print('判定:', '期待どおり' if ok else '違う')
sys.exit(0 if ok else 1)
