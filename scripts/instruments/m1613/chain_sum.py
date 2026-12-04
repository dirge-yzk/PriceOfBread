# (1613) 合流の記録の台本：read_s2_m1613.sh の nation_chain.txt（c185s2/nation_chain.py の出力を種×国で並べた物）を数える（採否に使わない）。
#   (a) 小麦粉とパンの能力÷産出が 10 倍を超える 種×国×年×財 の件数（基線と腕を同じ台本で）＝s2 の反証役 v2 の中 4。
#   (b) 普（プロイセン）の食の鎖の産出（小麦粉＋パン）の 腕÷基線 の 1851〜1951 年の中央が 0.5 未満の種の数＝s2 の反証役 pv の中 3。
#   使い方: python -I -X utf8 chain_sum.py <nation_chain.txt>
import sys, statistics
rows = []; seed = None; nation = None
lines = open(sys.argv[1], 'rb').read().decode('utf-8').splitlines()
i = 0
order = ['プロイセン', 'フランス', 'イギリス', 'ロシア', '日本', '清']; k = 0
for ln in lines:
    if ln.startswith('#種 '):
        seed = int(ln.split()[1]); nation = order[k % 6]; k += 1; continue
    c = ln.split('\t')
    if len(c) < 8 or c[0] == '年': continue
    def ba(s):
        b, a = s.split('/'); return float(b), float(a)
    cap = ba(c[4]); out = ba(c[5])
    rows.append((seed, nation, int(c[0]), c[1], cap, out, c[6]))
def over10(cap, out): return out > 0 and cap / out > 10
nb = sum(1 for r in rows if over10(r[4][0], r[5][0])); na = sum(1 for r in rows if over10(r[4][1], r[5][1]))
print('(a) 能力÷産出＞10 の 種×国×年×財：基線 %d・腕 %d（行 %d）' % (nb, na, len(rows)))
for g in ('小麦粉', 'パン'):
    print('    %s：基線 %d・腕 %d' % (g, sum(1 for r in rows if r[3] == g and over10(r[4][0], r[5][0])), sum(1 for r in rows if r[3] == g and over10(r[4][1], r[5][1]))))
for n in order:
    print('    %s：基線 %d・腕 %d' % (n, sum(1 for r in rows if r[1] == n and over10(r[4][0], r[5][0])), sum(1 for r in rows if r[1] == n and over10(r[4][1], r[5][1]))))
seeds = sorted({r[0] for r in rows}); hit = []
for s in seeds:
    rs = []
    for y in range(1851, 1952, 10):
        b = sum(r[5][0] for r in rows if r[0] == s and r[1] == 'プロイセン' and r[2] == y)
        a = sum(r[5][1] for r in rows if r[0] == s and r[1] == 'プロイセン' and r[2] == y)
        if b > 0: rs.append(a / b)
    m = statistics.median(rs) if rs else float('nan')
    hit.append(m < 0.5)
    print('(b) 種 %d 普の食の鎖の産出 腕÷基線 1851〜1951 の中央 %.3f（年 %d）' % (s, m, len(rs)))
print('(b) 中央が 0.5 未満の種 %d/%d' % (sum(hit), len(seeds)))
# (c) 食の鎖の頭数（6 国の和）の 腕÷基線 の種の中央（年ごと・財ごと）＝s2 の §6 の〈粉ひき・パン焼きの工場の頭数〉の代わり（slot_share.py は slotcmp_s の書く年〔1791・1801…〕を既定の年に持たない）。
def hd(r, side): return float(r[6].split('/')[side])
for g in ('小麦粉', 'パン'):
    out = []
    for y in (1801, 1851, 1901, 1941):
        rs = []
        for s in seeds:
            b = sum(hd(r, 0) for r in rows if r[0] == s and r[2] == y and r[3] == g)
            a = sum(hd(r, 1) for r in rows if r[0] == s and r[2] == y and r[3] == g)
            if b > 0: rs.append(a / b)
        out.append('%d %.3f' % (y, statistics.median(rs)) if rs else '%d -' % y)
    print('(c) %s の頭数 腕÷基線（種の中央）：%s' % (g, '・'.join(out)))
