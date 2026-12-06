# -*- coding: utf-8 -*-
"""(1668) c199rp 紙の台本：州の物価の乗数（RegionalPriceLevelWeight・Min・Max と LocalPriceMultiplier）を消す線の観測量。
使い方: python -X utf8 -I paper_rp.py <基線の生> <腕の生 または -> --seeds 1-10 [--out <出力>]
  生＝計器つきの出力（cearn_s<種>.tsv を読む）。腕に - を渡すと基線だけを読む（腕の前の紙）。
読む量（どれも cearn_s の列だけ・エンジンの関数を呼ばない）:
  P1 狙いの観測量：国×四半期（州 2 つ以上・popK>0）のうち regionPriceLevel の州の間の max/min が 1 を超える割合（腕では 0 が狙い）。
  P2 乗数の分布（列 localPriceMultiplier がある生だけ）：床 0.7・天井 1.45 に張り付いた州×四半期の割合（数と人口の重み）・国ごとの幅（max−min）の中央値。
  P3 向きが変わる数（列 localPriceMultiplier がある生だけ）：主食と上位 3 財で、値段と自己費用（MC×費用の物価×乗数）の大小が乗数 1 で入れ替わる州×四半期×財の数。
      down＝乗数<1（費用が上がる側）で 値段>旧の自己費用 かつ 値段≦新の自己費用・up＝乗数>1 で 値段≦旧 かつ 値段>新。
  R1 記録：本土の州（popK≥20・Colonial でない）で、本土の 1 人あたり貯蓄が最大の州（金融中心）と最小の州（辺境）の 1 人あたり名目所得の比の中央値と p90。
  R2 記録：同じ国・同じ四半期・同じ主食の財の州（2 つ以上）の主食の値段の max/min の中央値と p90。
  R3 記録：同じ州・同じ主食の財の続く四半期で主食の値段が 100 倍以上か 1/100 以下に動いた件数。
  R4 記録：主食の値段≦主食の自己費用（MC×費用の物価×乗数・乗数の列が無い生は 1）の州×四半期の数（市場の買い値が自己費用に勝つ州）。
"""
import sys, os, statistics as st

def seeds_of(s):
    a, b = s.split('-'); return range(int(a), int(b) + 1)

def fl(x):
    try: return float(x)
    except ValueError: return float('nan')

def q(v, p):
    if not v: return float('nan')
    v = sorted(v); return v[min(len(v) - 1, int(p * len(v)))]

def read_seed(path):
    out = dict(nq=0, nq_spread=0, rows=0, floor=0, ceil=0, popAll=0.0, popFloor=0.0, popCeil=0.0, ranges=[],
               down=0, up=0, cmp=0, wage=[], px=[], jump=0, beat=0, staple_rows=0, haslpm=False)
    with open(path, encoding='utf-8') as f:
        hdr = f.readline().rstrip('\r\n').split('\t'); ix = {h: i for i, h in enumerate(hdr)}
        haslpm = 'localPriceMultiplier' in ix; out['haslpm'] = haslpm
        cur = None; grp = []
        last = {}   # 州 → (主食の財, 値段)
        def flush(g):
            if not g: return
            by = {}
            for r in g: by.setdefault(r['nation'], []).append(r)
            for nat, rs in by.items():
                live = [r for r in rs if r['popK'] > 0]
                if len(live) >= 2:
                    out['nq'] += 1
                    pl = [r['rpl'] for r in live if r['rpl'] == r['rpl']]
                    if pl and max(pl) > min(pl) * (1 + 1e-12): out['nq_spread'] += 1
                    if haslpm:
                        lp = [r['lpm'] for r in live]; out['ranges'].append(max(lp) - min(lp))
                main = [r for r in live if r['tier'] != 'Colonial' and r['popK'] >= 20 and r['spm'] == r['spm']]
                if len(main) >= 2:
                    hi = max(main, key=lambda r: (r['spm'], r['region'])); lo = min(main, key=lambda r: (r['spm'], r['region']))
                    if hi is not lo and lo['earn'] > 0 and hi['earn'] > 0:
                        out['wage'].append((hi['earn'] / hi['popK']) / (lo['earn'] / lo['popK']))
                sg = {}
                for r in live:
                    if r['sg'] not in ('', '-', '-1') and r['sp'] > 0: sg.setdefault(r['sg'], []).append(r['sp'])
                for v in sg.values():
                    if len(v) >= 2: out['px'].append(max(v) / min(v))
        for line in f:
            a = line.rstrip('\r\n').split('\t')
            qq = a[ix['quarter']]
            if qq != cur: flush(grp); grp = []; cur = qq
            popK = fl(a[ix['popK']])
            lpm = fl(a[ix['localPriceMultiplier']]) if haslpm else 1.0
            cpl = fl(a[ix['costPriceLevel']])
            r = dict(nation=a[ix['nation']], region=a[ix['region']], tier=a[ix['tier']], popK=popK, lpm=lpm,
                     rpl=fl(a[ix['regionPriceLevel']]), spm=fl(a[ix['savingsPerCapitaOverMainland']]),
                     earn=fl(a[ix['earnedGrossPerMonth']]), sg=a[ix['stapleGood']], sp=fl(a[ix['staplePrice']]))
            grp.append(r)
            if popK > 0:
                out['rows'] += 1; out['popAll'] += popK
                if haslpm:
                    if lpm <= 0.7 + 1e-9: out['floor'] += 1; out['popFloor'] += popK
                    if lpm >= 1.45 - 1e-9: out['ceil'] += 1; out['popCeil'] += popK
                for k in ('staple', 'top1', 'top2', 'top3'):
                    p = fl(a[ix[k + 'Price']]); mc = fl(a[ix[k + ('MarginalCost')]])
                    if not (p == p and mc == mc and mc > 0 and p > 0): continue
                    own = mc * cpl * lpm
                    if k == 'staple':
                        out['staple_rows'] += 1
                        if p <= own: out['beat'] += 1
                    if haslpm:
                        out['cmp'] += 1
                        new = mc * cpl
                        if lpm < 1 and p > own and p <= new: out['down'] += 1
                        if lpm > 1 and p <= own and p > new: out['up'] += 1
                key = r['region']; sp = r['sp']
                if r['sg'] not in ('', '-', '-1') and sp > 0:
                    pr = last.get(key)
                    if pr and pr[0] == r['sg'] and (sp >= 100 * pr[1] or sp * 100 <= pr[1]): out['jump'] += 1
                    last[key] = (r['sg'], sp)
        flush(grp)
    return out

def summarize(label, d, seeds, w):
    tot = dict(nq=0, nq_spread=0, rows=0, floor=0, ceil=0, popAll=0.0, popFloor=0.0, popCeil=0.0, down=0, up=0, cmp=0, jump=0, beat=0, staple_rows=0)
    ranges, wage, px = [], [], []; haslpm = None
    w(f"== {label}: {d}")
    w("seed\tnq\tnqSpread>1\tshareSpread\tfloorShare\tceilShare\tpopFloorShare\tpopCeilShare\tnatRangeMed\tflipDown\tflipUp\tcmp\twageRatioMed\tstaplePxSpreadMed\tjump100\tstapleBeatOwn\tstapleRows")
    for s in seeds:
        p = os.path.join(d, f'cearn_s{s}.tsv')
        if not os.path.exists(p): w(f"{s}\tMISSING"); continue
        o = read_seed(p); haslpm = o['haslpm'] if haslpm is None else haslpm
        for k in tot: tot[k] += o[k]
        ranges += o['ranges']; wage += o['wage']; px += o['px']
        sh = o['nq_spread'] / o['nq'] if o['nq'] else float('nan')
        fs = o['floor'] / o['rows'] if o['rows'] else float('nan'); cs = o['ceil'] / o['rows'] if o['rows'] else float('nan')
        pf = o['popFloor'] / o['popAll'] if o['popAll'] else float('nan'); pc = o['popCeil'] / o['popAll'] if o['popAll'] else float('nan')
        w(f"{s}\t{o['nq']}\t{o['nq_spread']}\t{sh:.4f}\t{fs:.4f}\t{cs:.4f}\t{pf:.4f}\t{pc:.4f}\t{q(o['ranges'],0.5):.4f}\t{o['down']}\t{o['up']}\t{o['cmp']}\t{q(o['wage'],0.5):.4f}\t{q(o['px'],0.5):.4f}\t{o['jump']}\t{o['beat']}\t{o['staple_rows']}")
    nq = tot['nq']
    w(f"SUM\tnq={nq}\tnqSpread={tot['nq_spread']}\tshareSpread={tot['nq_spread']/nq if nq else float('nan'):.5f}")
    if haslpm:
        w(f"SUM\tP2 floorShare={tot['floor']/tot['rows']:.4f}\tceilShare={tot['ceil']/tot['rows']:.4f}\tpopFloorShare={tot['popFloor']/tot['popAll']:.4f}\tpopCeilShare={tot['popCeil']/tot['popAll']:.4f}\tnatRangeMed={q(ranges,0.5):.4f}\tnatRangeP90={q(ranges,0.9):.4f}")
        w(f"SUM\tP3 flipDown={tot['down']}\tflipUp={tot['up']}\tcmp={tot['cmp']}\tflipShare={(tot['down']+tot['up'])/tot['cmp'] if tot['cmp'] else float('nan'):.5f}")
    else:
        w("SUM\tP2・P3 は乗数の列が無い生（腕）では出さない")
    w(f"SUM\tR1 wageRatioMed={q(wage,0.5):.4f}\twageRatioP90={q(wage,0.9):.4f}\tn={len(wage)}")
    w(f"SUM\tR2 staplePxSpreadMed={q(px,0.5):.4f}\tP90={q(px,0.9):.4f}\tn={len(px)}")
    w(f"SUM\tR3 jump100={tot['jump']}")
    w(f"SUM\tR4 stapleBeatOwn={tot['beat']}\tstapleRows={tot['staple_rows']}\tshare={tot['beat']/tot['staple_rows'] if tot['staple_rows'] else float('nan'):.4f}")
    return tot

def main():
    args = sys.argv[1:]
    base, arm = args[0], args[1]
    seeds = seeds_of(args[args.index('--seeds') + 1]) if '--seeds' in args else range(1, 11)
    out = args[args.index('--out') + 1] if '--out' in args else None
    lines = []
    def w(s): lines.append(s); print(s, flush=True)
    tb = summarize('base', base, seeds, w)
    if arm != '-':
        ta = summarize('arm', arm, seeds, w)
        sh = ta['nq_spread'] / ta['nq'] if ta['nq'] else float('nan')
        # 狙いの観測量（P1）：腕で州の物価が国の物価と同じ＝州の間の幅が 1 を超える国×四半期が 0.1% 未満（国の境の移り変わりの縁を許す）。旗 0（基線）では落ちる。
        w(f"TARGET P1 arm shareSpread={sh:.5f} (<0.001 で働いた) base={tb['nq_spread']/tb['nq'] if tb['nq'] else float('nan'):.5f} -> {('OK' if sh < 0.001 else 'NG') if ta['nq'] else '読めない（cearn_s が無い）'}")
    else:
        sh = tb['nq_spread'] / tb['nq'] if tb['nq'] else float('nan')
        w(f"TARGET P1 (基線を腕と見なした旗 0 の確かめ) shareSpread={sh:.5f} -> {('OK' if sh < 0.001 else 'NG（旗 0 で落ちる）') if tb['nq'] else '読めない（cearn_s が無い）'}")
    if out:
        with open(out, 'wb') as f: f.write(('\n'.join(lines) + '\n').encode('utf-8'))

if __name__ == '__main__':
    main()
