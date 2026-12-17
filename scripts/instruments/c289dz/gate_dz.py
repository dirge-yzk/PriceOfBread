#!/usr/bin/env python3
"""(2007) c289dz 案 B（需要 0 の月の配り率を極限の向きへ）の線の止める線①〜④の紙の台本。
使い方：python -I -X utf8 gate_dz.py <基線の ins> <腕の ins> [種の起点=1] [種の数=10]
  基線＝計器つきの基線の生（例 D:/PoB_work/keep_2006/base_ins）・腕＝合流の M（種 1〜10）か S11（起点 11）の <出力>/ins。
  ① 空洞（hollow_regions.py --min 20・region_s）：基線の同じ種に無い州の件で、件の始まりの四半期の州の格が Colonial でない物が 0。
     件の数の合計（腕 ≦ 基線）は記録（追記 3・作者 2026-11-16 ①）。
  ② 動く工場の数（factory_s の factoryActiveCount を全ての国で足す・1800／1850／1900 年の最初の四半期・種の中央値）：腕÷基線 ≦ 10（桁の跳ねで止める）。
     記録：zdfill_s（腕にだけある表）の wake・fillDiff・fillZeroNow の合計。
  ③ 銀（silverst_s・pAg と pAu÷pAg の全ての行の中央値・種をまとめる）：腕÷基線が 0.85〜1.15。
  ④ 本位の国（mintcap_s の law≧1・その年の最後の行）の物価の水準（nation_s の priceLevel・その年の最後の行）の国の対数の中央値を種ごとに取り、
     1850・1900 年の腕の種の中央値÷基線の種の中央値が 0.1〜10（追記 1：桁の発散の門）。基線の 10 種の [最小, 最大] の内かは記録。基礎貨幣は計器の表に年の系列が無い（pxmonth_s は 1783〜84 だけ）＝記録もしない。
  最後の行に GATE PASS か GATE FAIL（どの門か）を出す。"""
import csv, os, statistics, subprocess, sys, math

csv.field_size_limit(10 ** 9)
HERE = os.path.dirname(os.path.abspath(__file__))
HOLLOW = os.path.join(HERE, '..', 'c286pb', 'hollow_regions.py')


def rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        hdr = next(r, None)
        if hdr is None:
            return [], {}
        return list(r), {h: i for i, h in enumerate(hdr)}


def num(s):
    try:
        v = float(s)
        return v if math.isfinite(v) else None
    except ValueError:
        return None


def hollow_cases(ins, s):
    p = os.path.join(ins, f'region_s{s}.tsv')
    out = subprocess.run([sys.executable, '-I', '-X', 'utf8', HOLLOW, p, '--min', '20', '--list'], capture_output=True, text=True, encoding='utf-8').stdout
    cases = []
    for line in out.splitlines():
        c = line.split('\t')
        if len(c) == 6 and c[1].startswith('q') and c[2].startswith('q'):
            cases.append((c[0], int(c[1][1:])))
    return cases


def tiers_at(ins, s, keys):
    """(region, quarter) の集合の格を、種ごとに表を 1 周だけ読んで返す（追記 3・反証の低の 2）。"""
    out = {}
    if not keys:
        return out
    rs, h = rows(os.path.join(ins, f'region_s{s}.tsv'))
    ir, iq, it = h['region'], h['quarter'], h['tier']
    for r in rs:
        k = (r[ir], int(r[iq]))
        if k in keys:
            out[k] = r[it]
    return out


def g1(base, arm, seeds):
    # 追記 3：件の数の合計（腕 ≦ 基線）は記録（作者 2026-11-16 ①）。門は〈基線の同じ種に無く植民地でない州の新しい件 0〉だけ。
    nb = na = 0; new_core = []
    for s in seeds:
        cb = hollow_cases(base, s); ca = hollow_cases(arm, s)
        nb += len(cb); na += len(ca)
        breg = {c[0] for c in cb}
        keys = {(reg, q) for reg, q in ca if reg not in breg}
        tiers = tiers_at(arm, s, keys)
        for reg, q in ca:
            if reg not in breg:
                t = tiers.get((reg, q), '?')
                if t != 'Colonial':
                    new_core.append(f's{s}:{reg}@q{q}:{t}')
    ok = not new_core
    print(f'① 空洞 --min 20：基線 {nb}・腕 {na}（件の数は記録）・基線に無く植民地でない州の件 {len(new_core)} {" ".join(new_core[:10])} → {"PASS" if ok else "FAIL"}')
    return ok


def active_at(ins, s, years):
    rs, h = rows(os.path.join(ins, f'factory_s{s}.tsv'))
    firstq = {}
    for r in rs:
        y = int(r[h['year']]); q = int(r[h['quarter']])
        if y in years and (y not in firstq or q < firstq[y]):
            firstq[y] = q
    tot = {y: 0.0 for y in years}
    for r in rs:
        y = int(r[h['year']])
        if y in firstq and int(r[h['quarter']]) == firstq[y]:
            tot[y] += num(r[h['factoryActiveCount']]) or 0
    return tot


def g2(base, arm, seeds):
    years = [1800, 1850, 1900]
    ok = True; parts = []
    vb = {y: [] for y in years}; va = {y: [] for y in years}
    for s in seeds:
        tb = active_at(base, s, years); ta = active_at(arm, s, years)
        for y in years:
            vb[y].append(tb[y]); va[y].append(ta[y])
    for y in years:
        mb = statistics.median(vb[y]); ma = statistics.median(va[y])
        ratio = ma / mb if mb > 0 else (math.inf if ma > 0 else 1.0)
        if ratio > 10: ok = False
        parts.append(f'{y}:{mb:.0f}→{ma:.0f}(×{ratio:.3f})')
    print(f'② 動く工場の数（世界・種の中央値）{" ".join(parts)} → {"PASS" if ok else "FAIL"}')
    w = fd = fz = 0; n = 0
    for s in seeds:
        p = os.path.join(arm, f'zdfill_s{s}.tsv')
        if not os.path.exists(p): continue
        rs, h = rows(p); n += 1
        for r in rs:
            w += int(r[h['wake']]); fd += int(r[h['fillDiff']]); fz += int(r[h['fillZeroNow']])
    print(f'②記録 zdfill_s（腕の種 {n} 本）：wake {w}・fillDiff {fd}・fillZeroNow {fz}')
    return ok


def silver(ins, seeds):
    ag = []; rel = []
    for s in seeds:
        rs, h = rows(os.path.join(ins, f'silverst_s{s}.tsv'))
        for r in rs:
            a = num(r[h['pAg']]); u = num(r[h['pAu']])
            if a and a > 0: ag.append(a)
            if a and u and a > 0 and u > 0: rel.append(u / a)
    return statistics.median(ag) if ag else None, statistics.median(rel) if rel else None


def g3(base, arm, seeds):
    ab, rb = silver(base, seeds); aa, ra = silver(arm, seeds)
    if ab is None or aa is None:
        print('③ 銀：表が無い → FAIL'); return False
    x = aa / ab; y = ra / rb
    ok = 0.85 <= x <= 1.15 and 0.85 <= y <= 1.15
    print(f'③ 銀の値の中央値 {ab:.4g}→{aa:.4g}(×{x:.3f})・金÷銀の中央値 {rb:.4g}→{ra:.4g}(×{y:.3f}) → {"PASS" if ok else "FAIL"}')
    return ok


def std_price(ins, s, years):
    """本位の国（mintcap_s の law≧1＝銀か金の本位・その年の最後の行）の priceLevel（nation_s・その年の最後の行）の対数の中央値。"""
    rs, h = rows(os.path.join(ins, f'mintcap_s{s}.tsv'))
    law = {}
    for r in rs:
        y = int(r[h['year']])
        if y in years: law[(r[h['nation']], y)] = num(r[h['law']]) or 0
    rs, h = rows(os.path.join(ins, f'nation_s{s}.tsv'))
    pl = {}
    for r in rs:
        y = int(r[h['year']])
        if y in years: pl[(r[h['nation']], y)] = num(r[h['priceLevel']])
    out = {}
    for y in years:
        v = [math.log(pl[(n, yy)]) for (n, yy) in pl if yy == y and pl[(n, yy)] and pl[(n, yy)] > 0 and law.get((n, y), 0) >= 1]
        out[y] = (statistics.median(v), len(v)) if v else (None, 0)
    return out


def g4(base, arm, seeds):
    years = [1850, 1900]
    pb = [std_price(base, s, years) for s in seeds]; pa = [std_price(arm, s, years) for s in seeds]
    ok = True; parts = []
    for y in years:
        vb = [d[y][0] for d in pb if d[y][0] is not None]; va = [d[y][0] for d in pa if d[y][0] is not None]
        if len(vb) < 2 or not va:
            ok = False; parts.append(f'{y}:表が無い'); continue
        m = statistics.median(va); mb = statistics.median(vb); ratio = math.exp(m - mb)
        inside = min(vb) <= m <= max(vb)   # 記録（基線の 10 種の幅の内か＝作者 2026-11-16 ①で門にしない）
        if not (0.1 <= ratio <= 10): ok = False   # 門（追記 1）：桁の発散
        parts.append(f'{y}:腕÷基線 ×{ratio:.4f}・記録 基線の幅の内={"はい" if inside else "いいえ"}（腕 {math.exp(m):.4g}・幅 [{math.exp(min(vb)):.4g},{math.exp(max(vb)):.4g}]・国 {pa[0][y][1]}）')
    print(f'④ 本位の国の物価の水準（国の対数の中央値・種ごと）{" ".join(parts)} → {"PASS" if ok else "FAIL"}')
    return ok


def main():
    base, arm = sys.argv[1], sys.argv[2]
    s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
    ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    seeds = list(range(s0, s0 + ns))
    print(f'基線 {base}・腕 {arm}・種 {seeds[0]}〜{seeds[-1]}')
    res = {'①': g1(base, arm, seeds), '②': g2(base, arm, seeds), '③': g3(base, arm, seeds), '④': g4(base, arm, seeds)}
    bad = [k for k, v in res.items() if not v]
    print('GATE PASS' if not bad else 'GATE FAIL ' + ''.join(bad))


if __name__ == '__main__':
    main()
