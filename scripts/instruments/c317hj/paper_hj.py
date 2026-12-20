"""(2114) c317hj 紙の台本（読むだけ・エンジンの関数を呼ばない）。
呼び方: python -I -X utf8 paper_hj.py <生の ins フォルダ> <種の起点> <種の終点> [年の下限=1820]
  例: 基線 M  D:/PoB_work/keep_2106/base_ins 1 10 ／ 基線 S11 E:/PoB_work/keep_2106/a11 11 20（cpop_s が無ければその段は空）
読む表: cpop_s<種>.tsv（層ごと・州ごと・四半期）・subst_s<種>.tsv（州・四半期）・pstaple_s<種>.tsv（州・年）。
出す物（州×四半期・年の下限以後・農民の失業＞0 の行）:
 [A] 職探しの門（行き先の 1 人あたりの現金＞1.5×出どころの 1 人あたりの所得）が開く割合を、旧の規則（現金だけ）と新しい規則（現金＋自給の値・
     それぞれ 0 以下を 0）で同じ盤面から数える＝旧と新の両方を数える計器の代わり（エンジンの規則の式を写さず、設計 §3-1 の文から書いた）。
     行き先＝同じ州の工場労働者と使用人の 1 人あたりの現金の高い方。重みつき（農民の大きさ×失業）の割合も出す。
 [B] 自給の値÷（食べた量×最も安い主食の 1 腹の値段）の比の分布（中央値・90%・99%・最大）と、比が 10 倍以上か 1/10 以下の行の割合、
     その中で自給の値を最も安い主食の値で付け直すと門の向きが変わる行の割合〈推測：食べた量は subst_s の ssEatenEngine＝月の量・
     自給の値は cpop_s の四半期の和÷3〉。
"""
import sys, os

PREMIUM = 1.5  # Coefficients.p03_debt_money.cs:40 PromotionPremium の既定（読むだけ）


def idx(header):
    return {k: i for i, k in enumerate(header.rstrip('\n').split('\t'))}


def pos(x):
    return x if x > 0 else 0.0


def q(v, p):
    if not v:
        return float('nan')
    k = min(len(v) - 1, int(p * (len(v) - 1) + 0.5))
    return v[k]


def main():
    raw, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    ymin = int(sys.argv[4]) if len(sys.argv) > 4 else 1820
    tot = dict(n=0, oc=0, on=0, w=0.0, woc=0.0, won=0.0)
    ratios = []
    far = 0; far_flip = 0; nr = 0
    for s in range(s0, s1 + 1):
        fc = os.path.join(raw, f'cpop_s{s}.tsv')
        if not os.path.exists(fc):
            print(f'seed {s}: cpop_s 無し'); continue
        c0 = {}
        fp = os.path.join(raw, f'pstaple_s{s}.tsv')
        if os.path.exists(fp):
            with open(fp, encoding='utf-8') as f:
                h = idx(f.readline())
                for line in f:
                    x = line.split('\t')
                    try: c0[(x[h['year']], x[h['region']])] = float(x[h['c0CheapestPerBelly']])
                    except ValueError: pass
        eaten = {}
        fs = os.path.join(raw, f'subst_s{s}.tsv')
        if os.path.exists(fs):
            with open(fs, encoding='utf-8') as f:
                h = idx(f.readline())
                for line in f:
                    x = line.split('\t')
                    if int(x[h['year']]) < ymin: continue
                    try: eaten[(x[h['quarter']], x[h['region']])] = float(x[h['ssEatenEngine']])
                    except ValueError: pass
        rows = {}
        with open(fc, encoding='utf-8') as f:
            h = idx(f.readline())
            iq, iy, ir, ic, ik = h['quarter'], h['year'], h['region'], h['className'], h['popK']
            ie, isub, iu = h['earnedSettlePerQuarter'], h['subsistenceValuePerQuarter'], h['unemploymentRate']
            for line in f:
                x = line.split('\t')
                cn = x[ic]
                if cn not in ('農民', '工場労働者', '使用人'): continue
                if int(x[iy]) < ymin: continue
                key = (x[iq], x[ir])
                d = rows.setdefault(key, {'y': x[iy]})
                k = float(x[ik])
                if cn == '農民':
                    d['f'] = (k, float(x[ie]), float(x[isub]), float(x[iu]))
                elif k > 1e-9:
                    v = float(x[ie]) / k
                    if v == v and v > d.get('d', float('-inf')): d['d'] = v
        for key, d in rows.items():
            if 'f' not in d or 'd' not in d: continue
            k, e, sv, u = d['f']
            if not (k > 1e-9) or not (u > 0): continue
            ce, cs = e / k, sv / k
            old = d['d'] > PREMIUM * pos(ce)
            new = d['d'] > PREMIUM * (pos(ce) + pos(cs))
            wt = k * u
            tot['n'] += 1; tot['oc'] += old; tot['on'] += new
            tot['w'] += wt; tot['woc'] += wt * old; tot['won'] += wt * new
            ea = eaten.get(key); cp = c0.get((d['y'], key[1]))
            if ea and cp and ea > 0 and cp > 0 and sv > 0:
                r = (sv / 3.0) / (ea * cp)
                ratios.append(r); nr += 1
                if r >= 10 or r <= 0.1:
                    far += 1
                    alt = d['d'] > PREMIUM * (pos(ce) + ea * cp * 3.0 / k)
                    far_flip += (alt != new)
        print(f'seed {s}: 行 {len(rows)}')
    n = max(tot['n'], 1); w = tot['w'] if tot['w'] > 0 else 1.0
    print(f"[A] 州×四半期（{ymin} 年以後・農民の失業＞0）{tot['n']}")
    print(f"[A] 門が開く割合 旧（現金だけ）{tot['oc']/n:.4f}  新（現金＋自給の値）{tot['on']/n:.4f}")
    print(f"[A] 重み（農民の大きさ×失業）つき 旧 {tot['woc']/w:.4f}  新 {tot['won']/w:.4f}")
    ratios.sort()
    print(f"[B] 比の行 {nr}  中央値 {q(ratios,0.5):.4g}  90% {q(ratios,0.9):.4g}  99% {q(ratios,0.99):.4g}  最大 {ratios[-1] if ratios else float('nan'):.4g}")
    print(f"[B] 比が 10 倍以上か 1/10 以下 {far}（{far/max(nr,1):.4f}）・その中で最も安い主食で付け直すと門の向きが変わる {far_flip}（{far_flip/max(far,1):.4f}）")


if __name__ == '__main__':
    main()
