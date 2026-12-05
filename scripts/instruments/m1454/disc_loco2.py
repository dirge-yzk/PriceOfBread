# (1454) 合流の記録（m1446/disc_loco.py の写し・rb が railspend_s を消したので engineer_s の kind=T（2 年ごと・奇数の年）・row=機関車 の knownFlag で読む）：国の機関車の行が最初に 1 になる年。
#   使い方: python disc_loco.py <生> <種の起点> [種の数=10]
#   出力：国×種のうち 1849・1913 年（engineer_s は奇数の年だけ＝1850 の代わりに 1849）に発見済みの数／生きている国×種・発見の年の中央・普と日本の発見した種の数。
import sys, statistics
d = sys.argv[1].rstrip('/') + '/'; sb = int(sys.argv[2]); n = int(sys.argv[3]) if len(sys.argv) > 3 else 10
first = {}; alive = {1849: set(), 1913: set()}; disc = {1849: set(), 1913: set()}
for s in range(sb, sb + n):
    try: f = open(d + f'engineer_s{s}.tsv', encoding='utf-8')
    except FileNotFoundError: continue
    with f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for line in f:
            a = line.rstrip('\n').split('\t')
            if len(a) != len(h): continue
            if a[ix['kind']] != 'T' or a[ix['row']] != '機関車': continue
            y = int(a[ix['year']]); k = (s, a[ix['nation']]); de = a[ix['knownFlag']] not in ('0', '0.0', '')
            if de and k not in first: first[k] = y
            for Y in (1849, 1913):
                if y == Y: alive[Y].add(k); (disc[Y].add(k) if de else None)
ys = sorted(first.values())
print(f"生 {d} 種 {sb}〜{sb + n - 1}")
for Y in (1849, 1913): print(f"{Y} 年に発見済みの国×種 {len(disc[Y])}/{len(alive[Y])}")
print(f"発見した国×種 {len(ys)}・発見の年の中央 {statistics.median(ys) if ys else 'なし'}")
for nat in ('プロイセン', '日本', 'イギリス', 'フランス', 'アメリカ', 'ロシア', '清'):
    k = sorted(v for (s, nn), v in first.items() if nn == nat)
    print(f"{nat}：発見した種 {len(k)}/{n}・年 {k}")
