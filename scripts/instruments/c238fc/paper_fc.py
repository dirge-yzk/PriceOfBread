# -*- coding: utf-8 -*-
"""(1800) c238fc 転落の連続化の紙の台本（記録と予言・採否の門にしない）。

使い方: python -I -X utf8 paper_fc.py <生のフォルダ> <種の起点> <種の終わり> [<名札>]
  例: 基線 M   = E:/PoB_work/keep_1799/base_ins 1 10 base_M
      基線 S11 = D:/PoB_work/keep_1799/a11      11 20 base_S11
      腕       = 合流の M・S11 の ins のフォルダをそのまま渡す（同じ数え方）。

数える物（種ごと・最後に種の中央値）:
  cliff_all   10 年ごと（1790・1800…1940＝最初の年は 1790・1783〜89 は外す）の世界の転落（fallOutK＋midFallOutK）のうち、
              多い順に 4 四半期に集まる割合。10 年の和が 0 の区間は外し、区間の中央値。
  cliff_up    同じ物を上流の転落（fallOutK）だけで。
  cliff_mid   同じ物を中流の転落（midFallOutK）だけで。
  yr30        国×階級×年で、1 年の転落（fallOutK＋midFallOutK の 4 四半期の和）が、その年の最初の四半期の人数の 3 割を超えた件数
              （人数 1 千人以上の行だけ）。clsflow は国の粒なので〈本国格の州×年〉ではなく〈国×階級×年〉で数える。
  cap1880     1880 年の最初の四半期の世界の人数に占める資本家の割合（%）。art1880 は職人。
  nob1900・cle1900・mid1900  1900 年の最初の四半期の世界の貴族・聖職者・中流（技師・教師・官僚・医者）の人数（千人）。
  onset       資本家の世界の人数が、それまでの最大の半分を割った最初の年（1790 年以降・無ければ 0）。
  mStep・mCont merch_s の資本家の行（州×四半期）で、同じ盤面に旧の規則（床 0.7・0.1×物差しの下で 0.15）と
              新の規則（0.02×深さ）を当てた落ちる人数の和（千人）。物差しは capAnchorNew（今の既定の平民の平均）。
              列 capFallStepK・capFallContK があれば（旗の木の計器）それも和を出す（eStep・eCont）。
  deepK・negK  反証の中の指摘の記録（門にしない）：merch_s の資本家の行で、1 人あたりの持ち金が 0.1×物差しの下に居る
              資本家の人数×四半期の和（千人×四半期）と、持ち金が 0 以下の同じ和。旧の破産の線の下に溜まる量で、
              cap1880 の上がりが〈連続にした効き〉か〈払えない資本家の居残り〉かを分ける読み。
"""
import csv, os, sys, statistics

csv.field_size_limit(1 << 30)
UP_THR, OLD_INS, OLD_BK, UP_RATE, OLD_F = 0.8, 0.10, 0.15, 0.02, 0.3
MIDDLE = {'技師', '教師', '官僚', '医者'}


def fnum(s):
    try:
        v = float(s)
    except ValueError:
        return float('nan')
    return v


def top4(seq):
    tot = sum(seq)
    if tot <= 0:
        return None
    return sum(sorted(seq, reverse=True)[:4]) / tot


def clsflow(path):
    by_q = {}          # quarter -> [year, up, mid]
    nyc = {}           # (nation, class, year) -> [size_first_q, first_q, fall]
    first_q_of_year = {}
    size_y = {}        # (year, quarter) -> {className: size}
    with open(path, encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t')
        h = next(rd)
        ix = {k: i for i, k in enumerate(h)}
        iq, iy, inat, icl, isz, ifo, imf = (ix[k] for k in ('quarter', 'year', 'nation', 'className', 'sizeK', 'fallOutK', 'midFallOutK'))
        for row in rd:
            if 'phase' in ix and row[ix['phase']] == '1': continue   # (1946) 助走の行は数えない
            q = int(row[iq]); y = int(row[iy])
            up = fnum(row[ifo]); md = fnum(row[imf]); sz = fnum(row[isz])
            up = up if up == up else 0.0; md = md if md == md else 0.0; sz = sz if sz == sz else 0.0
            b = by_q.setdefault(q, [y, 0.0, 0.0]); b[1] += up; b[2] += md
            fq = first_q_of_year.setdefault(y, q)
            if q < fq:
                first_q_of_year[y] = q
            k = (row[inat], row[icl], y)
            e = nyc.get(k)
            if e is None:
                nyc[k] = [sz, q, up + md]
            else:
                if q < e[1]:
                    e[0] = sz; e[1] = q
                e[2] += up + md
            d = size_y.setdefault(q, {})
            d[row[icl]] = d.get(row[icl], 0.0) + sz
    return by_q, nyc, first_q_of_year, size_y


def cliff(by_q, col):
    dec = {}
    for q, (y, up, md) in by_q.items():
        if y < 1790:
            continue
        v = up if col == 'up' else md if col == 'mid' else up + md
        dec.setdefault(y // 10 * 10, []).append(v)
    vals = [t for t in (top4(v) for _, v in sorted(dec.items())) if t is not None]
    return statistics.median(vals) if vals else float('nan'), len(vals)


def merch(path):
    s_step = s_cont = e_step = e_cont = deep = neg = 0.0
    has_e = False
    with open(path, encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t')
        h = next(rd)
        ix = {k: i for i, k in enumerate(h)}
        ik, ipc, ia = ix['capitalistK'], ix['capitalistSavPerCap'], ix['capAnchorNew']
        js, jc = ix.get('capFallStepK'), ix.get('capFallContK')
        has_e = js is not None and jc is not None
        for row in rd:
            k = fnum(row[ik]); pc = fnum(row[ipc]); a = fnum(row[ia])
            if has_e:
                vs = fnum(row[js]); vc = fnum(row[jc])
                e_step += vs if vs == vs else 0.0; e_cont += vc if vc == vc else 0.0
            if not (k > 0 and pc == pc and a == a):
                continue
            if pc < OLD_INS * a:
                deep += k
            if pc <= 0:
                neg += k
            thr = UP_THR * a
            if not (pc < thr) or thr <= 0:
                continue
            d = min(1.0, max(0.0, (thr - pc) / thr))
            s_step += (OLD_BK if pc < OLD_INS * a else UP_RATE) * ((1 - OLD_F) + OLD_F * d) * k
            s_cont += UP_RATE * d * k
    return s_step, s_cont, (e_step if has_e else float('nan')), (e_cont if has_e else float('nan')), deep, neg


def seed_row(d, s):
    by_q, nyc, fqy, size_y = clsflow(os.path.join(d, f'clsflow_s{s}.tsv'))
    r = {}
    r['cliff_all'], r['nDec'] = cliff(by_q, 'all')
    r['cliff_up'], _ = cliff(by_q, 'up')
    r['cliff_mid'], _ = cliff(by_q, 'mid')
    r['yr30'] = sum(1 for (n, c, y), (sz, _, fall) in nyc.items() if sz >= 1.0 and fall > 0.3 * sz)

    def at(year):
        return size_y.get(fqy.get(year, -1), {})
    s80 = at(1880); tot80 = sum(s80.values())
    r['cap1880'] = 100 * s80.get('資本家', 0) / tot80 if tot80 > 0 else float('nan')
    r['art1880'] = 100 * s80.get('職人', 0) / tot80 if tot80 > 0 else float('nan')
    s00 = at(1900)
    r['nob1900'] = s00.get('貴族', float('nan'))
    r['cle1900'] = s00.get('聖職者', float('nan'))
    r['mid1900'] = sum(v for k, v in s00.items() if k in MIDDLE) if s00 else float('nan')
    peak = 0.0; onset = 0
    for y in sorted(fqy):
        v = size_y[fqy[y]].get('資本家', 0.0)
        if y >= 1790 and peak > 0 and v < 0.5 * peak:
            onset = y; break
        peak = max(peak, v)
    r['onset'] = onset
    r['mStep'], r['mCont'], r['eStep'], r['eCont'], r['deepK'], r['negK'] = merch(os.path.join(d, f'merch_s{s}.tsv'))
    return r


COLS = ['cliff_all', 'cliff_up', 'cliff_mid', 'nDec', 'yr30', 'cap1880', 'art1880', 'nob1900', 'cle1900', 'mid1900', 'onset', 'mStep', 'mCont', 'eStep', 'eCont', 'deepK', 'negK']


def main():
    d, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    tag = sys.argv[4] if len(sys.argv) > 4 else os.path.basename(d.rstrip('/'))
    rows = {}
    for s in range(s0, s1 + 1):
        rows[s] = seed_row(d, s)
    print('label\tseed\t' + '\t'.join(COLS))
    for s, r in rows.items():
        print(tag + '\t' + str(s) + '\t' + '\t'.join(f'{r[c]:.4g}' for c in COLS))
    med = {c: statistics.median([r[c] for r in rows.values() if r[c] == r[c]] or [float('nan')]) for c in COLS}
    print(tag + '\tmed\t' + '\t'.join(f'{med[c]:.4g}' for c in COLS))


if __name__ == '__main__':
    main()
