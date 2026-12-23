"""(2218) c342gf 突然変異の台本（形は c341lt/mut_lt.py の写し）。
使い方：python -I -X utf8 mut_gf.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表>
使い捨ての木の SimCore へ突然変異を 1 つずつ入れ、G1〜G6（DevaluationKeepsSavingsHomeTests）と G7（廃止の名簿の番人 DormantIdentityTests）を回し、赤になった試験の名と文を表に書く。muold は着手前の木に門の試験だけを置く（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]
P = 'PriceOfBread.SimCore/CapitalMarket.cs'; C = 'PriceOfBread.SimCore/Coefficients.p08_audit_soldiers.cs'; X = 'PriceOfBread.Tests/DevaluationKeepsSavingsHomeTests.cs'
GATE = {'切り下げの累計が大きくても': 'G1', '切り下げの累計が0でも': 'G2', '新規の流れを止めて': 'G3', '信用が9割の国': 'G4', '貯蓄が請求に足りない国': 'G5', '新規の投資は両建て': 'G6'}
def sub(s, a, b):
    assert s.count(a) == 1, (s.count(a), a[:60]); return s.replace(a, b)
AT = '            if (Instruments.On) Instruments.InvfinMark(nations, i, 1);\n'
END = '            if (Instruments.On) Instruments.InvfinMark(nations, i, 3);\n'
BLOCK = '''            if (ngdp[i] > 1e-9)
            {
                double distrust = PoliticalQuantities.Clamp01(w[i].CumulativeDevaluation / ngdp[i] - 0.02), credSum = 0;
                if (distrust > 0) for (int h = 0; h < n; h++) if (h != i) credSum += cred[h] * System.Math.Max(0, ngdp[h]) * e[h];
                if (credSum > 1e-9)
                {
                    double got = TakeGold(w[i], 0.05 * distrust * InvestorSavings(w[i]));
                    w[i].CapitalAbroad += new MoneyStock(got); fx -= got;
                    for (int h = 0; h < n; h++)
                    {
                        if (h == i) continue;
                        double k = got * e[i] * (cred[h] * System.Math.Max(0, ngdp[h]) * e[h] / credSum) / e[h];
                        GiveGold(w[h], k); w[h].ForeignCapitalIn += new MoneyStock(k); fx += k;
                    }
                }
            }
'''
INLOOP = '''            {
                double sm = 0; for (int h = 0; h < n; h++) sm += (w[h].CapitalAbroad * e[h]).Value;
                if (sm > 1e-9)
                {
                    double bk = taken[i] * e[i]; fx -= taken[i];
                    for (int h = 0; h < n; h++)
                    {
                        double sh = (w[h].CapitalAbroad * e[h]).Value / sm, k = bk * sh / e[h];
                        w[h].CapitalAbroad = new MoneyStock(System.Math.Max(0, w[h].CapitalAbroad.Value - flightTotal * sh / e[h]));
                        GiveGold(w[h], k); fx += k;
                    }
                    taken[i] = 0; flightTotal = 0;
                }
            }
'''
BACK = '                double k = backTotal * share / e[i];\n'
MUT = [
    ('mu0 対照（字を変えない）', P, '無し', lambda s: s),
    ('mu1 逃避の塊を戻す', P, 'G1 G2 G3 G4 G6', lambda s: sub(s, AT, BLOCK + AT)),
    ('mu2 還流で受け取った金を対外資産に足す', P, 'G3 G4 G5', lambda s: sub(s, BACK, BACK + '                w[i].CapitalAbroad += new MoneyStock(k);\n')),
    ('mu3 引き揚げで対外資産を減らさない', P, 'G3 G4 G5', lambda s: sub(s, 'w[i].CapitalAbroad.Value - flightTotal * share / e[i]', 'w[i].CapitalAbroad.Value')),
    ('mu4 引き揚げを消す', P, 'G3 G4 G5', lambda s: sub(s, '            double fciPreFlight =', '            flight = 0;\n            double fciPreFlight =')),
    ('mu5 戻しを国の輪の中で配る', P, 'G5', lambda s: sub(s, END, END + INLOOP)),
    ('mu6 新規の投資で外資の残高を立てない', P, 'G6', lambda s: sub(s, '                    w[i].ForeignCapitalIn += new MoneyStock(k); GiveGold(w[i], k); fx += k;\n', '                    GiveGold(w[i], k); fx += k;\n')),
    ('mu7 係数 CapitalDomesticFlightRatePerQuarter を戻す', C, 'G7', lambda s: sub(s, '    public double CurrencyMemoryLineOfMonthlyGdp', '    public RatePerQuarter CapitalDomesticFlightRatePerQuarter = new(0.05);\n    public double CurrencyMemoryLineOfMonthlyGdp')),
]
def rd(p): return open(p, 'rb').read()
def run(tree, art, flt):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode:
        o = b.stdout.decode('utf-8', 'replace'); return 'ビルド失敗', '', '\n'.join(sorted({l[:250] for l in o.splitlines() if 'error' in l})[:3])
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', flt], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace'); red = {}
    for m in re.finditer(r'失敗 PriceOfBread\.Tests\.(\w+)\.([^\s\[(]+)([^\n]*)\n\s*エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,6})', o):
        k = 'G7' if m[1] == 'DormantIdentityTests' else next(g for a, g in GATE.items() if m[2].startswith(a))
        red.setdefault(k, []).append((m[2] + re.sub(r' \[.*', '', m[3])).strip() + '：' + ' '.join(x.strip() for x in m[4].splitlines())[:300])
    tail = [l.strip() for l in o.splitlines() if '合計:' in l]
    return ' '.join(sorted(red)) or '無し', (tail or ['?' + o[-300:]])[-1], '\n'.join(f'{k}｜{x}' for k, v in sorted(red.items()) for x in v)
F = 'FullyQualifiedName~PriceOfBread.Tests.DevaluationKeepsSavingsHomeTests.'
rows = []
for name, f, want, g in MUT:
    raw = rd(T + '/' + f); src = raw.decode('utf-8'); crlf = '\r\n' in src; s = src.replace('\r\n', '\n')
    new = g(s); assert (new == s) == name.startswith('mu0')
    open(T + '/' + f, 'wb').write((new.replace('\n', '\r\n') if crlf else new).encode('utf-8'))
    try: r = run(T, ART + '/m', F + '|FullyQualifiedName~PriceOfBread.Tests.DormantIdentityTests.')
    finally: open(T + '/' + f, 'wb').write(raw)
    rows.append((name, want) + r); print(name, '｜予言', want, '｜見た', r[0], r[1], r[2] if 'ビルド' in r[0] else '', flush=True)
open(OLD + '/' + X, 'wb').write(rd(T + '/' + X)); r = run(OLD, ART + '/o', F)
rows.append(('muold 着手前のコミット（何もしない実装）', 'G1 G2 G3 G4 G6') + r); print(rows[-1][:4], flush=True)
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t一致\t件数\n')
    for r in rows: w.write('\t'.join([r[0], r[1], r[2], 'はい' if r[1] == r[2] else 'いいえ', r[3]]) + '\n')
    w.write('\n赤の文\n')
    for r in rows: w.write('## ' + r[0] + '\n' + r[4] + '\n')
