# (2011) 合流：mu の反証役 v 低 1・v2 低 4 の記録（門ではない）＝開幕の越境の量の 腕÷基線 を種ごとに。
# 使い方: python -I -X utf8 xb_early.py <基線の生> <腕の生> <種の起点> <種の数>
# 出力: 種ごとに 最初の 4 四半期（1783 の 4 行）と 1783〜1787 年（5 年）の crossBorderOutKPerQuarter の和（activeFlag=1）の 基線・腕・比。最後に和の行。
import sys
base, arm, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])


def read(d, s):
    q4 = y5 = 0.0
    seen = []
    with open(f'{d}/region_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        ix = {k: i for i, k in enumerate(h)}
        for line in f:
            c = line.rstrip('\n').split('\t')
            if c[ix['activeFlag']] != '1':
                continue
            yq = (int(c[ix['year']]), int(c[ix['quarter']]))
            if yq not in seen:
                seen.append(yq)   # 表は時の順＝最初に見た 4 つの (年, 四半期) が開幕の 4 四半期
            x = float(c[ix['crossBorderOutKPerQuarter']])
            if yq in seen[:4]:
                q4 += x
            if yq[0] < 1788:
                y5 += x
    return q4, y5


r = lambda a, b: f'{a / b:.3f}' if b > 0 else 'nan'
print('seed\tbase_q4\tarm_q4\tr_q4\tbase_y5\tarm_y5\tr_y5')
T = [0.0] * 4
for s in range(s0, s0 + n):
    bq, by = read(base, s)
    aq, ay = read(arm, s)
    T[0] += bq; T[1] += aq; T[2] += by; T[3] += ay
    print(f'{s}\t{bq:.3f}\t{aq:.3f}\t{r(aq, bq)}\t{by:.3f}\t{ay:.3f}\t{r(ay, by)}')
print(f'sum\t{T[0]:.3f}\t{T[1]:.3f}\t{r(T[1], T[0])}\t{T[2]:.3f}\t{T[3]:.3f}\t{r(T[3], T[2])}')
