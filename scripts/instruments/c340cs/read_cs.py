"""(2209) c340cs の読み手：開幕の資本家と使用人を男女半々へ。
使い方：python -I -X utf8 read_cs.py <生のフォルダ> <種（例 1-10）>
  W1（実装が世界に入った確かめ・破れたら採る前に原因を読む）＝〈産む力 1 人あたりの出生〉＝clsflow_s の birthsK（四半期）÷前の四半期の末の pop_s の poolK（人数×少ない方の性の 2 倍の割合）。資本家÷貴族と使用人÷貴族。
  W2（狙いの量）＝〈1 人あたりの出生〉＝birthsK÷前の四半期の sizeK。使用人÷貴族。
  W3（世界の数）＝W2 と同じ量の資本家÷貴族。
  W4（狙いの量）＝W3 と同じ量・同じ帯で、窓だけ 1825〜49 年（四半期 168〜267）。資本家の膨らみが止まったかを、転落で層が崩れる前の年で見る。
  W1〜W3 は 1825〜99 年（四半期 168〜467）の四半期の比の平均を種ごとに取り、0.90〜1.10 に入る種が、比が読める種の 8 割以上（読める種は 5 本以上）なら通る・5 か国とも。
  比が読める種＝その年の間に両方の層の人数が正で貴族の出生が正の四半期が 1 つ以上ある種（国が途中で消えた種は、在った四半期だけで読む）。
記録（門でない）＝人口の割合・雇い手・使用人÷雇い手の所得・1 人の稼ぎ・貯蓄・全ての層の出生の比・政体が替わる年・議席・都市の割合・教育の届いた割合・国の人口。"""
import sys, os, statistics as st
B = sys.argv[1].rstrip('/') + '/'; a, _, b = sys.argv[2].partition('-'); SD = list(range(int(a), int(b or a) + 1))
G5 = ['フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本']; N = G5 + ['ロシア', 'アメリカ', '清', 'ネーデルラント']
NM = {0: '貴族', 1: '農民', 2: '工場労働者', 3: '資本家', 4: '技師', 5: '兵士', 6: '聖職者', 7: '教師', 8: '官僚', 9: '医者', 10: '商人', 11: '職人', 12: '使用人', 13: '研究者'}
YQ = {1784: 7, 1800: 71, 1816: 135, 1850: 271, 1900: 471, 1913: 523, 1949: 667}   # その年の最後の四半期（四半期 0＝1783 年の第 1）
def rows(name, s, want):
    p = B + f'{name}_s{s}.tsv'
    if not os.path.exists(p): return
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(w) for w in want]; m = max(ix)
        for l in f:
            v = l.rstrip('\r\n').split('\t')
            if len(v) > m: yield [v[i] for i in ix], v
def fl(x):
    try: return float(x)
    except ValueError: return float('nan')
size = {}; births = {}; pool = {}
for s in SD:
    for (sc, q, n, c, po), _ in rows('pop', s, ['scope', 'quarter', 'nation', 'classId', 'poolK']):
        if sc == 'C' and n in N: pool[s, n, int(q), int(c)] = fl(po)
    for (q, n, c, z, bi, ph), _ in rows('clsflow', s, ['quarter', 'nation', 'classId', 'sizeK', 'birthsK', 'phase']):
        if ph == '0' and n in N: size[s, n, int(q), int(c)] = fl(z); births[s, n, int(q), int(c)] = fl(bi)
def ratio(s, n, c, D, q0=168, q1=468):
    v = []
    for q in range(q0, q1):
        dc, d0 = D.get((s, n, q - 1, c), 0), D.get((s, n, q - 1, 0), 0); b0 = births.get((s, n, q, 0), 0)
        if dc > 1e-9 and d0 > 1e-9 and b0 > 0: v.append(births.get((s, n, q, c), 0) / dc / (b0 / d0))
    return st.mean(v) if v else None
med = lambda v: st.median(v) if v else float('nan')
print(f'# 生 {B} 種 {SD[0]}〜{SD[-1]}')
ok = {}
for key, kind, D, cs, q1 in (('W1', '実装が入った確かめ・産む力 1 人あたりの出生÷貴族の同', pool, (3, 12), 468), ('W2', '狙いの量・1 人あたりの出生÷貴族の同', size, (12,), 468), ('W3', '世界の数・1 人あたりの出生÷貴族の同', size, (3,), 468), ('W4', '狙いの量・1 人あたりの出生÷貴族の同', size, (3,), 268)):
    ok[key] = True
    print(f'\n## {key}（{kind}・1825〜{'99' if q1 == 468 else '49'} 年）\n国\t階級\t0.90〜1.10 の種÷読める種\t判定\t種ごと')
    for c in cs:
        for n in G5:
            v = [ratio(s, n, c, D, 168, q1) for s in SD]; w = [x for x in v if x is not None]; k = sum(0.90 <= x <= 1.10 for x in w); g = len(w) >= min(5, len(SD)) and k >= 0.8 * len(w); ok[key] &= g
            print(n, NM[c], f'{k}/{len(w)}', '通る' if g else '破れ', ' '.join('-' if x is None else '%.3f' % x for x in v), sep='\t')
print('\n判定:', ' '.join(f'{k} {"通る" if g else "破れ"}' for k, g in ok.items()))
print('\n## 全ての層の〈1 人あたりの出生÷貴族の同〉1825〜99 年・種の中央'); CS = [1, 2, 3, 4, 6, 7, 8, 9, 10, 11, 12]
print('国', *(NM[c] for c in CS), sep='\t')
for n in N: print(n, *('%.3f' % med([r for s in SD if (r := ratio(s, n, c, size)) is not None]) for c in CS), sep='\t')
print('\n## 人口の割合 %・種の中央（雇い手＝貴族＋資本家）\n国\t年\t国の人口（千人）', *(NM[c] for c in [0] + CS), '雇い手', sep='\t')
for n in N:
    for y, q in YQ.items():
        T = {s: sum(size.get((s, n, q, c), 0) for c in range(14)) for s in SD}; g = [s for s in SD if T[s] > 0]
        print(n, y, '%.0f' % med([T[s] for s in g]), *('%.2f' % med([100 * size.get((s, n, q, c), 0) / T[s] for s in g]) for c in [0] + CS), '%.2f' % med([100 * (size.get((s, n, q, 0), 0) + size.get((s, n, q, 3), 0)) / T[s] for s in g]), sep='\t')
hi = [(n, sum(1 for s in SD for q in range(0, 668) if (t := sum(size.get((s, n, q, c), 0) for c in range(14))) > 0 and size.get((s, n, q, 3), 0) > 0.31 * t)) for n in N]
print('\n## 資本家の割合が 31% を超えた種×四半期：', ' '.join(f'{n} {k}' for n, k in hi))
inc = {}
for s in SD:
    for (t, n, c, z, sv, e), _ in rows('class', s, ['time', 'nation', 'classId', 'sizeK', 'savingsStock', 'earnedPerMonth']):
        if n in N and t[0] == 'q' and int(t[1:]) in YQ.values(): inc[s, n, int(t[1:]), int(c)] = (fl(z), fl(sv), fl(e))
print('\n## 使用人と資本家の所得・種の中央\n国\t年\t使用人÷雇い手の月の所得（千人÷額）\t使用人 1 人の月の稼ぎ÷工場労働者の同\t資本家の貯蓄の総額\t資本家 1 人の貯蓄\t工場労働者 1 人の月の稼ぎ')
for n in N:
    for y, q in YQ.items():
        A = [[], [], [], [], []]
        for s in SD:
            g = lambda c: inc.get((s, n, q, c), (0, 0, 0)); em = g(0)[2] + g(3)[2]
            if em > 0: A[0].append(g(12)[0] / em)
            if g(12)[0] > 0 and g(2)[0] > 0 and g(2)[2] > 0: A[1].append(g(12)[2] / g(12)[0] / (g(2)[2] / g(2)[0]))
            A[2].append(g(3)[1])
            if g(3)[0] > 0: A[3].append(g(3)[1] / g(3)[0])
            if g(2)[0] > 0: A[4].append(g(2)[2] / g(2)[0])
        print(n, y, *('%.4g' % med(x) for x in A), sep='\t')
print('\n## 政体が開幕から初めて替わる年（種ごと・-＝1949 年まで替わらない・→の後は新しい政体の符号）')
for n in N[:9]:
    out = []
    for s in SD:
        p0 = None; r = '-'
        for (q, y, m, p), _ in rows('scalars', s, ['quarter', 'year', 'nation', 'polityCode']):
            if m != n: continue
            if p0 is None: p0 = p
            elif p != p0: r = f'{y}→{p}'; break
        out.append(r)
    print(n, *out, sep='\t')
print('\n## 議席（保守・自由・社会）種の中央')
seat = {}; urb = {}; edu = {}
for s in SD:
    for (q, n, x, y, z), _ in rows('sf', s, ['quarter', 'nation', 'seatCons', 'seatLib', 'seatSoc']):
        if n in ('イギリス', 'アメリカ', 'ネーデルラント') and int(q) in (3, 71, 135, 271): seat[s, n, int(q)] = (fl(x), fl(y), fl(z))
    for n in N:
        for q in YQ.values():   # 都市の層＝貴族・農民・兵士・聖職者のほか（Pop.IsUrban）
            if (t := sum(size.get((s, n, q, c), 0) for c in range(14))) > 0: urb[s, n, q] = 1 - sum(size.get((s, n, q, c), 0) for c in (0, 1, 5, 6)) / t
    for (sc, q, n, c, f), _ in rows('pop', s, ['scope', 'quarter', 'nation', 'classId', 'nEduFillShare']):
        if sc == 'C' and n in N and c == '1' and int(q) in YQ.values(): edu[s, n, int(q)] = fl(f)
for n in ('イギリス', 'アメリカ', 'ネーデルラント'):
    print(n, *(f'{1783 + q // 4}: ' + ' '.join('%.3f' % med([seat[s, n, q][i] for s in SD if (s, n, q) in seat]) for i in range(3)) for q in (3, 71, 135, 271)), sep='\t')
for t, D in (('都市の割合', urb), ('農民の教育の届いた割合 nEduFillShare', edu)):
    print(f'\n## {t}・種の中央\n国', *YQ, sep='\t')
    for n in N: print(n, *('%.3f' % med([D[s, n, q] for s in SD if (s, n, q) in D and D[s, n, q] == D[s, n, q]]) for q in YQ.values()), sep='\t')
