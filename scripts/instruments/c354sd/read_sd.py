"""(2277) c354sd 兵士の死と志願の席の読み手（事前登録 measurements/m2277_20261225_prereg_sd.txt の [4]）。
使い方：python -I -X utf8 read_sd.py <基線の M の生> <新しい M の生> <種の始め> <本数> [<基線の S11 の生> <新しい S11 の生> <種の始め> <本数>]
判定は渡した全ての種をまとめて 1 回（M と S11 を渡せば 20 種）。組ごとの値は並べて印字するだけ。止める線が 1 本でも破れるか、読めない生なら終了 1。
S1 主食の産出（region_s の stapleProducedPerMonth の世界の和・年の終わり・10 年ごと・基線の同じ種との比の中央）が 0.95 未満
S2 清・マラータ同盟・イギリスの、志願制で平時の行の〈兵の和÷席の和〉（admrule_s・1860〜1899 年・四半期ごとの国は重み 1、年ごとの国は重み 4・40 四半期に届かない種は数えない）の、同じ種の基線との比の中央が 0.5 未満の国が 2 つ以上
S3 1860 年以後の 10 年ごとの、世界の兵の 60 歳以上の割合（sf_s の soldierElder60K÷admrule_s の soldierK・年の終わり）の中央が 0.25 超
S4 clsflow_s の sizeK・deathsK・birthsK・deathsFamineK に非有限か負（−1e-9 より小さい）が 1 件以上
   S1 と S3 は、1 つの種でも値が読めない（非有限の）年代があれば破れに数える（飛ばさない）
S5 popclose_s の |residualClosedK|÷prevPopulationK が 1e-6 を超える行が 1 件以上"""
import collections, math, multiprocessing, os, statistics as st, sys
TRI = ('清', 'マラータ同盟', 'イギリス'); REC = TRI + ('アメリカ', '日本', 'フランス', 'ロシア', 'オスマン')

def rows(path, cols):
    with open(path, encoding='utf-8-sig') as f:
        ix = None
        for l in f:
            if l[0] == '#': continue
            c = l.rstrip('\n').split('\t')
            if ix is None: ix = [c.index(k) for k in cols]; continue
            yield [c[i] for i in ix]

def num(x):
    try: return float(x)
    except ValueError: return math.nan

def one(a):
    d, s = a; V = collections.defaultdict(float); f = lambda t: f'{d}/{t}_s{s}.tsv'; law = {}
    for q, n, l, y, sk, real in rows(f('nation'), ('quarter', 'nation', 'conscriptionLaw', 'year', 'soldierK', 'realGdpPerYear')):
        law[q, n] = l; dec = int(y) // 10 * 10
        if num(real) == num(real): V['real', dec] += num(real)
        V['sol', dec] += num(sk); V['solN', dec, n] += num(sk); V['nq', dec, n] += 1
    quarterly = collections.Counter(n for q, n in rows(f('admrule'), ('quarter', 'nation')))
    for q, y, n, seat, sol, war in rows(f('admrule'), ('quarter', 'year', 'nation', 'seatsK', 'soldierK', 'atWarFlag')):
        q, y = int(q), int(y); dec = y // 10 * 10
        if q % 4 == 3: V['wsol', dec] += num(sol)
        if war == '0' and (str(q), n) in law:
            k = 1 if q % 4 != 3 or quarterly[n] > 400 else 4; v = law[str(q), n] == '0'
            V['Psol', dec, n] += k * num(sol); V['Pseat', dec, n] += k * num(seat)
            if v: V['Vsol', dec, n] += k * num(sol); V['Vseat', dec, n] += k * num(seat); V['Vn', dec, n] += k
    for q, y, e in rows(f('sf'), ('quarter', 'year', 'soldierElder60K')):
        if int(q) % 4 == 3: V['w60', int(y) // 10 * 10] += num(e)
    for q, y, m in rows(f('region'), ('quarter', 'year', 'stapleProducedPerMonth')):
        if int(q) % 4 == 3: V['staple', int(y) // 10 * 10] += num(m)
    for q, y, cn, sz, b, dt, fd, mi, di in rows(f('clsflow'), ('quarter', 'year', 'className', 'sizeK', 'birthsK', 'deathsK', 'deathsFamineK', 'moveInK', 'draftInK')):
        x = [num(z) for z in (sz, b, dt, fd)]
        if any(not math.isfinite(z) or z < -1e-9 for z in x): V['bad'] += 1; continue
        if int(q) < 0: continue
        dec = int(y) // 10 * 10; g = 'S' if cn == '兵士' else 'M'
        V[g + 'size', dec] += x[0]; V[g + 'births', dec] += x[1]; V[g + 'deaths', dec] += x[2]; V[g + 'famine', dec] += num(fd); V[g + 'in', dec] += num(mi); V[g + 'draft', dec] += num(di)
    for fr, r, b in rows(f('popclose'), ('fresh', 'residualClosedK', 'prevPopulationK')):
        if fr == '1': continue   # 前の四半期の末が無い州（計器の定義で残差が無い）
        r, b = num(r), num(b)
        if r != r or b != b: V['pcUnread'] += 1; continue
        V['pcRows'] += 1
        if b > 0: V['pcMax'] = max(V['pcMax'], abs(r) / b); V['pcOver'] += abs(r) / b > 1e-6
    sav = {}
    for t, y, n, cn, sz, sv in rows(f('class'), ('time', 'year', 'nation', 'className', 'sizeK', 'savingsStock')):
        if t[0] == 'q' and cn in ('兵士', '農民') and num(sz) > 1e-6: a = sav.setdefault((int(y) // 10 * 10, n), [0, 0, 0, 0]); i = 0 if cn == '兵士' else 2; a[i] += num(sv); a[i + 1] += num(sz)
    for dec in {k[0] for k in sav}:
        r = [a[0] / a[1] / (a[2] / a[3]) for (dd, n), a in sav.items() if dd == dec and a[1] and a[2] > 0]
        if r: V['savratio', dec] = st.median(r); V['savN', dec] = len(r); V['sav10', dec] = sum(z > 10 for z in r)
    return dict(V)

def med(x): x = [v for v in x if v == v]; return st.median(x) if x else math.nan
def rat(a, b): return a / b if b else math.nan
DEC = range(1780, 1950, 10)
def un(r): return [d for d in DEC if not all(math.isfinite(v) for v in r[d])]   # 読めない値のある年代

def report(tag, B, A, verdict):
    g = lambda v, k: v.get(k, 0.0); out = []
    def line(nm, key, f=lambda v, d, key: g(v, (key, d))):
        r = {d: [rat(f(a, d, key), f(b, d, key)) for b, a in zip(B, A)] for d in DEC}
        print(f'{tag} {nm}（基線の同じ種との比の中央・括弧は最小と最大） ' + ' '.join(f'{d}:{med(r[d]):.3f}({min(r[d]):.2f}-{max(r[d]):.2f})' for d in DEC)); return r
    r = line('主食の産出', 'staple'); lo = min((med(r[d]), d) for d in DEC if d not in un(r)) if len(un(r)) < len(DEC) else (math.nan, 0); out.append(('S1 主食の産出の 10 年ごとの中央の最小', lo[0], f'{lo[1]} 年代・読めない年代 {len(un(r))}', not lo[0] >= 0.95 or bool(un(r))))
    P = range(1860, 1900, 10); low = []
    for nat in REC:
        q = lambda v: (sum(g(v, ('Vsol', d, nat)) for d in P), sum(g(v, ('Vseat', d, nat)) for d in P), sum(g(v, ('Vn', d, nat)) for d in P)); x = []
        for b, a in zip(B, A):
            qb, qa = q(b), q(a)
            if min(qb[2], qa[2]) >= 40: x.append(rat(rat(*qa[:2]), rat(*qb[:2])))
        m = med(x); print(f'{tag} 志願制・平時 1860〜99 年の〈兵÷席〉の比 {nat} 種 {len(x)} 中央 {m:.3f} ' + ' '.join(f'{v:.2f}' for v in x))
        if nat in TRI: low.append((nat, m))
    out.append(('S2 0.5 を割る国の数', sum(m < 0.5 for _, m in low), ' '.join(f'{a} {m:.3f}' for a, m in low), sum(m < 0.5 for _, m in low) >= 2 or sum(m != m for _, m in low) >= 2))
    sh = {d: [rat(g(a, ('w60', d)), g(a, ('wsol', d))) for a in A] for d in DEC}; sb = {d: med([rat(g(b, ('w60', d)), g(b, ('wsol', d))) for b in B]) for d in DEC}
    print(f'{tag} 世界の兵の 60 歳以上（中央・括弧は最大の種・矢印の左は基線） ' + ' '.join(f'{d}:{sb[d]:.3f}→{med(sh[d]):.3f}({max(sh[d]):.3f})' for d in DEC))
    ok = [d for d in DEC if d >= 1860 and d not in un(sh)]; hi = max((med(sh[d]), d) for d in ok) if ok else (math.nan, 0); out.append(('S3 1860 年以後の兵の 60 歳以上の最大', hi[0], f'{hi[1]} 年代・読めない年代 {len(un(sh))}', not hi[0] <= 0.25 or bool(un(sh))))
    out.append(('S4 非有限か負の行', sum(g(a, 'bad') for a in A), '', sum(g(a, 'bad') for a in A) > 0))
    out.append(('S5 閉じた残差の超え', sum(g(a, 'pcOver') + g(a, 'pcUnread') for a in A), f"行 {sum(g(a, 'pcRows') for a in A):.0f}・最大 {max(g(a, 'pcMax') for a in A):.1e}", sum(g(a, 'pcOver') + g(a, 'pcUnread') for a in A) > 0 or not all(g(a, 'pcRows') for a in A)))
    if not verdict: tail(tag, out); return False
    line('実質の産出', 'real'); line('兵の数', 'sol'); line('民の平常の死', 'Mdeaths'); line('民の出生', 'Mbirths'); line('民の人数', 'Msize')
    for nm, k in (('兵の平常の死÷兵（年）', 'Sdeaths'), ('志願の入り÷兵（年）', 'Sin'), ('徴募の入り÷兵（年）', 'Sdraft')):
        print(f'{tag} 記録 {nm} ' + ' '.join(f"{d}:{med([rat(4 * g(b, (k, d)), g(b, ('Ssize', d))) for b in B]):.4f}→{med([rat(4 * g(a, (k, d)), g(a, ('Ssize', d))) for a in A]):.4f}" for d in DEC))
    print(f'{tag} 記録 兵 1 人÷農民 1 人の貯蓄（国ごとの比の中央の国） ' + ' '.join(f"{d}:{med([g(b, ('savratio', d)) or math.nan for b in B]):.2f}→{med([g(a, ('savratio', d)) or math.nan for a in A]):.2f}" for d in DEC))
    print(f'{tag} 記録 兵 1 人÷農民 1 人の貯蓄が 10 倍を超える国の割合（全ての種の国の数の和で割る） ' + ' '.join(f"{d}:{rat(sum(g(b, ('sav10', d)) for b in B), sum(g(b, ('savN', d)) for b in B)):.2f}→{rat(sum(g(a, ('sav10', d)) for a in A), sum(g(a, ('savN', d)) for a in A)):.2f}" for d in DEC))
    for nat in REC:
        q = lambda v, d: rat(g(v, ('Psol', d, nat)), g(v, ('Pseat', d, nat)))
        print(f'{tag} 記録 平時の〈兵÷席〉（全ての法） {nat} ' + ' '.join(f'{d}:{med([q(b, d) for b in B]):.2f}→{med([q(a, d) for a in A]):.2f}' for d in DEC))
    return tail(tag, out)

def tail(tag, out):
    for nm, v, note, bad in out: print(f"判定 {tag} {nm} {v:.4g} {note} {'★破れ' if bad else '破れず'}")
    return any(o[3] for o in out)

if __name__ == '__main__':
    a = sys.argv[1:]; sets = [(a[i], a[i + 1], int(a[i + 2]), int(a[i + 3])) for i in range(0, len(a), 4)]
    jobs = [(d, s) for b, n, s0, k in sets for d in (b, n) for s in range(s0, s0 + k)]
    with multiprocessing.Pool(int(os.environ.get('P', '6'))) as pool: R = dict(zip(jobs, pool.map(one, jobs, 1)))
    B = [[R[b, s] for s in range(s0, s0 + k)] for b, n, s0, k in sets]; A = [[R[n, s] for s in range(s0, s0 + k)] for b, n, s0, k in sets]
    if len(sets) > 1:
        for i, (b, n, s0, k) in enumerate(sets): report(f'種{s0}〜{s0 + k - 1}', B[i], A[i], False)
    broke = report('全ての種', sum(B, []), sum(A, []), True)
    print('止める線', '★破れ' if broke else '破れず'); sys.exit(1 if broke else 0)
