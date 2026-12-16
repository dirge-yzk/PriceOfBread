# -*- coding: utf-8 -*-
"""(1939) 線ロ〈需要の値段の因子の下の留め PriceFactorMin を消す〉の止める線の紙の台本。

使い方（合流が M と S11 にそのまま掛ける）:
  python -I -X utf8 scripts/instruments/c274pf/stop_pf.py --base <基線の生> --arm <腕の生> \
      [--base-seeds 1-10] [--arm-seeds 1-10] [--out <出力.txt>]
  例：M   --base D:/PoB_work/keep_1934/base_ins --arm <M の生>  （種 1-10）
      S11 --base E:/PoB_work/keep_1938/a11 --base-seeds 11-20 --arm <S11 の生> --arm-seeds 11-20

読む表（計器つきの帯の生・<表>_s<種>.tsv）: pband_s・satneeds_s・pop_s・reform_s・dcont_s・nation_s。
エンジンの関数は呼ばない。数は全て表の列から自分で組む。

止める線と記録（事前登録 measurements/m1939_20261216_prereg_pf.txt と同じ数・結果の後に変えない）:
  腕の前の反証の後の追記（07f97dff8 の次のコミット・腕の前）：S1・S2 は〈記録〉へ下げた（作者 2026-11-16 ①＝基線の幅の内か外かは
  門にしない）。止める線はこの台本では S3（対照つき）と S5（史実の桁の線）だけ。S4 は記録の行を足した（止める数は変えない）。
  〈記録〉S1 財の値段：本国の州の中央値 ln(値段÷(参照×物価)) の P50（pband_s）を国×10 年で平均し、
     腕の種の中央値が基線の種の [最小, 最大] の外に出た国×10 年が、その財の国×10 年の 1/4 を超えたら〈動いた財〉。
     動いた財が 10 を超えたら止める。
  〈記録〉S2 食の充足（satneeds foodFillLastMonth）・死亡率（pop_s の国の行 cdrPerMille）・識字（reform literacyShare）：
     国×10 年（人口 100 万以上の国）で、腕の種の中央値が基線の幅の上の外・下の外に出た割合を側ごとに数え、
     どちらかの側で 1/4 を超えたら止める。不満度の最大の国（dcont discontentMeanShare の四半期ごとの国の最大）は
     10 年ごとに同じ数え方。
  S3 物価 2.5 倍超（nation_s priceLevel）の腕の国×四半期で、日用品の充足（satneeds dailyFill）が
     基線の同じ国×10 年の全ての種と四半期の最小を下回る割合が 1/2 を超え、かつその国×四半期が 20 以上なら止める
     （当たったら保留にして作者に聞く＝貨幣錯覚の判断・反証 §9 問 2）。
     追記の対照：同じ腕の物価 1.5 倍以下の国×四半期でも同じ割合を数え、物価 2.5 倍超の側の割合がそれより 0.25 以上
     大きい時だけ止める（日用品の欲しい量が物価に関係なく一様に減る形を、貨幣錯覚と取り違えない）。
  S4 財の安全網：pband_s の bandHitMonths（|ln(値段÷(参照×物価))| が安全網の幅の半分を超えた州×月・上下の合計）の
     全ての国×財×年の和（種の中央値）が、基線の 2 倍を超えるか 1/2 を下回ったら止める。
     追記の記録：紙の予言の 10 財だけの和を別の行に出す（止める数は変えない）。
  S5 史実の桁の線（作者 2026-11-16 ①の〈史実の桁の線（10 倍）〉）：一人あたりの需要（pband_s demandQtyYear の国の和
     ÷ satneeds popK の 10 年の平均）の 1800 年代→1890 年代の伸び（種の中央値）。史実の伸びの下側の桁を 3 倍とし
     （イギリスの茶・アメリカのコーヒー・イギリスのチョコレート＝事前登録の追記の出典）、腕の伸びがその 1/10（0.3）を
     下回り、かつ基線の伸びが 0.3 以上（この線が原因と読める）なら止める。キニーネは記録だけ（分母の史実が無い）。
"""
import argparse, csv, math, os, statistics, sys
from collections import defaultdict

csv.field_size_limit(1 << 30)


def seeds_of(s):
    a, b = s.split('-') if '-' in s else (s, s)
    return list(range(int(a), int(b) + 1))


def rows(d, table, seed):
    p = os.path.join(d, f'{table}_s{seed}.tsv')
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        head = next(r)
        ix = {h: i for i, h in enumerate(head)}
        for row in r:
            yield ix, row


def fnum(x):
    try:
        v = float(x)
    except ValueError:
        return None
    return v if math.isfinite(v) else None


def decade(y):
    return (int(y) // 10) * 10


def mean_cells(d, table, seed, keyf, valcol, filt=None):
    acc = defaultdict(lambda: [0.0, 0])
    for ix, row in rows(d, table, seed):
        if filt and not filt(ix, row):
            continue
        v = fnum(row[ix[valcol]])
        if v is None:
            continue
        k = keyf(ix, row)
        a = acc[k]; a[0] += v; a[1] += 1
    return {k: a[0] / a[1] for k, a in acc.items() if a[1] > 0}


def big_nations(d, seed):
    acc = defaultdict(lambda: [0.0, 0])
    for ix, row in rows(d, 'satneeds', seed):
        v = fnum(row[ix['popK']])
        if v is None:
            continue
        k = (row[ix['nation']], decade(row[ix['year']]))
        acc[k][0] += v; acc[k][1] += 1
    return {k for k, a in acc.items() if a[1] and a[0] / a[1] >= 1000.0}


def outside(base, arm):
    """base/arm: {seed: {cell: value}}。両方の全ての種に値がある cell だけ。返り値 (n, 上の外, 下の外, 外の cell の集合)。"""
    cells = None
    for m in list(base.values()) + list(arm.values()):
        cells = set(m) if cells is None else cells & set(m)
    n = up = dn = 0
    out = set()
    for c in sorted(cells or []):
        bv = [m[c] for m in base.values()]
        av = statistics.median([m[c] for m in arm.values()])
        n += 1
        if av > max(bv):
            up += 1; out.add(c)
        elif av < min(bv):
            dn += 1; out.add(c)
    return n, up, dn, out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--base', required=True)
    ap.add_argument('--arm', required=True)
    ap.add_argument('--base-seeds', default='1-10')
    ap.add_argument('--arm-seeds', default='1-10')
    ap.add_argument('--out')
    a = ap.parse_args()
    bs, as_ = seeds_of(a.base_seeds), seeds_of(a.arm_seeds)
    lines = []
    say = lines.append
    say(f'# stop_pf base={a.base} seeds={a.base_seeds} arm={a.arm} seeds={a.arm_seeds}')
    stops = []

    big = big_nations(a.base, bs[0])

    # S1
    def pb(d, s):
        return mean_cells(d, 'pband', s, lambda ix, r: (r[ix['good']], r[ix['nation']], decade(r[ix['year']])), 'lnPriceOverRefPlP50',
                          lambda ix, r: (r[ix['nation']], decade(r[ix['year']])) in big)
    B = {s: pb(a.base, s) for s in bs}
    A = {s: pb(a.arm, s) for s in as_}
    goods = sorted({k[0] for m in B.values() for k in m})
    moved = []
    for g in goods:
        bg = {s: {k: v for k, v in m.items() if k[0] == g} for s, m in B.items()}
        ag = {s: {k: v for k, v in m.items() if k[0] == g} for s, m in A.items()}
        n, up, dn, _ = outside(bg, ag)
        if n and (up + dn) / n > 0.25:
            moved.append((g, n, up, dn))
    zero = sorted({k[0] for k in set.intersection(*[set(m) for m in B.values()])
                   if len({m[k] for m in B.values()}) == 1})
    mz = [x for x in moved if x[0] in zero]
    say(f'〈記録〉S1 動いた財（国×10 年の 1/4 超が基線の幅の外）: {len(moved)} 財（うち基線の幅が 0 の cell を持つ財 {len(mz)}・旧の止める数 >10 は記録だけ）')
    for g, n, up, dn in moved:
        say(f'  {g}\tcells={n}\t上={up}\t下={dn}' + ('\t幅0あり' if g in zero else ''))

    # S2
    def metric(name, table, keyf, col, filt):
        Bm = {s: mean_cells(a.base, table, s, keyf, col, filt) for s in bs}
        Am = {s: mean_cells(a.arm, table, s, keyf, col, filt) for s in as_}
        n, up, dn, _ = outside(Bm, Am)
        hit = n > 0 and (up / n > 0.25 or dn / n > 0.25)
        say(f'〈記録〉S2 {name}: cells={n} 上の外={up} ({up / max(n, 1):.3f}) 下の外={dn} ({dn / max(n, 1):.3f})' + ('  （旧の数なら当たり）' if hit else ''))

    nd = lambda ix, r: (r[ix['nation']], decade(r[ix['year']]))
    inbig = lambda ix, r: (r[ix['nation']], decade(r[ix['year']])) in big
    metric('食の充足', 'satneeds', nd, 'foodFillLastMonth', inbig)
    metric('死亡率', 'pop', nd, 'cdrPerMille', lambda ix, r: r[ix['scope']] == 'N' and r[ix['classId']] == '' and inbig(ix, r))
    metric('識字', 'reform', nd, 'literacyShare', inbig)

    def dmax(d, s):
        q = defaultdict(float); qy = {}
        for ix, r in rows(d, 'dcont', s):
            v = fnum(r[ix['discontentMeanShare']])
            if v is None:
                continue
            k = r[ix['quarter']]
            q[k] = max(q[k], v); qy[k] = decade(r[ix['year']])
        acc = defaultdict(list)
        for k, v in q.items():
            acc[qy[k]].append(v)
        return {k: sum(v) / len(v) for k, v in acc.items()}
    n, up, dn, _ = outside({s: dmax(a.base, s) for s in bs}, {s: dmax(a.arm, s) for s in as_})
    hit = n > 0 and (up / n > 0.25 or dn / n > 0.25)
    say(f'〈記録〉S2 不満度の最大の国: cells={n} 上の外={up} 下の外={dn}' + ('  （旧の数なら当たり）' if hit else ''))

    # S3
    bmin = {}
    for s in bs:   # 基線の国×10 年の、全ての種と四半期の最小（四半期の値どうしで比べる）
        for ix, r in rows(a.base, 'satneeds', s):
            v = fnum(r[ix['dailyFill']])
            if v is None:
                continue
            k = nd(ix, r)
            bmin[k] = min(v, bmin.get(k, v))
    tot = below = ltot = lbelow = 0
    for s in as_:
        pl = {}
        for ix, r in rows(a.arm, 'nation', s):
            v = fnum(r[ix['priceLevel']])
            if v is not None:
                pl[(r[ix['nation']], r[ix['quarter']])] = v
        for ix, r in rows(a.arm, 'satneeds', s):
            k = (r[ix['nation']], r[ix['q']])
            p = pl.get(k)
            if p is None or (p <= 2.5 and p > 1.5):
                continue
            v = fnum(r[ix['dailyFill']])
            c = (r[ix['nation']], decade(r[ix['year']]))
            if v is None or c not in bmin:
                continue
            if p > 2.5:
                tot += 1
                below += v < bmin[c]
            else:
                ltot += 1
                lbelow += v < bmin[c]
    fh, fl = below / max(tot, 1), lbelow / max(ltot, 1)
    hit = tot >= 20 and fh > 0.5 and fh - fl >= 0.25
    say(f'S3 物価 2.5 倍超の国×四半期: {tot}・日用品の充足が基線の種の最小より下: {below} ({fh:.3f})・対照 物価 1.5 倍以下: {ltot} のうち {lbelow} ({fl:.3f})・差 {fh - fl:.3f}' + ('  ★止める（保留して作者に聞く）' if hit else ''))
    if hit:
        stops.append('S3')

    # S4
    def hits(d, s):
        t = 0
        for ix, r in rows(d, 'pband', s):
            v = fnum(r[ix['bandHitMonths']])
            if v is not None:
                t += v
        return t
    hb = statistics.median([hits(a.base, s) for s in bs])
    ha = statistics.median([hits(a.arm, s) for s in as_])
    r4 = ha / hb if hb > 0 else float('inf')
    hit = r4 > 2.0 or r4 < 0.5
    say(f'S4 安全網の半分を超えた州×月（種の中央値）: 基線 {hb:.0f}・腕 {ha:.0f}・比 {r4:.4f}' + ('  ★止める' if hit else ''))
    if hit:
        stops.append('S4')
    TEN = {'チョコレート', '電化製品', '防水布', '冷蔵庫', 'アヘン', '楽器', 'コーヒー', '香辛料', 'キニーネ', '茶'}

    def hits10(d, s):
        t = 0
        for ix, r in rows(d, 'pband', s):
            v = fnum(r[ix['bandHitMonths']])
            if v is not None and r[ix['good']] in TEN:
                t += v
        return t
    hb10 = statistics.median([hits10(a.base, s) for s in bs])
    ha10 = statistics.median([hits10(a.arm, s) for s in as_])
    say(f'〈記録〉S4 紙の予言の 10 財だけ: 基線 {hb10:.0f}・腕 {ha10:.0f}・比 {(ha10 / hb10 if hb10 > 0 else float("inf")):.4f}')

    # S5 史実の桁の線（一人あたりの需要の 1800 年代→1890 年代の伸び）
    def pc_growth(d, s, nat, good):
        pop = defaultdict(list)
        for ix, r in rows(d, 'satneeds', s):
            if r[ix['nation']] == nat:
                v = fnum(r[ix['popK']])
                if v is not None:
                    pop[decade(r[ix['year']])].append(v)
        dem = defaultdict(float)
        for ix, r in rows(d, 'pband', s):
            if r[ix['nation']] == nat and r[ix['good']] == good:
                v = fnum(r[ix['demandQtyYear']])
                if v is not None:
                    dem[decade(r[ix['year']])] += v
        pc = {k: dem[k] / (sum(p) / len(p)) for k, p in pop.items() if p and sum(p) > 0 and dem.get(k, 0) > 0}
        return pc[1890] / pc[1800] if 1800 in pc and 1890 in pc else None
    for nat, good, gate in (('イギリス', '茶', True), ('アメリカ', 'コーヒー', True), ('イギリス', 'チョコレート', True), ('イギリス', 'キニーネ', False)):
        gb = [x for x in (pc_growth(a.base, s, nat, good) for s in bs) if x is not None]
        ga = [x for x in (pc_growth(a.arm, s, nat, good) for s in as_) if x is not None]
        mb = statistics.median(gb) if gb else None
        ma = statistics.median(ga) if ga else None
        hit = gate and ma is not None and mb is not None and ma < 0.3 and mb >= 0.3
        fs = lambda x: 'なし' if x is None else f'{x:.3f}'
        say(f'S5 {nat}の{good} 一人あたりの需要の伸び 1800 年代→1890 年代（種の中央値）: 基線 {fs(mb)}（{len(gb)} 種）・腕 {fs(ma)}（{len(ga)} 種）・線 0.3'
            + ('' if gate else '  〈記録だけ〉') + ('  ★止める' if hit else ''))
        if hit:
            stops.append(f'S5:{nat}{good}')

    say('判定: ' + ('止める ' + ','.join(stops) if stops else '止める線に当たらない'))
    text = '\n'.join(lines) + '\n'
    if a.out:
        with open(a.out, 'wb') as f:
            f.write(text.encode('utf-8'))
    sys.stdout.write(text)
    return 1 if stops else 0


if __name__ == '__main__':
    try:
        sys.exit(main())
    except FileNotFoundError as e:
        sys.stdout.write(f'表が欠けている（この生ではこの台本を回せない）: {e.filename}\n')
        sys.exit(2)
