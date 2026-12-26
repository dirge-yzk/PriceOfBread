# 相手（基線 m2326）の側の確かめ：腕の前に 1 回。要る 8 表が読めるか・W4 と W5 の届く上限（相手の飢えの死÷固定の分母）が 0.5 を割らないか・効きが 0 の木で門が落ちるか。
#   python -I -X utf8 partner_check.py <相手の生> <種の始> <種の終> <畳みの置き場>     終了 0＝読める・1＝読めない所か上限の割れ
# 〈効きが 0 の木〉＝相手の種を k だけずらして腕に見立てた物（k=1〜9）と、相手そのもの（k=0）。mbill_s は相手に無いので、T1 と商4 は構築の値（読まない）。
import collections, contextlib, io, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import read_bs as R
d, s0, s1, cache = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]; S = list(range(s0, s1 + 1)); X = {}; why = []
for s in S:
    try: X[s] = R.load(d, s, False, cache); why += R.check(X[s], s, False)
    except (R.Bad, OSError, ValueError) as e: why.append(f'相手 種 {s}：{e}')
print(f'相手 {d}・種 {s0}〜{s1}：' + ('要る 8 表は全ての種で読めた・表どうしの人口と兵の人数も合う' if not why else '★読めない')); [print('  ・' + w) for w in why[:20]]
if why: sys.exit(1)
rate = lambda s, c, p: 400 * X[s]['o'][f'fam {c} {p}'] / X[s]['o'][f'size {c} {p}']; bad = 0
for n, c, p in (('W4', '全ての層', '1851〜1913'), ('W5', '商人', '1784〜1913')):
    v = [rate(s, c, p) for s in S]; top = sum(v) / R.GAIN32[c][s0]; bad += top < .5; print(f'{n} の届く上限 {top:.3f}（線 0.5{"・★割れ" if top < .5 else ""}）・{c}の飢えの死 {p} 年 年% 種ごと ' + ' '.join(f'{x:.4f}' for x in v))
mb = {'left': 1., 'uncover': 0., 'foodM': 1., 'mbWorker': 1., 'foodM01': 1., 'fullY': 1.}; hit = collections.Counter()
for k in range(len(S)):
    A = {s: {**X[S[(i + k) % len(S)]], 'o': {**X[S[(i + k) % len(S)]]['o'], **mb}} for i, s in enumerate(S)}; gate, _r, _o = R.judge(A, X, s0); br = [n.split()[0] for n, ok, _t in gate if not ok]
    print(f'効きが 0 の木 k={k}：破れ ' + '・'.join(br)); [print(f'    {n.split()[0]}｜{t}') for n, _ok, t in gate[:5] if k == 1]
    if k: hit.update(br)
print('ずらした 9 通りで破れた数 ' + '・'.join(f'{n} {hit[n]}' for n in ('W1', 'W2', 'W3', 'W4', 'W5', 'W6', 'T2', 'T3'))); sys.exit(bad > 0)
