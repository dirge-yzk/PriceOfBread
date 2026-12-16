# (1970) c282cb 紙の台本：nation_s の列 foreignBondClaims・foreignDebt・fxRate から、線 B の予言の量を数える。
# 使い方: python -I -X utf8 paper.py <生のフォルダ> <種の起点> <種の数> [ラベル]
# 数える量（全て記録・門は単体の試験だけ）:
#  cut0  : 前の四半期に債権 > 1e-6 で、今の四半期に債権 <= 1e-12 になった国×四半期（両方の四半期に居る国）
#  move  : 前の四半期に債権 > 0 の国×四半期のうち、債権が動いた割合（相対 1e-12 を超える差）
#  gap   : 世界の和の差 Σ(債権×為替)−Σ(外債×為替)（末の値・|差|÷Σ外債 > 1e-6 の四半期の数）
#  esp   : スペインの外債 > 0 かつ債権 > 0 の四半期の数（自分向けの分が残る＝線 A まで）
import sys, os
raw, s0, ns = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
lab = sys.argv[4] if len(sys.argv) > 4 else os.path.basename(raw.rstrip('/'))
tot = dict(cut0=0, mv=0, mvn=0, gapq=0, q=0)
for s in range(s0, s0 + ns):
    p = os.path.join(raw, f"nation_s{s}.tsv")
    if not os.path.exists(p): print(f"{lab}\tseed{s}\tMISSING"); continue
    with open(p, 'r', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        iq, ina, ifx, ifd, icl = h.index('quarter'), h.index('nation'), h.index('fxRate'), h.index('foreignDebt'), h.index('foreignBondClaims')
        rows = {}
        for line in f:
            c = line.rstrip('\n').split('\t')
            try: q = int(c[iq]); fx = float(c[ifx]); fd = float(c[ifd]); cl = float(c[icl])
            except (ValueError, IndexError): continue
            rows.setdefault(q, {})[c[ina]] = (fx, fd, cl)
    qs = sorted(rows); cut0 = 0; mv = 0; mvn = 0; gapq = 0; esp = 0; cutn = {}
    q0 = rows[qs[0]]; c0 = sum(v[2] * v[0] for v in q0.values()); d0 = sum(v[1] * v[0] for v in q0.values())
    for a, b in zip(qs, qs[1:]):
        ra, rb = rows[a], rows[b]
        for na, (fx, fd, cl) in rb.items():
            if na in ra:
                pc = ra[na][2]
                if pc > 1e-6 and cl <= 1e-12: cut0 += 1; cutn[na] = cutn.get(na, 0) + 1
                if pc > 0:
                    mvn += 1
                    if abs(cl - pc) > 1e-12 * max(1.0, abs(pc)): mv += 1
        sc = sum(v[2] * v[0] for v in rb.values()); sd = sum(v[1] * v[0] for v in rb.values())
        if abs(sc - sd) > 1e-6 * max(1.0, sd): gapq += 1
        e = rb.get('スペイン')
        if e and e[1] > 0 and e[2] > 0: esp += 1
    last = rows[qs[-1]]; sc = sum(v[2] * v[0] for v in last.values()); sd = sum(v[1] * v[0] for v in last.values())
    top = ','.join(f"{k}:{v}" for k, v in sorted(cutn.items(), key=lambda x: -x[1])[:4])
    print(f"{lab}\tseed{s}\tq={len(qs)}\topen_claims={c0:.1f}\topen_debt={d0:.1f}\tcut0={cut0}\tmove={mv}/{mvn}\tgap_end={sc - sd:.1f}\tgapq={gapq}\tesp_both={esp}\tcut0_by={top}")
    tot['cut0'] += cut0; tot['mv'] += mv; tot['mvn'] += mvn; tot['gapq'] += gapq; tot['q'] += len(qs) - 1
print(f"{lab}\tTOTAL\tcut0={tot['cut0']}\tmove={tot['mv']}/{tot['mvn']}\tgapq={tot['gapq']}/{tot['q']}")
