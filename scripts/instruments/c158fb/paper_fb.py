# -*- coding: utf-8 -*-
"""(1464) c158fb の紙の台本：x＋0.0×InterestRate を x へ書き直す箇所の、旧と新の食い違いの数を基線の生から数える。

使い方: python -X utf8 -I paper_fb.py <生のフォルダ（例 E:/PoB_work/keep_1462/base_ins）> [種の数 10]
読む表: nation_s*.tsv（四半期・全ての国）と s4cost_s*.tsv（年・全ての国）。エンジンの関数を呼ばない。
食い違いが出るのは 0.0×r が 0 でない時だけ＝r が NaN か無限の時。r は表に直接は無い。
  (a) nation_s の bondPolicyRateTermPerYear（＝月平均の PolicyRateBondWeight×IR×兌換の割引）が有限でなく、
      同じ行の bondConvertibilityDiscountMeanFactor（IR を読まない月平均）は有限な行＝IR が有限でない行。
      両方が nan の行は、月平均の月の数が 0 の行（計器の側の空の平均）＝IR を言えないので別に数えるだけ（その国×四半期も (b) の年の行が拾う）。
  (b) s4cost_s の fxBiasMeanRaw（計器の写しの raw の年平均・観測＞0 の行）が有限でない行＝旧の式の値そのものが有限でない行。
  (c) fxBiasMeanRaw の字が負の 0（-0）の行＝符号つきの 0 が表に出る行（旧の式では出ない・新の式でも和の始まりが +0.0 なので出ない見込み）。
三つとも 0 なら、同じ盤面で旧＝新（食い違い 0）。"""
import sys, os, math

def cols(h): return {n: i for i, n in enumerate(h.rstrip('\r\n').split('\t'))}

def main():
    base = sys.argv[1]; nseed = int(sys.argv[2]) if len(sys.argv) > 2 else 10
    na = bad_a = empty_a = nb = bad_b = negz = obs0 = 0
    for s in range(1, nseed + 1):
        with open(os.path.join(base, f'nation_s{s}.tsv'), 'r', encoding='utf-8') as f:
            c = cols(f.readline()); it = c['bondPolicyRateTermPerYear']; idc = c['bondConvertibilityDiscountMeanFactor']
            for ln in f:
                p = ln.rstrip('\r\n').split('\t'); na += 1
                try: v = float(p[it])
                except ValueError: v = float('nan')
                if not math.isfinite(v):
                    try: d = float(p[idc])
                    except ValueError: d = float('nan')
                    if math.isfinite(d): bad_a += 1
                    else: empty_a += 1
        with open(os.path.join(base, f's4cost_s{s}.tsv'), 'r', encoding='utf-8') as f:
            c = cols(f.readline()); io, ir = c['fxBiasObs'], c['fxBiasMeanRaw']
            for ln in f:
                p = ln.rstrip('\r\n').split('\t')
                if int(p[io]) <= 0: obs0 += 1; continue
                nb += 1
                try: v = float(p[ir])
                except ValueError: v = float('nan')
                if not math.isfinite(v): bad_b += 1
                if p[ir].startswith('-0') and v == 0.0: negz += 1
    print(f'# 生: {base}  種: {nseed}')
    print(f'(a) nation_s の行: {na}  金利の項だけが有限でない行: {bad_a}  月平均が空の行（両方 nan・数えるだけ）: {empty_a}')
    print(f'(b) s4cost_s の観測>0 の行: {nb}（観測 0 の行 {obs0}）  fxBiasMeanRaw が有限でない行: {bad_b}')
    print(f'(c) fxBiasMeanRaw が負の 0 の行: {negz}')
    print('食い違いの数（a＋b＋c）:', bad_a + bad_b + negz)

main()
