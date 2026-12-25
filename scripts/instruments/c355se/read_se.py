"""(2282) c355se 死んだ兵の遺産の読み手（事前登録 measurements/m2282_20261225_prereg_se.txt の [4]）。
使い方：python -I -X utf8 read_se.py <基線の M の生> <新しい M の生> <種の始め> <本数> [<基線の S11 の生> <新しい S11 の生> <種の始め> <本数>]
判定は渡した全ての種をまとめて 1 回。止める線が 1 本でも破れるか、読めない生なら終了 1。
E1 clsflow_s の人数の列に非有限か負（−1e-9 より小さい）・popclose_s の |residualClosedK|÷prevPopulationK が 1e-6 超え、が 1 件以上
E2 遺産の会計（clsflow_s の兵士の行・本番の四半期）。4 つのどれかが 1 件以上。列が無い生も破れ：
   和＝|死者の分−税−移した額| が 死者の分×(1e-9＋1e-12×層の人数÷死者) を超える／残り＝estateSurvivorGapMax が 1e-9 超え／
   届き＝estateDeadK が deathsK＋deathsFamineK より 兵の人数の 1e-9 倍を超えて少ない／空＝数えるべき死者が居るのに税も移した額も 0
E3 主食の産出（region_s・年の終わり・10 年ごと・同じ種の基線との比の中央）が 0.95 未満
E5 清・マラータ同盟・イギリスの、志願制で平時の〈兵の和÷席の和〉（1860〜99 年）の比の中央が 0.5 未満の国が 2 つ以上
E3・E5・閉じた残差の畳み方は c354sd/read_sd.py と同じ関数を使う。空洞化と走り切らない試合（E4）は合流の止める線の道具が読む。残りの行は記録だけ。"""
import collections, math, multiprocessing, os, statistics as st, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'c354sd'))
import read_sd as sd
from read_sd import med, num, rat, rows
EST = ('estateDeadSav', 'estateTaxPaid', 'estateMoved', 'estateSurvivorGapMax', 'estateDeadK', 'estateSkipK')
RICH = ('スペイン', 'ポルトガル', '日本', '清', 'イギリス', 'フランス', 'ロシア')
NINE = ('イギリス', '清', 'フランス', 'オーストリア', 'プロイセン', 'ロシア', 'オスマン', '日本', 'アメリカ')
PER = ((1780, 1850), (1850, 1910), (1910, 1950))

def one(a):
    d, s = a; V = collections.defaultdict(float, sd.one(a)); f = lambda t: f'{d}/{t}_s{s}.tsv'
    with open(f('clsflow'), encoding='utf-8-sig') as h: head = next(l for l in h if l[0] != '#').rstrip('\n').split('\t')
    V['cols'] = float(all(c in head for c in EST))
    if V['cols']:
        for q, y, n, cn, sz, dk, fk, sav, tax, mov, gap, ek, sk in rows(f('clsflow'), ('quarter', 'year', 'nation', 'className', 'sizeK', 'deathsK', 'deathsFamineK') + EST):
            if cn != '兵士' or int(q) < 0: continue
            sz, dk, fk, sav, tax, mov, gap, ek, sk = map(num, (sz, dk, fk, sav, tax, mov, gap, ek, sk)); t = 1e-9 * max(sz, 1e-6); dec = int(y) // 10 * 10
            V['rows'] += 1; V['paid'] += tax > 0; V['moved'] += mov > 0; V['skip'] += sk; V['dead'] += ek; V['over'] += max(0.0, ek - dk - fk)
            V['xSum'] += not abs(sav - tax - mov) <= sav * (1e-9 + (1e-12 * max(sz, ek) / ek if ek > 0 else 0)); V['xGap'] += not gap <= 1e-9
            V['xMiss'] += not ek >= dk + fk - t; V['xIdle'] += not (ek - sk <= t or tax > 0 or mov > 0)
            V['deadSav', n, dec] += sav
    last = {}
    for q, y, n, real, fill in rows(f('nation'), ('quarter', 'year', 'nation', 'realGdpPerYear', 'supplyFillShare')):
        dec = int(y) // 10 * 10; r, u = num(real), num(fill); last.setdefault(int(q), set()).add(n)
        if r == r: V['real', n, dec] += r
        if u == u: V['fill', n, dec] += u; V['fillN', n, dec] += 1
    V['nations'] = len(last[max(last)]); V['lastQ'] = max(last)
    for q, y, x in rows(f('region'), ('quarter', 'year', 'foodFillShare')):
        if int(q) % 4 == 3 and num(x) < 0.9: V['hungry', int(y) // 10 * 10] += 0.1   # 1 年あたりの州の数（10 年の平均）
    for t, y, n, cn, sv in rows(f('class'), ('time', 'year', 'nation', 'className', 'savingsStock')):
        if t[0] == 'q' and cn in ('兵士', '農民') and int(y) >= 1880 and num(sv) == num(sv): V['sav', cn, n] += num(sv)
    return dict(V)

def judge(tag, B, A):
    g = lambda v, k: v.get(k, 0.0); out = []
    bad = sum(g(a, 'bad') for a in A); pc = sum(g(a, 'pcOver') + g(a, 'pcUnread') for a in A)
    out.append(('E1 非有限か負の行・閉じた残差の超え', f'{bad:.0f}・{pc:.0f}', bad > 0 or pc > 0 or not all(g(a, 'pcRows') for a in A)))
    x = {k: sum(g(a, k) for a in A) for k in ('xSum', 'xGap', 'xMiss', 'xIdle')}; have = all(g(a, 'cols') and g(a, 'rows') for a in A)
    out.append(('E2 遺産の会計（和・残り・届き・空）', ' '.join(f'{v:.0f}' for v in x.values()) + f"・兵の行 {sum(g(a, 'rows') for a in A):.0f}" if have else '列が無い', not have or any(x.values())))
    r = {d: [rat(g(a, ('staple', d)), g(b, ('staple', d))) for b, a in zip(B, A)] for d in sd.DEC}; un = sd.un(r); m = {d: med(r[d]) for d in sd.DEC}
    print(f'{tag} 主食の産出の比の中央 ' + ' '.join(f'{d}:{m[d]:.3f}' for d in sd.DEC))
    out.append(('E3 主食の産出の 10 年ごとの中央の最小', f'{min(m.values()):.3f}・読めない年代 {len(un)}', bool(un) or not min(m.values()) >= 0.95))
    low = []
    for n in sd.TRI:
        q = lambda v: [sum(g(v, (k, d, n)) for d in range(1860, 1900, 10)) for k in ('Vsol', 'Vseat', 'Vn')]
        low.append((n, med([rat(rat(*q(a)[:2]), rat(*q(b)[:2])) for b, a in zip(B, A) if min(q(a)[2], q(b)[2]) >= 40])))
    out.append(('E5 兵÷席の比', ' '.join(f'{n} {v:.3f}' for n, v in low), sum(not v >= 0.5 for _, v in low) >= 2))
    for nm, v, b in out: print(f"判定 {tag} {nm} {v} {'★破れ' if b else '破れず'}")
    return any(o[2] for o in out)

def record(tag, B, A):
    g = lambda v, k: v.get(k, 0.0); two = lambda f: f'{med([f(b) for b in B]):.3g}→{med([f(a) for a in A]):.3g}'
    for n in NINE:
        o = []
        for a0, b0 in PER:
            s = lambda v: sum(g(v, ('real', n, d)) for d in range(a0, b0, 10)); r = [rat(s(a), s(b)) for b, a in zip(B, A)]; r = [z for z in r if z == z and z > 0]
            o.append(f'{a0}〜{b0 - 1}:{med(r):.3f}（1 未満 {sum(z < 1 for z in r)}/{len(r)}）')
        print(f'{tag} 記録 実質の産出の同じ種との比 {n} ' + ' '.join(o))
    for n in RICH:
        t = lambda v: rat(g(v, ('sav', '兵士', n)), g(v, ('sav', '農民', n))); L = range(1880, 1950, 10); u = lambda v: rat(sum(g(v, ('fill', n, d)) for d in L), sum(g(v, ('fillN', n, d)) for d in L))
        print(f'{tag} 記録 1880〜1949 年 {n} 貯蓄の総額 兵÷農民 {two(t)}・種ごとの比の中央 {med([rat(t(a), t(b)) for b, a in zip(B, A)]):.3f}・国の全ての層の必需の充足 {two(u)}')
    print(f'{tag} 記録 兵 1 人÷農民 1 人の貯蓄（中央の国） ' + ' '.join(f"{d}:{two(lambda v: g(v, ('savratio', d)) or math.nan)}" for d in sd.DEC))
    print(f'{tag} 記録 同じ比が 10 倍を超える国の割合 ' + ' '.join(f"{d}:{rat(sum(g(b, ('sav10', d)) for b in B), sum(g(b, ('savN', d)) for b in B)):.2f}→{rat(sum(g(a, ('sav10', d)) for a in A), sum(g(a, ('savN', d)) for a in A)):.2f}" for d in sd.DEC))
    print(f'{tag} 記録 食の充足が 0.9 を切る州の数（年の終わり・10 年の平均・種の中央） ' + ' '.join(f"{d}:{two(lambda v: g(v, ('hungry', d)))}" for d in sd.DEC))
    print(f"{tag} 記録 終わりの国の数 {two(lambda v: g(v, 'nations'))}・種ごと " + ' '.join(f"{g(b, 'nations'):.0f}→{g(a, 'nations'):.0f}" for b, a in zip(B, A)) + '・最後の四半期 ' + ' '.join(f"{g(a, 'lastQ'):.0f}" for a in A))
    print(f"{tag} 記録 決済に届いた兵の死者 {sum(g(a, 'dead') for a in A):.1f} 千人（遠征などの上乗せ {sum(g(a, 'over') for a in A):.2f}・額に数えない {sum(g(a, 'skip') for a in A):.2f}）・税のある行 {sum(g(a, 'paid') for a in A):.0f}・移した額のある行 {sum(g(a, 'moved') for a in A):.0f}")

if __name__ == '__main__':
    a = sys.argv[1:]; pairs = []   # 組＝（基線の生・種）と（新しい生・種）
    for i in range(0, len(a), 4):
        sb, _, sn = a[i + 2].partition('/')   # 効きの無い組を作る時だけ「基線の種/新しい側の種」と書く（同じ種の組でない）
        pairs += [((a[i], int(sb) + j), (a[i + 1], int(sn or sb) + j)) for j in range(int(a[i + 3]))]
    jobs = sorted({x for p in pairs for x in p})
    with multiprocessing.Pool(int(os.environ.get('P', '6'))) as pool: R = dict(zip(jobs, pool.map(one, jobs, 1)))
    B = [R[b] for b, _ in pairs]; A = [R[n] for _, n in pairs]
    record('全ての種', B, A); broke = judge('全ての種', B, A)
    print('止める線', '★破れ' if broke else '破れず'); sys.exit(1 if broke else 0)
