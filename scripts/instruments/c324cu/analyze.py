# (2145) c324cu 測りの読み手：python -I -X utf8 analyze.py real1..real5 --aa <aa出力> --dup <dup出力>
import sys, re
def rd(p):
    d = {}
    for ln in open(p, encoding='utf-8'):
        m = re.match(r'mode(\d) (\w+)_s=([\d.]+) n=(\d+) ns_per_n=([\d.]+)', ln)
        if m: d[(int(m[1]), m[2])] = (float(m[3]), int(m[4]), float(m[5]))
    return d
a = sys.argv[1:]
aa = dup = None; reals = []
USE_NP = False  # (2147) 突然変異の確かめ用：build を np で割る旧の形（通常は nRun）
i = 0
while i < len(a):
    if a[i] == '--np': USE_NP = True; i += 1
    elif a[i] == '--aa': aa = rd(a[i+1]); i += 2
    elif a[i] == '--dup': dup = rd(a[i+1]); i += 2
    else: reals.append(rd(a[i])); i += 1
def bld(r):  # (2147) build の ns/件＝build_s×1e9÷（同じ走り・同じ mode1 の payloop の n＝nRun）。--np なら build 自身の n（np）で割る旧の形
    return r[(1, 'build')][2] if USE_NP else r[(1, 'build')][0] * 1e9 / r[(1, 'payloop')][1]
def mn(k, m): return bld_min() if (k, m) == ('build', 1) else min(r[(m, k)][2] for r in reals)
def bld_min(): return min(bld(r) for r in reals)
print('区間 ns/件 5 回の最小（旧=mode0・新=mode1）')
for k in ('pac', 'payloop', 'fillloop', 'build'):
    print(f'  {k:9s} 旧 {mn(k,0):9.3f}  新 {mn(k,1):9.3f}   各回の新÷旧 ' + ' '.join(f"{r[(1,k)][2]/r[(0,k)][2]:.3f}" if r[(0,k)][2] > 0 else '-' for r in reals))
scale = mn('pac', 0) / 105.54
def unit(rs):
    sc = min(r[(0, 'pac')][2] for r in rs) / 105.54
    dl = min(r[(0, 'payloop')][2] for r in rs) - min(r[(1, 'payloop')][2] for r in rs) + min(r[(0, 'fillloop')][2] for r in rs) - min(r[(1, 'fillloop')][2] for r in rs) - min(bld(r) for r in rs)
    return 0.48553 * (1 - dl / (485.53 * sc))
delta = (mn('payloop', 0) - mn('payloop', 1)) + (mn('fillloop', 0) - mn('fillloop', 1)) - mn('build', 1)
print(f'尺度（測りの旧 PAC ns÷今の単価 105.54 ns）= {scale:.5f}')
print(f'正味の差 Δ（払い＋充足−配列を作る）= {delta:.3f} ns/件（生産者×月）')
r = 1 - delta / (485.53 * scale)
print(f'新÷旧 = {r:.5f}・新しい単価 = 0.48553×新÷旧 = {0.48553*r:.5f}（今 0.45349・差 {(0.48553*r/0.45349-1)*100:+.2f}%）')
print('走りごとの単価（各回の値だけで組む）：' + ' '.join(f'{unit([r]):.5f}' for r in reals))
if aa:
    print('A/A（旧と旧）ラベル 1÷ラベル 0：' + ' '.join(f"{k}={aa[(1,k)][2]/aa[(0,k)][2]:.4f}" for k in ('pac', 'payloop', 'fillloop')))
if dup:
    print('旧の充足の周を 2 回（ラベル 1）：' + ' '.join(f"{k}={dup[(1,k)][2]/dup[(0,k)][2]:.4f}" for k in ('pac', 'payloop', 'fillloop')))
