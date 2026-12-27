# (2327) arrears_read.py <腕の生> <相手の生> <種の始> <種の終>：外国の利子の線の記録の行（門でも止める線でもない）。
# 行①＝取り立てで外国へ払った利子が累計に載った月（arrears_s で owes=1・払えた率が 1−1e-12 以上・arrNewMonth＞1e-9。払えた率が 1 を割る月は払えない分と混ざるので数えない＝下の数え）
# 行②＝不履行の起きた国（nation_s の sovereignDefaultCumulativeCount の増えの和）
import os, sys
arm, base, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
def rows(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in cols]
        for l in f:
            v = l.rstrip('\r\n').split('\t'); yield [v[i] for i in I]
def one(d, s):
    p = f'{d}/arrears_s{s}.tsv'; mon = 0; nat = {}; top = 0.0
    if os.path.exists(p):   # 行が 0 の種は表が出ない
        for n, r, o, a, cum in rows(p, ('nation', 'payRate', 'owes', 'arrNewMonth', 'cumNew')):
            if o == '1' and float(r) >= 1 - 1e-12 and float(a) > 1e-9: mon += 1; nat[n] = nat.get(n, 0) + 1; top = max(top, float(cum))
    last = {}; dfl = {}
    for n, c in rows(f'{d}/nation_s{s}.tsv', ('nation', 'sovereignDefaultCumulativeCount')):
        c = int(float(c)); up = c - last.get(n, 0); last[n] = c
        if up > 0: dfl[n] = dfl.get(n, 0) + up
    return mon, nat, top, dfl, os.path.exists(p)
if os.path.exists(f'{base}/mbill_s{s0}.tsv') or not os.path.exists(f'{arm}/mbill_s{s0}.tsv'): print('注意：mbill_s の在りかが〈腕に在り・相手に無い〉でない＝引数の順か木の取り違えを疑う')
R = {}
for nm, d in (('腕', arm), ('相手', base)):
    R[nm] = {s: one(d, s) for s in range(s0, s1 + 1)}
    for s, (mon, nat, top, dfl, ok) in R[nm].items():
        print(nm, f'種{s}', f'載った月 {mon}', f'累計の最大 {top:.3f}', '国 ' + ('・'.join(f'{k}{v}' for k, v in sorted(nat.items(), key=lambda z: -z[1])[:6]) or '無し'), '不履行 ' + ('・'.join(f'{k}{v}' for k, v in dfl.items()) or '0'), '' if ok else '（表なし）', sep='\t')
N = s1 - s0 + 1; c = lambda nm, i: sum(1 for z in R[nm].values() if z[i])
print(f'①外国の利子が累計に載った種の数：腕 {c("腕", 0)}/{N}・相手 {c("相手", 0)}/{N}')
print(f'②不履行の起きた種の数：腕 {c("腕", 3)}/{N}・相手 {c("相手", 3)}/{N}（件数 {sum(sum(z[3].values()) for z in R["腕"].values())}・{sum(sum(z[3].values()) for z in R["相手"].values())}）')
