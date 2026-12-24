"""(2243) c347lt で TradeT1Tests の M4・M7 と、計器の突然変異 muM3・muS・muS2、エンジンの muM6 を足した（19 件）。
(2233) c345lt 突然変異と、関税 0・負・正の指紋の比べ。
使い方：python -I -X utf8 mut_lt.py <使い捨ての木（この枝）> <着手前のコミット> <隔離ビルドの道> <突然変異の表> <指紋の試験 .cs> <指紋の表>
使い捨ての木の SimCore へ 1 つずつ入れ、SellerTariffReachTests（16 件）・廃止の名簿の走査（1 件）・TradeT1Tests の M4 と M7（2 件）を回し、赤の組を予言と突き合わせる。muold は SimCore だけを着手前のコミットへ戻す。"""
import os, re, subprocess, sys
T, OLD, ART, OUT, BITS, BOUT = sys.argv[1:7]; ONLYBITS = len(sys.argv) > 7   # 7 つ目に何か渡すと指紋の比べだけ
B = 'PriceOfBread.SimCore/BilateralMarket.cs'; INS = 'PriceOfBread.SimCore/Instruments/InstrumentsBuyShadow.cs'
F = ' * Math.Max(0, 1.0 - Math.Max(0, tar[{n}]) * Math.Max(0, tar[{n}]))'
L = 'if (tr[t].access <= 1e-12) continue;'; D = 'sellAccB = tr[snA].access;'; G = '    private const int RolloverGuardMax = 400;'
OLDSET = ['G1(1)', 'G2(0.95)', 'G2(1)', 'G3(1)', 'G8(0.5)', 'G8(0.8)']
MUT = [('mu0 対照（字を変えない）', None, []),
       ('mu1 因子を成約だけに戻す', (D, 'sellAccB = tr[snA].access' + F.format(n='siA') + ';'), OLDSET),
       ('mu2 因子を売り手の一覧だけに戻す', (L, 'if (tr[t].access' + F.format(n='tr[t].nation') + ' <= 1e-12) continue;'), ['G1(1)', 'G2(1)', 'G3(1)']),
       ('mu3 買い手の保護を 0 にする', ('double protect = Math.Max(0, tar[ni]);', 'double protect = 0;'), ['G4']),
       ('mu4 消した関数を名ごと戻す（呼ばない）', (G, '    internal static double SellerReach(double access, double tariff) => access;\n' + G), ['G6']),
       ('muM3 計器の u_min を lp に', [(INS, '        if (!double.IsNaN(hm) && hm < um) um = hm;\n        bool instSkip;', '        bool instSkip;')], ['M4', 'M7']),
       ('muM6 エンジンで成約ごとに退きを重ねる', [(B, 'double a1Q = m.LastProduced, a1Root = 1.0;', 'double a1Q = m.LastProduced, a1Root = 1.0, a1QAcc = double.NaN;'),
           (B, 'a1Q = Math.Min(m.LastProduced, ph); if (!(a1Q >= 0)) a1Q = m.LastProduced;',
               'double a1Prev = double.IsNaN(a1QAcc) ? m.LastProduced : a1QAcc; a1Q = a1Prev - (m.LastProduced - Math.Min(m.LastProduced, ph)); if (!(a1Q >= 0)) a1Q = 0; a1QAcc = a1Q;')], ['M4', 'M7']),
       ('muS 計器が成約の照合を数えない', [(INS, 'if (!double.IsNaN(engQ)) { a.SelfN++; if (q != engQ)', 'if (!double.IsNaN(engQ)) { if (q != engQ)')], ['M4']),
       ('muS2 計器が行の最初の成約だけを照合する', [(INS, 'public bool CurPop, CurDealt;', 'public bool CurPop, CurDealt, CurSelf;'), (INS, 'st.CurPop = false; st.CurDealt = false;', 'st.CurPop = false; st.CurDealt = false; st.CurSelf = false;'),
           (INS, 'if (!double.IsNaN(engQ)) { a.SelfN++; if (q != engQ)', 'if (!double.IsNaN(engQ) && !st.CurSelf) { st.CurSelf = true; a.SelfN++; if (q != engQ)')], ['M4'])]
FILT = 'FullyQualifiedName~SellerTariffReachTests|FullyQualifiedName~RetiredNameRosterTests.廃止した名を読む行|FullyQualifiedName~TradeT1Tests.M4_|FullyQualifiedName~TradeT1Tests.M7_'
def rd(p): return open(p, 'rb').read()
def test(filt, env=None):
    b = subprocess.run(['dotnet', 'build', T + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode: print(b.stdout.decode('utf-8', 'replace')[-900:]); sys.exit(1)
    return subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', ART, '--filter', filt, '--logger', 'console;verbosity=normal'],
                          capture_output=True, env={**os.environ, **(env or {})}).stdout.decode('utf-8', 'replace')
def run():
    o = test(FILT); red = []; n = 0
    for l in o.splitlines():
        m = re.match(r'\s*(成功|失敗) PriceOfBread\.Tests\.\w+\.(.+?) \[', l)
        if not m: continue
        n += 1; a = re.search(r'own: ([-0-9.]+)', m[2])
        k = 'G6' if m[2].startswith('廃止') else m[2][:2] + (f'({float(a[1]):g})' if a else '')
        if m[1] == '失敗': red.append(k)
    assert n == 19, (n, o[-900:])
    msg = [' '.join(x.split())[:110] for x in re.findall(r'エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,3})', o)]
    return sorted(red), n, ' ／ '.join(msg[:4])
rows = []
def add(name, want):
    red, n, msg = run(); w = sorted(want)
    rows.append('\t'.join([name, ' '.join(w) or '無し', ' '.join(red) or '無し', 'はい' if w == red else 'いいえ', f'赤 {len(red)}・緑 {n - len(red)}', msg])); print(rows[-1], flush=True)
def bits(tag):
    x = T + '/PriceOfBread.Tests/BitsOnceTests.cs'; open(x, 'wb').write(rd(BITS)); p = ART + f'/bits_{tag}.txt'
    try: test('FullyQualifiedName~BitsOnceTests', {'LT_BITS': p})
    finally: os.remove(x)
    return open(p, encoding='utf-8').read().splitlines()
for name, ed, want in [] if ONLYBITS else MUT:
    keep = {f: rd(T + '/' + f) for f in (B, INS)}; now = dict(keep)
    try:
        for f, a, c in [(B, *ed)] if isinstance(ed, tuple) else ed or []:
            a, c = a.encode(), c.encode(); assert now[f].count(a) == 1, (name, now[f].count(a)); now[f] = now[f].replace(a, c)
        for f in now: open(T + '/' + f, 'wb').write(now[f])
        add(name, want)
    finally:
        for f in keep: open(T + '/' + f, 'wb').write(keep[f])
new = bits('new')
g = lambda *a: subprocess.run(['git', '-C', T, *a], check=True)
g('checkout', OLD, '--', 'PriceOfBread.SimCore')
try:
    if not ONLYBITS: add('muold 着手前のコミットの SimCore（試験だけ替える）', OLDSET + ['G6'])
    old = bits('old')
finally: g('checkout', 'HEAD', '--', 'PriceOfBread.SimCore')
if not ONLYBITS: open(OUT, 'w', encoding='utf-8', newline='\n').write('突然変異\t予言の赤\t見た赤\t一致\t件数\t赤の文（初めの 4 つ）\n' + '\n'.join(rows) + '\n')
with open(BOUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('# G7：6 か国の盤で全ての国の関税をそろえ、清算を 3 回回した後の世界の指紋。着手前のコミットの SimCore と、この線の SimCore。\n')
    for a, b in zip(old, new): f.write(f"着手前\t{a}\nこの線\t{b}\n→ {'一致' if a == b else '違う'}\n")
print(open(BOUT, encoding='utf-8').read())
