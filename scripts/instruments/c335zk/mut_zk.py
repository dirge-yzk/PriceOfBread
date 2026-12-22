# (2186) checkup.py の突然変異：判定の規則を 1 つずつ壊した写しで --selftest を回し、終了コード 1（赤）になることを記録する。元は書き換えない。
# 使い方：python -I -X utf8 scripts/instruments/c335zk/mut_zk.py
import os, subprocess, sys, tempfile
here = os.path.dirname(os.path.abspath(__file__))
src = os.path.join(here, 'checkup.py')
orig = open(src, 'rb').read().decode('utf-8')
MUTS = [
    ('MZ1 丸めの幅を外す（和が 100 を超えたら超過）', "    return tot > 100 + tol\n", "    return tot > 100\n"),
    ('MZ2 丸めの幅を倍にする', "    return tot > 100 + tol\n", "    return tot > 100 + 3 * tol\n"),
    ('MZ3 人口の比較の向きを逆にする（八）', "ok = [nm for nm in m8 if not m8[nm][s]['missing'] and m8[nm][s]['ratio_pop'] > 1]", "ok = [nm for nm in m8 if not m8[nm][s]['missing'] and m8[nm][s]['ratio_pop'] < 1]"),
    ('MZ4 過半の閾値を 1 ずらす（七）', "MAJORITY = 5 ", "MAJORITY = 4 "),
    ('MZ5 欠けた国を上に数える（八）', "ok = [nm for nm in m8 if not m8[nm][s]['missing'] and m8[nm][s]['ratio_pop'] > 1]", "ok = [nm for nm in m8 if m8[nm][s]['missing'] or m8[nm][s]['ratio_pop'] > 1]"),
    ('MZ6 範囲変化の判定を外す', "if yv['core'] != op[4] or yv['integ'] != op[5]: why.append", "if False: why.append"),
    ('MZ7 勝ちの和の照合を常に一致にする', "w - seeds, w == seeds))", "w - seeds, True))"),
    ('MZ8 割合の括弧の中の空白を読まない', "\\(\\s*(\\d+(?:\\.\\d+)?)%\\)", "\\((\\d+(?:\\.\\d+)?)%\\)"),
    ('MZ9 人口の比べ先を領土込みから純の行へ戻す（領土込みの語を外す）', "平均\\d+(?:\\.\\d+)?・領土込み(", "平均\\d+(?:\\.\\d+)?・純(" ),
    ('MZ10 (2215) 国の鍵を nationUid から nationIndex（位置）へ戻す（nation_s）', "uid = uids.get((int(r[ix['quarter']]), r[ix['nation']]))", "uid = int(r[2])"),
]
bad = 0
for nm, a, c in MUTS:
    if orig.count(a) != 1:
        print('赤 %s：置き換える箇所が 1 つでない（%d）' % (nm, orig.count(a))); bad += 1; continue
    d = tempfile.mkdtemp(prefix='checkup_mut_')
    p = os.path.join(d, 'checkup.py')
    open(p, 'wb').write(orig.replace(a, c).encode('utf-8'))
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', p, '--selftest'], capture_output=True)
    out = r.stdout.decode('utf-8', 'replace').split('\n')
    reds = [l for l in out if l.startswith('赤')]
    ok = r.returncode == 1 and len(reds) > 0
    print('%s %s：終了コード %d・赤 %d 件（%s）' % ('緑' if ok else '赤', nm, r.returncode, len(reds), (reds[0][:50] if reds else '')))
    if not ok: bad += 1
r = subprocess.run([sys.executable, '-I', '-X', 'utf8', src, '--selftest'], capture_output=True)
print('元の checkup.py の selftest：終了コード %d' % r.returncode)
print('突然変異 %s（%d 本中 取り逃し %d）' % ('全て捕まった' if bad == 0 and r.returncode == 0 else '取り逃しあり', len(MUTS), bad))
sys.exit(0 if bad == 0 and r.returncode == 0 else 1)
