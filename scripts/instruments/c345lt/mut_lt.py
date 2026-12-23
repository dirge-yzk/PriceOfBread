"""(2233) c345lt 突然変異と、関税 0・負・正の指紋の比べ。
使い方：python -I -X utf8 mut_lt.py <使い捨ての木（この枝）> <着手前のコミット> <隔離ビルドの道> <突然変異の表> <指紋の試験 .cs> <指紋の表>
使い捨ての木の SimCore へ 1 つずつ入れ、SellerTariffReachTests（16 件）と廃止の名簿の走査（1 件）を回し、赤の組を予言と突き合わせる。muold は SimCore だけを着手前のコミットへ戻す。"""
import os, re, subprocess, sys
T, OLD, ART, OUT, BITS, BOUT = sys.argv[1:7]; ONLYBITS = len(sys.argv) > 7   # 7 つ目に何か渡すと指紋の比べだけ
B = 'PriceOfBread.SimCore/BilateralMarket.cs'
F = ' * Math.Max(0, 1.0 - Math.Max(0, tar[{n}]) * Math.Max(0, tar[{n}]))'
L = 'if (tr[t].access <= 1e-12) continue;'; D = 'sellAccB = tr[snA].access;'; G = '    private const int RolloverGuardMax = 400;'
OLDSET = ['G1(1)', 'G2(0.95)', 'G2(1)', 'G3(1)', 'G8(0.5)', 'G8(0.8)']
MUT = [('mu0 対照（字を変えない）', None, []),
       ('mu1 因子を成約だけに戻す', (D, 'sellAccB = tr[snA].access' + F.format(n='siA') + ';'), OLDSET),
       ('mu2 因子を売り手の一覧だけに戻す', (L, 'if (tr[t].access' + F.format(n='tr[t].nation') + ' <= 1e-12) continue;'), ['G1(1)', 'G2(1)', 'G3(1)']),
       ('mu3 買い手の保護を 0 にする', ('double protect = Math.Max(0, tar[ni]);', 'double protect = 0;'), ['G4']),
       ('mu4 消した関数を名ごと戻す（呼ばない）', (G, '    internal static double SellerReach(double access, double tariff) => access;\n' + G), ['G6'])]
FILT = 'FullyQualifiedName~SellerTariffReachTests|FullyQualifiedName~RetiredNameRosterTests.廃止した名を読む行'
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
    assert n == 17, (n, o[-900:])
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
    keep = rd(T + '/' + B)
    try:
        if ed:
            a, c = (z.encode() for z in ed); assert keep.count(a) == 1, (name, keep.count(a)); open(T + '/' + B, 'wb').write(keep.replace(a, c))
        add(name, want)
    finally: open(T + '/' + B, 'wb').write(keep)
new = bits('new')
g = lambda *a: subprocess.run(['git', '-C', T, *a], check=True)
g('checkout', OLD, '--', 'PriceOfBread.SimCore')
try:
    if not ONLYBITS: add('muold 着手前のコミットの SimCore（試験だけ足す）', OLDSET + ['G6'])
    old = bits('old')
finally: g('checkout', 'HEAD', '--', 'PriceOfBread.SimCore')
if not ONLYBITS: open(OUT, 'w', encoding='utf-8', newline='\n').write('突然変異\t予言の赤\t見た赤\t一致\t件数\t赤の文（初めの 4 つ）\n' + '\n'.join(rows) + '\n')
with open(BOUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('# G7：6 か国の盤で全ての国の関税をそろえ、清算を 3 回回した後の世界の指紋。着手前のコミットの SimCore と、この線の SimCore。\n')
    for a, b in zip(old, new): f.write(f"着手前\t{a}\nこの線\t{b}\n→ {'一致' if a == b else '違う'}\n")
print(open(BOUT, encoding='utf-8').read())
