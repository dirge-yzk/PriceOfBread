#!/usr/bin/env python3
# (1557) c175gs 紙の台本：送電の比 gs と電化率を国×年で読む（記録・採否の門ではない＝門は単体の機構の試験）。
# 使い方：python read_gs.py <基線の生> [<腕の生>] [種の起点=1] [種の数=10]
#   基線だけ：国×年の gs（和÷和）・削られた州の割合・電化率を年代ごとに出す（予言の大きさ）。
#   基線と腕：基線の capinv で gs<1 の国×年（基線に capinv が無ければ 1887 年以後で基線の電化率が正の国×年）について、
#             腕÷基線の電化率（factory_s の elecFillMeanShare）を年代ごとに出す。
# 読む表：capinv_s<種>.tsv（gridCapacitySum・elecWantSum・gridOverWantRegionShare）・factory_s<種>.tsv（elecFillMeanShare）。
# 年末の行（quarter % 4 == 3）だけを読む（注視の国の毎四半期の行を重ねない）。
# 計器は gs を国の和から出す＝州の gs（削りの式の局所の値）は分からない。ElecInfraGridBoost の底上げは容量に入っていない＝gs は低めに出る。
import sys, os, statistics as st
sys.stdout.reconfigure(encoding='utf-8', newline='\n')   # 出力は LF・UTF-8（Windows の文字モードの CRLF にしない）

def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, 'rb') as f:
        lines = f.read().decode('utf-8').replace('\r', '').split('\n')
    head = lines[0].split('\t')
    out = []
    for ln in lines[1:]:
        if not ln:
            continue
        c = ln.split('\t')
        out.append(dict(zip(head, c)))
    return out

def fnum(s):
    try:
        return float(s)
    except Exception:
        return float('nan')

def load(d, seed):
    cap = rows(os.path.join(d, f'capinv_s{seed}.tsv'))
    fac = rows(os.path.join(d, f'factory_s{seed}.tsv'))
    C, F = {}, {}
    if cap is not None:
        for r in cap:
            q = int(r['quarter'])
            if q % 4 != 3:
                continue
            C[(int(r['year']), r['nationUid'])] = (r['nation'], fnum(r['gridCapacitySum']), fnum(r['elecWantSum']), fnum(r['gridOverWantRegionShare']))
    if fac is not None:
        for r in fac:
            q = int(r['quarter'])
            if q % 4 != 3:
                continue
            F[(int(r['year']), r['nationUid'])] = (r['nation'], fnum(r['elecFillMeanShare']))
    return (C if cap is not None else None), (F if fac is not None else None)

def dec(y):
    return y // 10 * 10

def q(xs, p):
    xs = sorted(xs)
    if not xs:
        return float('nan')
    return xs[min(len(xs) - 1, int(p * (len(xs) - 1) + 0.5))]

def main():
    base = sys.argv[1]
    arm = sys.argv[2] if len(sys.argv) > 2 and sys.argv[2] not in ('-', '') else None
    s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
    ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    seeds = list(range(s0, s0 + ns))
    print(f'# read_gs base={base} arm={arm} seeds={seeds[0]}..{seeds[-1]}')
    # 1) 基線の gs と電化率（年代ごと）
    by = {}
    firstWant = None
    nCapSeeds = 0
    for s in seeds:
        C, F = load(base, s)
        if C is None:
            continue
        nCapSeeds += 1
        for k, (nm, grid, want, over) in C.items():
            if not (want > 0):
                continue
            y = k[0]
            firstWant = y if firstWant is None or y < firstWant else firstWant
            gs = min(1.0, grid / want) if want > 0 else 1.0
            ef = F.get(k, (nm, float('nan')))[1] if F else float('nan')
            by.setdefault(dec(y), []).append((gs, 1.0 - over, ef, nm))
    if nCapSeeds:
        print(f'# 基線：capinv のある種 {nCapSeeds}・望みが正の最初の年 {firstWant}')
        print('decade\tnatYears\tgsLt1\tgsMedian\tgsP10\tcutRegionShareMean\telecFillMean\telecFillMeanGsLt1\telecFillTimesOneMinusGsMeanGsLt1')
        for d in sorted(by):
            L = by[d]
            gl = [x for x in L if x[0] < 1.0]
            efl = [x[2] for x in L if x[2] == x[2]]
            efg = [x[2] for x in gl if x[2] == x[2]]
            prod = [x[2] * (1.0 - x[0]) for x in gl if x[2] == x[2]]
            print(f'{d}\t{len(L)}\t{len(gl)}\t{q([x[0] for x in L], .5):.4f}\t{q([x[0] for x in L], .1):.4f}\t{st.mean([x[1] for x in L]):.4f}\t'
                  f'{(st.mean(efl) if efl else float("nan")):.4f}\t{(st.mean(efg) if efg else float("nan")):.4f}\t{(st.mean(prod) if prod else float("nan")):.4f}')
        # 国ごと（1900〜1949 の年末・gs<1 の年の数と gs の中央値）
        per = {}
        for d in sorted(by):
            if d < 1900:
                continue
            for gs, cut, ef, nm in by[d]:
                per.setdefault(nm, []).append((gs, ef))
        print('# 国ごと（1900〜・全種）：nation\tnatYears\tgsLt1\tgsMedian\telecFillMedian')
        for nm in sorted(per, key=lambda n: -sum(1 for g, _ in per[n] if g < 1)):
            L = per[nm]
            print(f'{nm}\t{len(L)}\t{sum(1 for g, _ in L if g < 1)}\t{q([g for g, _ in L], .5):.4f}\t{q([e for _, e in L if e == e], .5):.4f}')
    else:
        print('# 基線に capinv が無い＝gs は読めない（腕との比べは 1887 年以後で基線の電化率が正の国×年）')
    if arm is None:
        return
    # 2) 腕÷基線の電化率（記録）
    rat = {}
    nk = 0
    for s in seeds:
        Cb, Fb = load(base, s)
        Ca, Fa = load(arm, s)
        if Fb is None or Fa is None:
            print(f'# 種 {s}：factory_s が欠けている（基線 {Fb is not None}・腕 {Fa is not None}）')
            continue
        for k, (nm, efb) in Fb.items():
            if Cb is not None:
                c = Cb.get(k)
                if c is None or not (c[2] > 0) or not (c[1] < c[2]):
                    continue
            else:
                if k[0] < 1887 or not (efb > 0):
                    continue
            a = Fa.get(k)
            if a is None or not (efb == efb) or not (a[1] == a[1]):
                continue
            nk += 1
            rat.setdefault(dec(k[0]), []).append((efb, a[1]))
    print(f'# 腕と基線：比べた国×年 {nk}')
    print('decade\tnatYears\tbaseElecFillMean\tarmElecFillMean\tarmOverBase\tarmLowerCount\tarmHigherCount')
    lo = hi = 0
    for d in sorted(rat):
        L = rat[d]
        mb = st.mean([b for b, _ in L]); ma = st.mean([a for _, a in L])
        l = sum(1 for b, a in L if a < b); h = sum(1 for b, a in L if a > b)
        lo += l; hi += h
        print(f'{d}\t{len(L)}\t{mb:.4f}\t{ma:.4f}\t{(ma / mb if mb > 0 else float("nan")):.4f}\t{l}\t{h}')
    print(f'# 記録：腕が低い国×年 {lo}・高い {hi}・同じ {nk - lo - hi}（符号は門にしない＝記録）')

if __name__ == '__main__':
    main()
