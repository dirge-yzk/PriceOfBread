"""(2212) 物差し 七・八（台帳 A131）を国の通し番号 nationUid で引き直す（checkup.py は nationIndex で引き、国が消えると番号が詰まって別の国を読む＝反証役の中）。
python -I -X utf8 std78.py <生> <種の起点> [種の数]。人口＝pop_s の scope C の全階級の和（植民地と併合を含む総人口）。
1 人あたり＝その四半期の名で nation_s の実質の産出÷人口（年の 4 四半期の平均・開幕は 1783 年）。消えた国は欠。"""
import sys
P8 = ['イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', 'アメリカ', '日本', '清']; F4 = P8[:4]
def main(D, SD):
    def rd(t, s, w):
        with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8') as f:
            h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(x) for x in w]
            for l in f:
                v = l.rstrip('\r\n').split('\t'); yield [v[i] for i in ix]
    c7 = c8 = 0; n7 = {n: 0 for n in P8}; n8 = {n: 0 for n in F4}; miss = []
    print('種\t七：1913 年の比（' + '・'.join(P8) + '）\t上の国\t過半\t八：1914 年の人口÷開幕（英仏普墺）\t上の国')
    for s in SD:
        pop, nm, u0 = {}, {}, {}
        for sc, q, u, n, k in rd('pop', s, ['scope', 'quarter', 'nationUid', 'nation', 'popK']):
            if sc != 'C': continue
            q = int(q); pop[u, q] = pop.get((u, q), 0) + float(k or 0); nm[u, q] = n
            if q == 0: u0[n] = u
        g = {(n, int(q)): (float(r or 0), float(p)) for q, n, r, p in rd('nation', s, ['quarter', 'nation', 'realGdpPerYear', 'populationK'])}
        Q = lambda y: range((y - 1783) * 4, (y - 1783) * 4 + 4)
        def pc(u, y):
            v = [g[nm[u, q], q] for q in Q(y) if (u, q) in nm and (nm[u, q], q) in g]
            v = [a / b for a, b in v if b > 0 and a > 0]; return sum(v) / len(v) if v else None
        def pp(u, y):
            v = [pop[u, q] for q in Q(y) if pop.get((u, q), 0) > 0]; return sum(v) / len(v) if v else None
        def rat(fn, n, y, tag, cnt):
            a, b = (fn(u0[n], y), fn(u0[n], 1783)) if n in u0 else (None, None)
            if not (a and b): miss.append(f'種{s} {n}（{tag}）'); return None
            cnt[n] += a / b > 1; return a / b
        r7 = [rat(pc, n, 1913, '七', n7) for n in P8]; r8 = [rat(pp, n, 1914, '八', n8) for n in F4]
        k7 = sum(1 for x in r7 if x and x > 1); k8 = sum(1 for x in r8 if x and x > 1); c7 += k7 >= 5; c8 += k8 == 4
        f = lambda r: ' '.join('欠' if x is None else '%.3f' % x for x in r)
        print(s, f(r7), k7, '満たす' if k7 >= 5 else '満たさない', f(r8), k8, sep='\t')
    print(f'物差し 七：{c7}/{len(SD)} 種（国ごと：' + '・'.join(f'{n} {k}' for n, k in n7.items()) + '）')
    print(f'物差し 八：4 国とも開幕より多い {c8}/{len(SD)} 種（国ごと：' + '・'.join(f'{n} {k}' for n, k in n8.items()) + '）')
    print('欠：' + ('・'.join(miss) or '無し'))
if __name__ == '__main__':
    b = int(sys.argv[2]); main(sys.argv[1], range(b, b + (int(sys.argv[3]) if len(sys.argv) > 3 else 10)))
