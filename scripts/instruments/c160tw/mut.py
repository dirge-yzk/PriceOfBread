# (1477) c160tw：突然変異の台本（使い捨ての木で 1 本ずつ：字を置き換える→ビルド→的の試験→元へ戻す）。
#   python -X utf8 scripts/instruments/c160tw/mut.py <使い捨ての木> <artifacts> <出力フォルダ> [μ の名 ...]
# 使い捨ての木は線の HEAD を git worktree add --detach で出した物（この台本はコミットしない・checkout で戻す）。
# 出力：<出力フォルダ>/mut_summary.txt（μ ごとに 期待・試験の rc・赤の試験の名）と μ ごとの試験の出力の末尾。
# μ3 は試験でなく検算の台本 trrail_check.py：基準の側＝μ1 の木の T1（旗 1）の盤面の表・腕の側＝元の木の同じ盤面の表（口 POB_TW_KEEP）。
import os
import subprocess
import sys

TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
ONLY = sys.argv[4:]
os.makedirs(OUT, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__))
T1 = 'FullyQualifiedName~TransportInstrumentTests.線路の門の写しはエンジンの買う門を読み'
INS = 'PriceOfBread.SimCore/Instruments/InstrumentsTransport.cs'
TRN = 'PriceOfBread.SimCore/Transport.cs'

# 名・ファイル・旧の字・新の字・的の試験の絞り・赤になるはずの試験の名の一部
MUTS = [
    ('mu1', [(INS, 'bool gate = Transport.RailBuyGate(w, c);   // (1477) 門の bool だけは',
              'bool gate = Discovery.RailTransport(w.Discovered);   // (1477) 門の bool だけは'),
             (INS, 'bool gate = Transport.RailBuyGate(w, c);   // (1477)\n',
              'bool gate = Discovery.RailTransport(w.Discovered);   // (1477)\n')],
     T1, '(flag: 1)'),
    ('mu2', [(INS, '(Transport.RailBuyGate(w, c) ? "1" : "0") + "\\t" + F(RailGoodProducedAcc(w))',
              '"1" + "\\t" + F(RailGoodProducedAcc(w))')],
     T1, '(flag: 0)'),
    ('mu4', [(TRN, 'x = System.Math.Min(x, loc[k] + natQ[k]);', 'x = System.Math.Min(x, loc[k]);')],
     'FullyQualifiedName~RailPairedBuyTests', 'G4n2'),
    ('mu5', [(INS, 'else if (good == buyer.Coef.LocoGoodId) nb.LocoImport += qty;',
              'if (good == buyer.Coef.LocoGoodId) nb.LocoImport += qty;')],
     'FullyQualifiedName~TransportInstrumentTests.機関車の輸入の蓄え', '機関車の輸入の蓄え'),
    ('mu6', [(TRN, ' w.Cost[CostLedger.TransportBuyScans] += goods.Length;', '')],
     'FullyQualifiedName~RailPairedBuyTests.計算量の台帳', '計算量の台帳'),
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
say(f'# (1477) c160tw 突然変異　木 {head}')
keep_base, keep_arm = os.path.join(OUT, 'mu3_base'), os.path.join(OUT, 'mu3_arm')
if not ONLY or 'mu0' in ONLY or 'mu3' in ONLY:
    # 元の木：T1 が緑・腕の側の表を写す
    if build('mu0') != 0: raise SystemExit('mu0 のビルドが落ちた')
    rc, red, tot = test('mu0', T1, {'POB_TW_KEEP': keep_arm})
    say(f'mu0（元の木）T1 rc={rc} 赤 {len(red)}　{tot}')
for name, reps, flt, want in MUTS:
    if ONLY and name not in ONLY and not (name == 'mu1' and 'mu3' in ONLY): continue
    apply(reps)
    try:
        if build(name) != 0:
            say(f'{name} ビルドが落ちた'); continue
        rc, red, tot = test(name, flt, {'POB_TW_KEEP': keep_base} if name == 'mu1' else None)
        hit = [r for r in red if want in r]
        say(f'{name} 的 {want}：rc={rc} 赤 {len(red)}（的の赤 {len(hit)}）{"＝期待どおり赤" if hit else "＝緑のまま（穴）"}　{tot}')
        for r in red[:4]: say('    ' + r[:150])
    finally:
        restore(reps)
if not ONLY or 'mu3' in ONLY:
    chk = os.path.join(HERE, 'trrail_check.py')
    A, B = os.path.join(keep_base, 'trrail_s1789.tsv'), os.path.join(keep_arm, 'trrail_s1789.tsv')

    def check(a, b):
        r = subprocess.run([sys.executable, '-X', 'utf8', '-I', chk, a, b], capture_output=True, text=True, encoding='utf-8')
        return r.returncode, (r.stdout.strip().split('\n') or [''])[0]
    rc, msg = check(A, B)
    say(f'mu3-0 基準（μ1 の木）対 腕（元の木）：rc={rc}（期待 0）{msg}')
    rc, msg = check(A, A)
    say(f'mu3-00 基準 対 基準：rc={rc}（期待 0）{msg}')
    rows = open(B, 'rb').read().split(b'\n'); h = rows[0].split(b'\t')

    def variant(tag, col, pick, newval):
        d = os.path.join(OUT, 'mu3_' + tag); os.makedirs(d, exist_ok=True)
        rr = [x.split(b'\t') for x in rows]
        j = h.index(col.encode()); done = False
        base = [x.split(b'\t') for x in open(A, 'rb').read().split(b'\n')]
        for k in range(1, len(rr)):
            if len(rr[k]) == len(h) and pick(base[k], rr[k]):
                rr[k][j] = newval(rr[k][j]); done = True; break
        open(os.path.join(d, 'trrail_s1789.tsv'), 'wb').write(b'\n'.join(b'\t'.join(x) for x in rr))
        tn = os.path.join(keep_arm, 'trnation_s1789.tsv')
        open(os.path.join(d, 'trnation_s1789.tsv'), 'wb').write(open(tn, 'rb').read())
        rc, msg = check(A, os.path.join(d, 'trrail_s1789.tsv'))
        say(f'mu3-{tag} {col} を 1 行変えた腕（変えた {done}）：rc={rc}（期待 1）{msg}')
    i_need = h.index(b'needEnd')
    variant('a', 'railTrackEnd', lambda a, b: True, lambda v: v + b'1')                       # 門を読まない列
    variant('b', 'procureGotUnitsPerYear', lambda a, b: a != b, lambda v: v + b'1')           # 門の列が変わった行の、門を読まない列
    variant('c', 'needEnd', lambda a, b: a[i_need] != b'0', lambda v: v + b'1')               # 基準が 0 でない行の needEnd
    i_viol = h.index(b'gnOutViol')
    variant('d', 'gnOutViol', lambda a, b: a[i_viol] == b[i_viol], lambda v: str(int(v) + 5).encode())   # gnOutViol が腕＞基準
open(os.path.join(OUT, 'mut_summary.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
