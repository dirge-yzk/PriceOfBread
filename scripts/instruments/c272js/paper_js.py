# (1931) c272js 紙の台本：株式会社の 1.6 倍を消した時の民間の建設の額の予言（基線の生から）と、腕の生を受けた時の比べ。
# 使い方：python -I -X utf8 paper_js.py <基線の生> [<腕の生>] [種の起点=1] [種の数=10]
# 読む表：capvan_s<種>.tsv（列 cnBuilt・cnLostJoint〔基線だけ・腕では消えた列〕）と nation_s<種>.tsv（nominalGdpPerYear・nationUid）。
# 予言（基線だけで出す）＝(cnBuilt+cnLostJoint)÷cnBuilt＝望みを 1/1.6 にして予算と比べ直した建つ額の比（州×月の min(望み, 予算)・値段と配給は止めた静的な見積もり）。
# 記録（腕があるとき）＝1850〜1913 年の民間の建設÷名目 GDP の 腕÷基線（門にしない・作者 2026-11-16 ①）。
import sys, os, csv
from collections import defaultdict

def rd(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        ix = {n: i for i, n in enumerate(h)}
        return ix, list(r)

def fnum(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except ValueError:
        return 0.0

PERIODS = [(1783, 1799), (1800, 1849), (1850, 1913), (1914, 1950)]

def per(y):
    for a, b in PERIODS:
        if a <= y <= b: return (a, b)
    return None

def load(d, seed):
    ix, rows = rd(os.path.join(d, f'capvan_s{seed}.tsv'))
    built = defaultdict(float); lost = defaultdict(float); natb = defaultdict(float)
    has_lost = 'cnLostJoint' in ix
    for r in rows:
        y = int(r[ix['year']]); p = per(y)
        if p is None: continue
        b = fnum(r[ix['cnBuilt']]); built[p] += b
        if p == (1850, 1913): natb[r[ix['nationUid']]] += b
        if has_lost: lost[p] += fnum(r[ix['cnLostJoint']])
    nx, nrows = rd(os.path.join(d, f'nation_s{seed}.tsv'))
    gdp = defaultdict(float)
    for r in nrows:
        y = int(r[nx['year']])
        if 1850 <= y <= 1913: gdp[r[nx['nationUid']]] += fnum(r[nx['nominalGdpPerYear']]) / 4.0
    return built, lost, has_lost, natb, gdp

def main():
    base = sys.argv[1]; arm = sys.argv[2] if len(sys.argv) > 2 and sys.argv[2] != '-' else None
    s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1; ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    print(f'基線 {base}  腕 {arm}  種 {s0}〜{s0 + ns - 1}')
    print('種\t期間\t基線の建った額\t1.6 倍で増えた分(cnLostJoint)\t予言の比(建つ額 新÷旧)' + ('\t腕の建った額\t腕÷基線' if arm else ''))
    agg = defaultdict(lambda: [0.0, 0.0, 0.0])
    rec = []
    for s in range(s0, s0 + ns):
        if not os.path.exists(os.path.join(base, f'capvan_s{s}.tsv')):
            print(f'{s}\t表が無い'); continue
        b, l, hl, nb, g = load(base, s)
        a = load(arm, s) if arm and os.path.exists(os.path.join(arm, f'capvan_s{s}.tsv')) else None
        for p in PERIODS:
            pr = (b[p] + l[p]) / b[p] if b[p] > 0 else float('nan')
            agg[p][0] += b[p]; agg[p][1] += l[p]
            line = f'{s}\t{p[0]}-{p[1]}\t{b[p]:.4g}\t{l[p]:.4g}\t{pr:.4f}'
            if a:
                agg[p][2] += a[0][p]
                line += f'\t{a[0][p]:.4g}\t{(a[0][p] / b[p] if b[p] > 0 else float("nan")):.4f}'
            print(line)
        # 記録：1850〜1913 年の民間の建設÷名目 GDP（国の和）
        bb = sum(nb.values()); bg = sum(g.values())
        if a:
            ab = sum(a[3].values()); ag = sum(a[4].values())
            rec.append((s, bb / bg if bg > 0 else float('nan'), ab / ag if ag > 0 else float('nan')))
        else:
            rec.append((s, bb / bg if bg > 0 else float('nan'), float('nan')))
    print('合計\t期間\t基線の建った額\t増えた分\t予言の比' + ('\t腕の建った額\t腕÷基線' if arm else ''))
    for p in PERIODS:
        b, l, a = agg[p]
        line = f'計\t{p[0]}-{p[1]}\t{b:.4g}\t{l:.4g}\t{((b + l) / b if b > 0 else float("nan")):.4f}'
        if arm: line += f'\t{a:.4g}\t{(a / b if b > 0 else float("nan")):.4f}'
        print(line)
    print('記録（門にしない）：1850〜1913 年の民間の建設÷名目 GDP（種ごと）\t基線\t腕\t腕÷基線')
    for s, x, y in rec:
        print(f'{s}\t{x:.5f}\t{y:.5f}\t{(y / x if x > 0 and y == y else float("nan")):.4f}')

if __name__ == '__main__':
    main()
