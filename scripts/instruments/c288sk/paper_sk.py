# (2001) c288sk ビールと蒸留酒を〈酒〉に畳む線の紙の台本（事前登録 measurements/m2001_20261217_prereg_sk.txt）。
# 使い方：python -I -X utf8 paper_sk.py <基線の生> <腕の生> [種の起点=1] [種の数=10]
#   基線の生・腕の生＝計器つきの帯の生（satneeds_s<k>.tsv・pop_s<k>.tsv・nationgood_s<k>.tsv・fiscal_s<k>.tsv を読む）。
#   合流が M にそのまま掛ける（腕の生＝M の生）。腕に基線を渡すと〈何もしない実装〉の盤面＝食の帯は 0 件。
# 出すもの：
#   [band] 記録〈食の帯〉（追記 2 で止める線から記録へ下げた＝作者 2026-11-16 ①）：国ごと・種ごとに F＝食の充足の平均（satneeds.foodFillLastMonth の全行の平均）と
#          D＝飢えの死の‰（年あたり＝1000×Σ deathsFamineK÷Σ popMeanK×4・pop の scope=N の行）を数え、
#          基線の 10 種の [最小, 最大] を帯とし、腕の 10 種の中央値が帯の外へ出た国を数える。
#          悪い側（F が帯の下・D が帯の上）と良い側の件数を出す。全て記録（門にしない）。腕で欠けた国は国名で出す。
#          国＝基線と腕の両方の全ての種に出る国（ほかは記録の行に数だけ）。
#   [pred] 記録の予言：酒の世界の産出額÷(ビール＋蒸留酒)（2 つの数え方＝nationgood の producedQty×priceMeanGold と
#          outputSum×priceMeanGold）・麦の世界の需要・専売の収入（fiscal の ledgerStateMonopolyPerMonth の和）の 腕÷基線。
import csv, os, statistics, sys

csv.field_size_limit(1 << 30)
BASE, ARM = sys.argv[1], sys.argv[2]
S0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
NS = int(sys.argv[4]) if len(sys.argv) > 4 else 10
SEEDS = list(range(S0, S0 + NS))
LIQ_NEW = {'酒'}
LIQ_OLD = {'ビール', '蒸留酒'}
MUT = float(os.environ.get('POB_SK_MUTFILL', '1'))
ARMOFF = int(os.environ.get('POB_SK_ARMOFF', '0'))   # 腕の種のずらし（記録の確かめだけ：種 11〜20 の生を腕に当てる時 10）


def rows(d, t, s):
    p = os.path.join(d, f'{t}_s{s}.tsv')
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        ix = {k: i for i, k in enumerate(h)}
        for row in r:
            if len(row) >= len(h):
                yield ix, row


def fnum(x):
    try:
        v = float(x)
    except ValueError:
        return None
    return v if v == v else None


def food(d, s):
    fs, fn = {}, {}
    for ix, r in rows(d, 'satneeds', s):
        v = fnum(r[ix['foodFillLastMonth']])
        if v is None:
            continue
        n = r[ix['nation']]
        fs[n] = fs.get(n, 0.0) + v
        fn[n] = fn.get(n, 0) + 1
    dk, pk = {}, {}
    for ix, r in rows(d, 'pop', s):
        if r[ix['scope']] != 'N':
            continue
        n = r[ix['nation']]
        a, b = fnum(r[ix['deathsFamineK']]), fnum(r[ix['popMeanK']])
        if a is None or b is None:
            continue
        dk[n] = dk.get(n, 0.0) + a
        pk[n] = pk.get(n, 0.0) + b
    F = {n: fs[n] / fn[n] for n in fs if fn[n] > 0}
    D = {n: 1000.0 * dk[n] / pk[n] * 4.0 for n in dk if pk[n] > 0}
    return F, D


def band():
    bF, bD, aF, aD = [], [], [], []
    for s in SEEDS:
        f, d = food(BASE, s); bF.append(f); bD.append(d)
        f, d = food(ARM, s + ARMOFF)
        if MUT != 1.0:   # 紙の突然変異：腕の F を掛ける（門が落ちるかの確かめだけ）
            f = {n: v * MUT for n, v in f.items()}
        aF.append(f); aD.append(d)
    out = []
    tot = {'F_low': 0, 'F_high': 0, 'D_high': 0, 'D_low': 0}
    skipped = 0
    for metric, B, A, bad in (('F', bF, aF, 'low'), ('D', bD, aD, 'high')):
        names = set.intersection(*(set(x) for x in B + A))
        allnames = set.union(*(set(x) for x in B + A))
        skipped += len(allnames - names)
        for n in sorted(allnames - names):
            inb = all(n in x for x in B); ina = all(n in x for x in A)
            out.append(f'{metric}\t{n}\t欠け\t基線の全種に={"ある" if inb else "欠けあり"}\t腕の全種に={"ある" if ina else "欠けあり"}')
        for n in sorted(names):
            bv = [x[n] for x in B]
            av = statistics.median([x[n] for x in A])
            lo, hi = min(bv), max(bv)
            side = 'low' if av < lo else 'high' if av > hi else ''
            if side:
                tot[f'{metric}_{side}'] += 1
                out.append(f'{metric}\t{n}\t{side}\t{"悪い側" if side == bad else "良い側"}\tarmMedian={av:.6g}\tbase=[{lo:.6g},{hi:.6g}]')
    worse = tot['F_low'] + tot['D_high']
    print(f'[band] seeds={SEEDS[0]}..{SEEDS[-1]} 国（全種にそろう）F={len(set.intersection(*(set(x) for x in bF + aF)))} D={len(set.intersection(*(set(x) for x in bD + aD)))} 欠けた国の延べ={skipped}')
    for line in out:
        print('[band]\t' + line)
    print(f'[band] 悪い側={worse}（F 下={tot["F_low"]}・D 上={tot["D_high"]}）良い側={tot["F_high"] + tot["D_low"]}（記録）'
          f' 記録だけ（門にしない・追記 2）')


def world_sums(d, s):
    liq_new = liq_old = liqo_new = liqo_old = wheat = 0.0
    for ix, r in rows(d, 'nationgood', s):
        g = r[ix['good']]
        if g == '麦':
            v = fnum(r[ix['demandQty']]); wheat += v or 0.0
            continue
        if g not in LIQ_NEW and g not in LIQ_OLD:
            continue
        p = fnum(r[ix['priceMeanGold']]) or 0.0
        q = fnum(r[ix['producedQty']]) or 0.0
        o = fnum(r[ix['outputSum']]) or 0.0
        if g in LIQ_NEW:
            liq_new += q * p; liqo_new += o * p
        else:
            liq_old += q * p; liqo_old += o * p
    mono = 0.0
    for ix, r in rows(d, 'fiscal', s):
        mono += fnum(r[ix['ledgerStateMonopolyPerMonth']]) or 0.0
    return liq_new + liq_old, liqo_new + liqo_old, wheat, mono, (liq_new > 0, liq_old > 0)


def pred():
    b = [world_sums(BASE, s) for s in SEEDS]
    a = [world_sums(ARM, s + ARMOFF) for s in SEEDS]
    names = ['酒の産出額（producedQty×値）', '酒の産出額（outputSum×値）', '麦の需要', '専売の収入']
    for k, nm in enumerate(names):
        rs = [x[k] / y[k] for x, y in zip(a, b) if y[k] > 0]
        med = statistics.median(rs) if rs else float('nan')
        print(f'[pred] {nm} 腕÷基線 種ごと中央値={med:.4f} 最小={min(rs):.4f} 最大={max(rs):.4f} 基線の和の平均={statistics.mean(y[k] for y in b):.6g}')
    print(f'[pred] 名の見え方 基線(新の名あり,旧の名あり)={b[0][4]} 腕={a[0][4]}')


if __name__ == '__main__':
    band()
    pred()
