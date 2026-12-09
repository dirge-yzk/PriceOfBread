# (1729) 線 c217dv の突然変異の台本（使い捨ての木で 1 本ずつ当て、名指しの --filter で試験を回し、trx から試験ごとの合否を表にする）。
# 呼び方：python -X utf8 -I mut.py <使い捨ての木> <作業フォルダ> <出力の表>
# 突然変異（事前登録 measurements/m1729_20261209_prereg_dv.txt の表）：
#   μ0 何もしない（Politics.cs の薄れの掛け算を消す）・μ1 旗の読みを外す（いつも薄れる）・μ2 月の率 ReplacementRate(1) を四半期に使う・
#   μ3 薄れを兌換の門の読みの後へずらす（Politics.cs から消し、Fiscal.cs の broken の直後で毎月 月の率で掛ける）・μ4 標準の率 StdReplacementRate(3)・
#   μ5 計器の写しを毎月エンジンの値に置き直す（計器の旧の規則が独立でなくなる）・μ6 薄れの代わりに記憶を消す（T2c の対照の的）
import sys, os, subprocess, re

TREE, WORK, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
P = 'PriceOfBread.SimCore/Politics.cs'
F = 'PriceOfBread.SimCore/Fiscal.cs'
I = 'PriceOfBread.SimCore/Instruments/Instruments.cs'
FADE = b'if (memFades) w.CumulativeDevaluation *= keep;'
MUTS = [
    ('mu0', [(P, FADE, b'')]),
    ('mu1', [(P, b'bool memFades = c.CurrencyMemoryFades > 0 && w.CumulativeDevaluation > 0;', b'bool memFades = w.CumulativeDevaluation > 0;')]),
    ('mu2', [(P, b'1.0 - w.ReplacementRate(Calendar.MonthsPerQuarter) : 1.0;', b'1.0 - w.ReplacementRate(1) : 1.0;')]),
    ('mu3', [(P, FADE, b''),
             (F, b'bool broken = CurrencyMemoryBroken(w.CumulativeDevaluation, nominalGdp, c.CapitalFlightDistrustThreshold);',
              b'bool broken = CurrencyMemoryBroken(w.CumulativeDevaluation, nominalGdp, c.CapitalFlightDistrustThreshold); if (c.CurrencyMemoryFades > 0 && w.CumulativeDevaluation > 0) w.CumulativeDevaluation *= 1.0 - w.ReplacementRate(1);')]),
    ('mu4', [(P, b'1.0 - w.ReplacementRate(Calendar.MonthsPerQuarter) : 1.0;', b'1.0 - Pop.StdReplacementRate(Calendar.MonthsPerQuarter) : 1.0;')]),
    ('mu5', [(I, b'if (!st.MemSeen) { st.MemUnfaded = w.CumulativeDevaluation; st.MemSeen = true; return; }',
              b'if (true) { st.MemUnfaded = w.CumulativeDevaluation; st.MemSeen = true; return; }')]),
    ('mu6', [(P, FADE, b'if (memFades) w.CumulativeDevaluation = 0;')]),
]
TESTS = ['T1', 'T2_', 'T2c', 'T3', 'T4', 'T5', 'T6', 'T7']
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None


def outcomes(trx):
    s = open(trx, 'rb').read().decode('utf-8', 'replace')
    res = {}
    for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', s):
        res[m.group(1)] = m.group(2)
    return res


rows = []
for name, edits in MUTS:
    if only and name not in only:
        continue
    orig = {}
    for f, old, new in edits:
        p = os.path.join(TREE, f)
        b = orig.setdefault(f, open(p, 'rb').read())
        cur = open(p, 'rb').read()
        n = cur.count(old)
        if n != 1:
            print(f'{name}: {f} の置き換えの元が {n} 箇所＝止める'); sys.exit(3)
        open(p, 'wb').write(cur.replace(old, new))
    trx = os.path.join(WORK, f'mut_{name}.trx')
    log = os.path.join(WORK, f'mut_{name}.log')
    with open(log, 'wb') as lf:
        rc = subprocess.call(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c217dv_mutart',
                              '--filter', 'FullyQualifiedName~CurrencyMemoryFadeTests', '--logger', f'trx;LogFileName={trx}'], cwd=TREE, stdout=lf, stderr=lf)
    for f, b in orig.items():
        open(os.path.join(TREE, f), 'wb').write(b)
    res = outcomes(trx) if os.path.exists(trx) else {}
    cells = []
    for t in TESTS:
        hit = [o for k, o in res.items() if f'.{t}' in k or k.split('.')[-1].startswith(t)]
        cells.append('-' if not hit else ('赤' if any(o != 'Passed' for o in hit) else '緑'))
    rows.append((name, rc, len(res), cells))
    print(name, rc, len(res), ' '.join(cells), flush=True)

with open(OUT, 'a', encoding='utf-8', newline='\n') as o:
    o.write('突然変異\trc\t試験の数\t' + '\t'.join(TESTS) + '\n')
    for name, rc, n, cells in rows:
        o.write(f'{name}\t{rc}\t{n}\t' + '\t'.join(cells) + '\n')
