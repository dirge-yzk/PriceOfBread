# (2018) c291fa 線 A の紙の台本（読むだけ・記録）。nation_s の 4 列（foreignDebt・foreignBondClaims・fxRate・州の数）だけを読み、エンジンの関数を呼ばない。
# 呼び方： python -I -X utf8 gate_fa.py <腕の生のフォルダ> [種の起点=1] [種の数=10]
#   例（M の 10 種）：gate_fa.py <M>/ins 1 10 ／ S11：gate_fa.py <S11>/ins 11 10
# 出すもの（全て記録・採否の門は単体の試験 SelfClaimReturnTests）：
#   (a) 国が消えた四半期ごと（消えた国の州を一番多く受けた国を吸う国と読む）に
#       前の行の値で x1＝C_r×D_p/ΣD・x2＝C_p×D_r/ΣD（金建て・x2 は吸う国の外債が D_r の分だけ増えた＝引き継いだ時だけ）・
#       吸う国と吸われる国の債権の和の比（前）と吸う国の債権の比（後）の比 ratio＝後÷前・線 A の予言の ratio（前の値から）。
#       〈下がった〉＝予言の下がり（1−予言の ratio）が 0.1 以上（基線の ratio の揺れは ±7% まで＝m2011 の 10 種）の件で、測った ratio ≤ 1−予言の下がり÷2。
#   (b) 他国の債権が 0 に切られた四半期の数（最大の持ち手を除く債権の和が 1 超から 1e-6 未満へ）。
#   (c) 世界の(債権−外債)の差の 1 四半期の跳ねの最大と、国が消えた四半期の跳ねの最大。
#   (d) 1 国が世界の債権の 50% 超を持つ四半期の数（記録・止める線にしない）。
import sys, csv, collections, os

def load(path):
    rows = collections.defaultdict(dict)
    with open(path, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t', quoting=csv.QUOTE_NONE); h = next(r); ix = {}
        for i, k in enumerate(h): ix.setdefault(k, i)   # 同じ名の列が 2 つある（coreRegions）＝最初の列
        need = ['quarter', 'nation', 'nationUid', 'fxRate', 'foreignDebt', 'foreignBondClaims', 'coreRegions', 'integratedRegions', 'colonialRegions', 'nonCoreRegions']
        for row in r:
            if len(row) < len(h): continue
            x = {k: row[ix[k]] for k in need}
            rows[int(x['quarter'])][x['nationUid']] = x
    return rows

def f(x, k): return float(x[k])
def gold(x, k): return f(x, k) * f(x, 'fxRate')
def nreg(x): return sum(int(float(x[k] or 0)) for k in ('coreRegions', 'integratedRegions', 'colonialRegions'))   # nonCoreRegions は州の名の並び＝数えない

def seed(path):
    rows = load(path); qs = sorted(rows)
    ev = []; wipes = 0; big = 0; maxjump = 0.0; evjump = 0.0
    gap = {q: sum(gold(x, 'foreignBondClaims') - gold(x, 'foreignDebt') for x in rows[q].values()) for q in qs}
    prevoth = None
    for q in qs:
        C = sum(gold(x, 'foreignBondClaims') for x in rows[q].values())
        top = max(rows[q].values(), key=lambda x: gold(x, 'foreignBondClaims'))
        oth = C - gold(top, 'foreignBondClaims')
        if prevoth is not None and prevoth > 1 and oth < 1e-6: wipes += 1
        prevoth = oth
        if C > 1e-9 and gold(top, 'foreignBondClaims') > 0.5 * C: big += 1
    for p, q in zip(qs, qs[1:]):
        j = abs(gap[q] - gap[p]); maxjump = max(maxjump, j)
        gone = [u for u in rows[p] if u not in rows[q]]
        if gone: evjump = max(evjump, j)
        for u in gone:
            g0 = rows[p][u]
            gains = [(nreg(rows[q][v]) - nreg(rows[p][v]), v) for v in rows[q] if v in rows[p]]
            gains.sort(key=lambda t: -t[0])
            if not gains or gains[0][0] <= 0: ev.append((q, g0['nation'], None)); continue
            v = gains[0][1]; p0 = rows[p][v]; p1 = rows[q][v]
            SD = sum(gold(x, 'foreignDebt') for x in rows[p].values()); SC = sum(gold(x, 'foreignBondClaims') for x in rows[p].values())
            SC1 = sum(gold(x, 'foreignBondClaims') for x in rows[q].values())
            cR, dR, cP, dP = gold(g0, 'foreignBondClaims'), gold(g0, 'foreignDebt'), gold(p0, 'foreignBondClaims'), gold(p0, 'foreignDebt')
            inh = dR > 1e-9 and gold(p1, 'foreignDebt') - dP > 0.5 * dR
            x1 = cR * dP / SD if SD > 1e-9 else 0.0; x2 = (cP * dR / SD if SD > 1e-9 else 0.0) if inh else 0.0
            pre = (cP + cR) / SC if SC > 1e-9 else float('nan'); post = gold(p1, 'foreignBondClaims') / SC1 if SC1 > 1e-9 else float('nan')
            pred_post = (cP + cR - x1 - x2) / (SC - x1 - x2) if SC - x1 - x2 > 1e-9 else float('nan')
            ev.append((q, g0['nation'], dict(parent=p0['nation'], cR=cR, cP=cP, dR=dR, dP=dP, SD=SD, SC=SC, x=x1 + x2, inh=inh,
                                             pre=pre, post=post, ratio=post / pre if pre > 0 else float('nan'), pred=pred_post / pre if pre > 0 else float('nan'))))
    return ev, wipes, big, maxjump, evjump

def main():
    d = sys.argv[1]; s0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1; ns = int(sys.argv[3]) if len(sys.argv) > 3 else 10
    tot = dict(ev=0, mat=0, drop=0, wipes=0, bigseeds=0)
    for s in range(s0, s0 + ns):
        p = os.path.join(d, f'nation_s{s}.tsv')
        if not os.path.exists(p): print(f's{s}: 無い'); continue
        ev, wipes, big, mj, ej = seed(p)
        tot['wipes'] += wipes; tot['bigseeds'] += 1 if big else 0
        print(f's{s}: 消えた国 {len(ev)}・0 に切られた四半期 {wipes}・50%超の四半期 {big}・差の跳ねの最大 {mj:.3g}（国が消えた四半期 {ej:.3g}）')
        for q, name, e in ev:
            tot['ev'] += 1
            if e is None: print(f'   q{q} {name}: 吸う国なし'); continue
            mat = 1 - e['pred'] >= 0.1; dropped = mat and e['ratio'] <= 1 - (1 - e['pred']) / 2
            tot['mat'] += mat; tot['drop'] += dropped
            if e['SC'] > 1 or mat:
                print(f"   q{q} {name}→{e['parent']}: C_r={e['cR']:.4g} C_p={e['cP']:.4g} D_r={e['dR']:.4g} D_p={e['dP']:.4g} ΣD={e['SD']:.4g} 引継={int(e['inh'])} "
                      f"x={e['x']:.4g} 比 前{e['pre']:.3f}→後{e['post']:.3f} ratio={e['ratio']:.3f} 予言={e['pred']:.3f}{' 下がった' if dropped else ''}")
    print(f"計：消えた国 {tot['ev']}・予言の下がり 10% 以上 {tot['mat']}・うち下がった {tot['drop']}・0 に切られた四半期 {tot['wipes']}・50%超のある種 {tot['bigseeds']}")

main()
