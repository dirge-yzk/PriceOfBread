# (1485) c161tb：突然変異の台本（使い捨ての木で 1 本ずつ：字を置き換える→ビルド→的の試験→元へ戻す・c160tw/mut.py の型）。
#   python -X utf8 scripts/instruments/c161tb/mut.py <使い捨ての木> <artifacts> <出力フォルダ> [μ の名 ...]
# 使い捨ての木は線の HEAD を git worktree add --detach で出した物（この台本はコミットしない・checkout で戻す）。
# 出力：<出力フォルダ>/mut_summary.txt（μ ごとに 的・試験の rc・赤の試験の名）と μ ごとの試験の出力。
# 検算の台本 portch_check.py の確かめ：基準の側＝μ4 の木の試験の盤面の表・腕の側＝元の木の同じ盤面の表（口 POB_TB_KEEP）。腕の表を 1 行壊した 3 つの型で 1 を返すこと。
#   引数 5 番目以降に real=<基準の計器の生の portch_s<種>.tsv> を渡すと、基準 対 基準（旧の式のまま＝(d) で 1 を返すはず）も記録する。
import os
import subprocess
import sys

TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
REAL = [a[5:] for a in sys.argv[4:] if a.startswith('real=')]
ONLY = [a for a in sys.argv[4:] if not a.startswith('real=')]
os.makedirs(OUT, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__))
TRN = 'PriceOfBread.SimCore/Transport.cs'
PCH = 'PriceOfBread.SimCore/Instruments/InstrumentsPortch.cs'
TP = 'FullyQualifiedName~TransportInstrumentTests.portch_sの陸の倍率'

# 名・[(ファイル・旧の字・新の字)]・的の試験の絞り・赤になるはずの試験の名の一部（全てが赤であること）
MUTS = [
    ('mu1', [(TRN, 'internal static bool RailBuyGate(World w) => Discovery.RailTransport(w.WorldDiscovered ?? w.Discovered);',
              'internal static bool RailBuyGate(World w) => Discovery.RailTransport(w.Discovered);')],
     'FullyQualifiedName~RailBuyGateWorldTests|FullyQualifiedName~TransportInstrumentTests.線路の門の写しはエンジンの買う門を読み',
     ['T1_', 'T2_', '線路の門の写し']),
    ('mu2', [(TRN, '            if (byReg)   // (1485) 旗 RailPairedBuy を焼き込んだ', '            if (byReg && !rail)   // (1485) 旗 RailPairedBuy を焼き込んだ')],
     'FullyQualifiedName~RailPairedBuyTests', ['G1_', 'G3_']),
    ('mu3', [(TRN, 'var investor = r.Pops[buyerIdx]; w.Cost[CostLedger.TransportBuyScans] += goods.Length;', 'var investor = r.Pops[buyerIdx];'),
             (TRN, '        foreach (var r in w.Regions)\n        {\n            if (r.InvestorPopIndex < 0) continue;\n            double terrLay = 1.0, boughtUnits = 0;',
              '        w.Cost[CostLedger.TransportBuyScans] += goods.Length;\n        foreach (var r in w.Regions)\n        {\n            if (r.InvestorPopIndex < 0) continue;\n            double terrLay = 1.0, boughtUnits = 0;')],
     'FullyQualifiedName~RailPairedBuyTests', ['計算量の台帳の輸送の買いの巡回']),
    ('mu4', [(PCH, 'PortchR(byReg ? landKmOld * landMulReg : landKmOld * terrCost * landRatio), PortchR(byReg ? landKmNew * landMulReg : landKmNew * terrCost * landRatio)',
              'PortchR(landKmOld * terrCost * landRatio), PortchR(landKmNew * terrCost * landRatio)')],
     TP, ['portch_sの陸の倍率']),
]


def run(cmd, log, env=None):
    e = dict(os.environ); e['AVALONIA_TELEMETRY_OPTOUT'] = '1'
    if env: e.update(env)
    with open(log, 'wb') as f:
        return subprocess.run(cmd, cwd=TREE, stdout=f, stderr=subprocess.STDOUT, env=e).returncode


def build(tag):
    return run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '-v', 'q', '-nologo'], os.path.join(OUT, tag + '.build.txt'))


def test(tag, flt, env=None):
    log = os.path.join(OUT, tag + '.test.txt')
    rc = run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '--no-build', '--filter', flt], log, env)
    txt = open(log, encoding='utf-8', errors='replace').read()
    red = [ln.strip() for ln in txt.split('\n') if ln.strip().startswith('失敗 ')]
    tot = [ln.strip() for ln in txt.split('\n') if '合計:' in ln]
    return rc, red, (tot[-1] if tot else '')


def apply(reps):
    for f, o, n in reps:
        p = os.path.join(TREE, f); b = open(p, 'rb').read()
        if b.count(o.encode()) != 1:
            raise SystemExit(f'字が 1 本でない {f}: {o[:50]}（{b.count(o.encode())}）')
        open(p, 'wb').write(b.replace(o.encode(), n.encode()))


def restore(reps):
    for f in sorted({f for f, _, _ in reps}):
        subprocess.run(['git', 'checkout', '--', f], cwd=TREE, check=True)


lines = []


def say(s):
    print(s, flush=True); lines.append(s)


head = subprocess.run(['git', 'rev-parse', '--short', 'HEAD'], cwd=TREE, capture_output=True, text=True).stdout.strip()
say(f'# (1485) c161tb 突然変異　木 {head}')
keep_base, keep_arm = os.path.join(OUT, 'mu4_base'), os.path.join(OUT, 'mu4_arm')
if not ONLY or 'mu0' in ONLY:
    if build('mu0') != 0: raise SystemExit('mu0 のビルドが落ちた')
    flt0 = '|'.join(sorted({m[2] for m in MUTS}))
    rc, red, tot = test('mu0', flt0, {'POB_TB_KEEP': keep_arm})
    say(f'mu0（元の木）的の試験の全部 rc={rc} 赤 {len(red)}　{tot}')
for name, reps, flt, wants in MUTS:
    if ONLY and name not in ONLY: continue
    apply(reps)
    try:
        if build(name) != 0:
            say(f'{name} ビルドが落ちた'); continue
        rc, red, tot = test(name, flt, {'POB_TB_KEEP': keep_base} if name == 'mu4' else None)
        miss = [w for w in wants if not any(w in r for r in red)]
        say(f'{name} 的 {"・".join(wants)}：rc={rc} 赤 {len(red)}{"＝期待どおり全て赤" if not miss else "＝緑のまま（穴）：" + "・".join(miss)}　{tot}')
        for r in red[:5]: say('    ' + r[:150])
    finally:
        restore(reps)
if not ONLY or 'chk' in ONLY:
    chk = os.path.join(HERE, 'portch_check.py')
    A, B = os.path.join(keep_base, 'portch_s1789.tsv'), os.path.join(keep_arm, 'portch_s1789.tsv')

    def check(a, b):
        r = subprocess.run([sys.executable, '-X', 'utf8', '-I', chk, a, b], capture_output=True, text=True, encoding='utf-8')
        return r.returncode, (r.stdout.strip().split('\n') or [''])[0]
    rc, msg = check(A, B)
    say(f'chk-0 基準（μ4 の木）対 腕（元の木）：rc={rc}（期待 0）{msg}')
    rows = [x.rstrip(b'\r') for x in open(B, 'rb').read().split(b'\n')]; h = rows[0].split(b'\t')

    def variant(tag, pick, edit, want_rc=1):
        """腕の表の、pick に当たる最初の行を edit で壊した表（trrail_s・trnation_s は腕の物を写す）で検算する。"""
        d = os.path.join(OUT, 'chk_' + tag); os.makedirs(d, exist_ok=True)
        out, done = [rows[0]], False
        for ln in rows[1:]:
            f = ln.split(b'\t')
            if not done and len(f) == len(h) and pick(f):
                edit(f); done = True
            out.append(b'\t'.join(f))
        open(os.path.join(d, 'portch_s1789.tsv'), 'wb').write(b'\n'.join(out))
        for t in ('trrail_s1789.tsv', 'trnation_s1789.tsv'):
            open(os.path.join(d, t), 'wb').write(open(os.path.join(keep_arm, t), 'rb').read())
        rc, msg = check(A, os.path.join(d, 'portch_s1789.tsv'))
        say(f'chk-{tag}：壊した行 {"あり" if done else "なし"}・rc={rc}（期待 {want_rc}）{msg}')

    I = {c.decode(): i for i, c in enumerate(h)}
    fr = 'フランス'.encode()

    def scale(f, cols, k):
        for c in cols: f[I[c]] = repr(float(f[I[c]]) * k).encode()
    variant('b', lambda f: True, lambda f: f.__setitem__(I['gcKm'], f[I['gcKm']] + b'1'))
    variant('c', lambda f: float(f[I['landKmNew']]) > 0 and float(f[I['landKmOld']]) > 0, lambda f: scale(f, ['fareLandNewIndex'], 2.0))
    # (d) の型：基準と腕で 2 列が同じ仏の行（＝線路 0 の州・馬の倍率）の 2 列を半分にする
    baseRows = {tuple(x.split(b'\t')[:3]): x.rstrip(b'\r').split(b'\t') for x in open(A, 'rb').read().split(b'\n')[1:] if x.strip()}
    variant('d', lambda f: f[I['nation']] == fr and float(f[I['landKmNew']]) > 0 and baseRows.get(tuple(f[:3]), [None] * len(h))[I['fareLandNewIndex']] == f[I['fareLandNewIndex']],
            lambda f: scale(f, ['fareLandNewIndex', 'fareLandOldIndex'], 0.5))
    for p in REAL:
        rc, msg = check(p, p)
        say(f'chk-real 基準の生 対 基準の生（旧の式のまま）{os.path.basename(p)}：rc={rc}（期待 1＝(d)）{msg}')
open(os.path.join(OUT, 'mut_summary.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
