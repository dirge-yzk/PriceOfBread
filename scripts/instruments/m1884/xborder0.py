# (1884) 合流（波260）：越境の運賃の支払いが 0 の国×年を、基線の生と腕の生で並べる（c260tt の反証役 v の高〈仏の清算が成約しない〉を世界で読むための記録の台本）。
# 使い方: python -I -X utf8 xborder0.py <基線の生> <腕の生> <種の起点> <種の数>
# 読む表は trnation_s<種>.tsv だけ（列 freightPaidGoldPerYear − freightPaidDomesticGoldPerYear＝越境の運賃の支払い）。エンジンの関数は呼ばない。
# 出力：種ごとの 0 の国×年の数（基線・腕）と、腕だけで 3 年以上続けて 0 になった国（同じ種の基線では 3 年以上の 0 の続きが無い国）。
import sys, os
base, arm, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])

def load(d, s):
    p = os.path.join(d, f'trnation_s{s}.tsv')
    if not os.path.exists(p):
        return None
    rows = open(p, 'rb').read().decode('utf-8').split('\n')
    h = rows[0].rstrip('\r').split('\t')
    iy, ino = h.index('year'), h.index('nation')
    ip, idm = h.index('freightPaidGoldPerYear'), h.index('freightPaidDomesticGoldPerYear')
    z = {}
    cnt = 0
    tot = 0
    for r in rows[1:]:
        c = r.rstrip('\r').split('\t')
        if len(c) <= max(ip, idm):
            continue
        tot += 1
        x = float(c[ip]) - float(c[idm])
        if x <= 0:
            cnt += 1
            z.setdefault(c[ino], []).append(int(c[iy]))
    return cnt, tot, z

def runs3(years):
    ys = sorted(set(years)); best = cur = 0; prev = None
    for y in ys:
        cur = cur + 1 if prev is not None and y == prev + 1 else 1
        best = max(best, cur); prev = y
    return best >= 3

allb = alla = 0
newnat = {}
for s in range(s0, s0 + n):
    b, a = load(base, s), load(arm, s)
    if b is None or a is None:
        print(f'seed {s}: 表が無い base={b is not None} arm={a is not None}')
        continue
    allb += b[0]; alla += a[0]
    nb = {k for k, v in b[2].items() if runs3(v)}
    na = {k for k, v in a[2].items() if runs3(v)}
    only = sorted(na - nb)
    for k in only:
        newnat[k] = newnat.get(k, 0) + 1
    print(f'seed {s}: zero base={b[0]}/{b[1]} arm={a[0]}/{a[1]} arm_only_runs3={len(only)} {" ".join(only[:12])}')
print(f'TOTAL zero base={allb} arm={alla} ratio={(alla / allb) if allb else float("nan"):.3f}')
print('arm_only_runs3 nations (seeds): ' + ' '.join(f'{k}({v})' for k, v in sorted(newnat.items(), key=lambda t: -t[1])))
half = [k for k, v in newnat.items() if v >= (n + 1) // 2]
print(f'HALF_SEEDS_NEW_RUNS3 {len(half)} {" ".join(half)}')
