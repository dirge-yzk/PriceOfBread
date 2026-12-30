# (2388) 線 c377hc の反証（低）への足し：read_hc.py ③ の国×年ごとに、その国が居た種の数（基線・線）を並べる。10 種に足りない国は〈止めて読む線の外〉。読むだけ・判定の式は変えない。
#   python -I -X utf8 seeds_in.py <基線 M> <基線 S11> <線 M> <線 S11>
import collections as C, sys
N = '日本 アメリカ 清 ロシア イギリス フランス'.split(); Y = (1913, 1949)


def cnt(d, seeds):
    o = C.Counter()
    for s in seeds:
        seen = set()
        with open(f'{d}/mbilln_s{s}.tsv', encoding='utf-8-sig') as f:
            h = f.readline().rstrip('\r\n').split('\t'); a, b, q = h.index('nation'), h.index('year'), h.index('quarters')
            for l in f:
                t = l.rstrip('\r\n').split('\t')
                if float(t[q]) > 0 and int(t[b]) in Y: seen.add((t[a], int(t[b])))
        for k in seen: o[k] += 1
    return o


b1, b2, l1, l2 = sys.argv[1:5]; R = [cnt(b1, range(1, 11)), cnt(l1, range(1, 11)), cnt(b2, range(11, 21)), cnt(l2, range(11, 21))]
print('国\t年\tM 基線\tM 線\tS11 基線\tS11 線')
for n in N:
    for y in Y:
        v = [r[n, y] for r in R]; print(n, y, *v, '' if min(v) == 10 else '〈止めて読む線の外〉', sep='\t')
