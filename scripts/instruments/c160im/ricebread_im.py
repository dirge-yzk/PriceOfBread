# (1479) c160im 記録：パリとリヨンの米とパンの値の比（1830・1870・1913 年）。read_ricebread_1130.md §1-3 の解き方。
#   subst_s の stapleNeedWeightedPrice（主食の BaseNeed で重みを付けた州の値・InstrumentsLandbase.cs の LbStaplePrice と同じ式）から、
#   sellr_s の同じ四半期（sellr は年に 1 回・その年の最初の四半期 q）の他の主食（パン・野菜・ジャガイモ・トウモロコシ）の値を引いて米を解く：
#     米 = (S×1.10 − 0.55×パン − 0.25×野菜 − 0.06×ジャガイモ − 0.04×トウモロコシ) ÷ 0.20   （BaseNeed は Catalog.cs:86・:131・:138・:147・:148）
#   sellr に米の行があればそれを使う（解かない）。他の主食が 1 つでも欠ければ〈解けない〉＝書かない。÷0.20 で誤差は約 5.5 倍に膨らむ（記録だけ）。
#   使い方: python -X utf8 -I ricebread_im.py <ins> [<ins> ...]
import sys, os, statistics as st

NEED = {'パン': 0.55, '米': 0.20, '野菜': 0.25, 'ジャガイモ': 0.06, 'トウモロコシ': 0.04}
REG = ['パリ', 'リヨン']
YEARS = ['1830', '1870', '1913']


def read_sellr(p):
    out = {}  # (region, year) -> (q, {good: price})
    with open(p, encoding='utf-8') as fh:
        hdr = fh.readline().rstrip('\n').split('\t')
        iy, iq, ir, ig, ip = (hdr.index(k) for k in ('year', 'q', 'region', 'good', 'price'))
        for ln in fh:
            c = ln.rstrip('\n').split('\t')
            if c[ir] not in REG or c[iy] not in YEARS or c[ig] not in NEED:
                continue
            e = out.setdefault((c[ir], c[iy]), [c[iq], {}])
            if e[0] == c[iq]:
                e[1][c[ig]] = float(c[ip])
    return out


def read_subst(p, want):
    out = {}
    with open(p, encoding='utf-8') as fh:
        hdr = fh.readline().rstrip('\n').split('\t')
        iq, ir, isp = hdr.index('quarter'), hdr.index('region'), hdr.index('stapleNeedWeightedPrice')
        for ln in fh:
            c = ln.rstrip('\n').split('\t')
            if (c[ir], c[iq]) in want:
                out[(c[ir], c[iq])] = float(c[isp])
    return out


def solve(d, s):
    ps, pb = os.path.join(d, f'sellr_s{s}.tsv'), os.path.join(d, f'subst_s{s}.tsv')
    if not (os.path.exists(ps) and os.path.exists(pb)):
        return {}
    sr = read_sellr(ps)
    sb = read_subst(pb, {(r, v[0]) for (r, y), v in sr.items()})
    res = {}
    for (r, y), (q, px) in sr.items():
        if 'パン' not in px:
            continue
        if '米' in px:
            rice = px['米']; how = 'sellr'
        else:
            S = sb.get((r, q))
            others = [g for g in NEED if g != '米']
            if S is None or any(g not in px for g in others):
                continue
            rice = (S * 1.10 - sum(NEED[g] * px[g] for g in others)) / NEED['米']; how = '解いた'
        res[(r, y)] = (rice, px['パン'], how)
    return res


def main():
    for d in sys.argv[1:]:
        print(f'# ricebread_im.py {d}（種 1〜10・米÷パン＝同じ 1 単位の値の比・需要で重みを付けない州の値）')
        allr = {}
        for s in range(1, 11):
            for k, v in solve(d, s).items():
                allr.setdefault(k, []).append((s,) + v)
        for r in REG:
            for y in YEARS:
                v = allr.get((r, y), [])
                ok = [x for x in v if x[1] > 0 and x[2] > 0]
                if not ok:
                    print(f'  {r} {y}：解けない（種 {len(v)}）'); continue
                rat = [x[1] / x[2] for x in ok]
                print(f'  {r} {y}：種 {len(ok)}（sellr {sum(1 for x in ok if x[3] == "sellr")}）・米 中央 {st.median([x[1] for x in ok]):.3f}・パン 中央 {st.median([x[2] for x in ok]):.3f}・米÷パン 中央 {st.median(rat):.3f}（最小 {min(rat):.3f}・最大 {max(rat):.3f}）・米＜パン の種 {sum(1 for x in rat if x < 1)}')
                bad = len(v) - len(ok)
                if bad:
                    print(f'    米が 0 以下に解けた種 {bad}（解けない扱い）')


main()
