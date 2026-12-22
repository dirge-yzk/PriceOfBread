# (2210) c340lb 世界の門 W1 と、行ごとの〈新÷旧〉の能力の比を、新しい生の lwk_s だけから読む。
# 使い方：python -I -X utf8 read_lb.py <生のフォルダ> [出力]   種は lwk_s<種>.tsv の在る物全部。
# W1＝initialWorkEngineIndex（エンジンが割った基準）が役割ごとに 1 つの値（1・2＝0.3908573、4＝0.59105482・±1e-9）。
# (2210 後半) W1 は〈実装が世界に入った確かめ〉（列は実装が入れば必ず 1 つの値）。最後の 2 行が判定：止める線は農民 1%・技師 1e-6（比は 6 桁に丸めて読む）、役割 1・2・4 の行が全部在る事も W1 の条件。
# 比＝initialWorkNewShadowIndex（計器が最初に見た月の働き手＝旧の規則の割る数）÷initialWorkEngineIndex。農民が 1 から 1% より離れるか、技師が 1 でなければ式の間違い。
import sys, os, re, multiprocessing as mp
from collections import Counter
WANT = {1: 0.3908573, 2: 0.3908573, 4: 0.59105482}
def one(p):
    v, q = Counter(), Counter()
    with open(p, encoding='utf-8') as fh:
        h = fh.readline().rstrip('\n').split('\t'); ir, ie, io = (h.index(k) for k in ('role', 'initialWorkEngineIndex', 'initialWorkNewShadowIndex'))
        for ln in fh:
            c = ln.rstrip('\n').split('\t'); r = int(c[ir]); v[(r, c[ie])] += 1; q[(r, round(float(c[io]) / float(c[ie]), 6))] += 1
    return v, q
if __name__ == '__main__':
    d = sys.argv[1]; fs = sorted((f for f in os.listdir(d) if re.fullmatch(r'lwk_s\d+\.tsv', f)), key=lambda f: int(f[5:-4]))
    V, Q = Counter(), Counter()
    with mp.Pool(5) as p:
        for v, q in p.imap_unordered(one, [os.path.join(d, f) for f in fs]): V += v; Q += q
    o = [f'種の数 {len(fs)}', '役割\t行\t基準の値の数\t基準の値（多い順に 3 つ）\t新÷旧 最小\t中央\t最大']; ok = bool(fs) and set(WANT) <= {k[0] for k in V}; stop = []
    for r in sorted({k[0] for k in V}):
        vals = [(x, n) for (rr, x), n in V.most_common() if rr == r]; N = sum(n for _, n in vals); a = sorted((x, n) for (rr, x), n in Q.items() if rr == r)
        c = 0; med = None
        for x, n in a:
            c += n
            if med is None and c * 2 >= N: med = x
        o.append(f'{r}\t{N}\t{len(vals)}\t' + '・'.join(x for x, _ in vals[:3]) + f'\t{a[0][0]:.6f}\t{med:.6f}\t{a[-1][0]:.6f}')
        ok &= r not in WANT or (len(vals) == 1 and abs(float(vals[0][0]) - WANT[r]) <= 1e-9)
        if r == 2 and (a[0][0] < 0.99 or a[-1][0] > 1.01): stop.append('農民の比が 1 から 1% より離れた')
        if r == 4 and (abs(a[0][0] - 1) > 1e-6 or abs(a[-1][0] - 1) > 1e-6): stop.append('技師の比が 1 でない')
    o.append('止める線：' + ('・'.join(stop) if stop else '無し' if set(WANT) <= {k[0] for k in V} else '読めない（役割の行が欠けている）')); o.append('W1（実装が入った確かめ）：' + ('満たす' if ok else '破れ')); s = '\n'.join(o) + '\n'; print(s, end='')
    if len(sys.argv) > 2: open(sys.argv[2], 'wb').write(s.encode('utf-8'))
