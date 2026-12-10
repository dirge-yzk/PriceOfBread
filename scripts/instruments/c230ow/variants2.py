# 読むだけ：案ごとに、技術の項だけを差し替えて（段・必要の項は生のまま・伝わりは 0＝下の限）、行が初めて 100 に届く年と国と、その後 20 年の内に届く国の数を出す。
# 案 A1：s＝a_n÷Σa・自国＝s÷(s＋1/N)（N＝その標本の国の数）＝係数なし。案 A2：同じ形で h＝0.005。案 B：旧の絶対量の形 a÷(a＋12.5677)（時計は在庫のまま）。
import sys, csv, collections, statistics
base = sys.argv[1]; seeds = [int(s) for s in sys.argv[2].split(',')]
ROWS = ['ルブラン法','甜菜糖','缶詰','ガス灯','機関車','転炉鋼','電動機']
def rd(p):
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); next(r); return list(r)
V = ['今', '自国1', 'A1', 'A2', 'B']
WIN = {'ルブラン法': (1770,1819), '甜菜糖': (1790,1839), '缶詰': (1790,1830), 'ガス灯': (1790,1839), '機関車': (1810,1859), '転炉鋼': (1830,1889), '電動機': (1860,1950)}
res = {v: collections.defaultdict(list) for v in V}
for s in seeds:
    E = rd(f'{base}/engineer_s{s}.tsv'); C = rd(f'{base}/clock_s{s}.tsv')
    st = {(int(c[1]), c[3]): float(c[18]) for c in C if c[0]=='T' and c[18] not in ('nan','')}
    samp = collections.defaultdict(list); W = collections.defaultdict(float); N = collections.Counter()
    for e in E:
        if e[0]!='T' or e[4] not in ROWS: continue
        q = int(e[1]); a = max(float(e[6]), 0); W[(e[4],q)] += a; N[(e[4],q)] += 1
        if e[8]=='1' or e[7]=='nan': continue
        samp[(e[4],q)].append((e[3], a, float(e[9]), int(e[2]), float(e[7])))
    for row in ROWS:
        first = {v: None for v in V}; got = {v: set() for v in V}
        for q in sorted(q for (r,q) in samp if r==row):
            sg = st.get((q+1,row), float('nan'))
            if not (sg == sg): continue
            for (n,a,ne,yr,te) in samp[(row,q)]:
                sh = a/W[(row,q)] if W[(row,q)]>0 else 0
                own = {'今': te/(70*sg) if sg>0 else 0, '自国1': 1.0, 'A1': sh/(sh+1.0/N[(row,q)]), 'A2': sh/(sh+0.005), 'B': a/(a+12.5677)}
                for v in V:
                    if 70*sg*own[v] + ne >= 100:
                        if first[v] is None: first[v] = (yr, n)
                        if yr <= first[v][0] + 20: got[v].add(n)
        for v in V: res[v][row].append((s, first[v], len(got[v])))
for v in V:
    print(f'## 案 {v}')
    for row in ROWS:
        L = res[v][row]; ys = [f[0] for (_,f,_) in L if f]
        who = collections.Counter(f[1] for (_,f,_) in L if f)
        w=WIN[row]; inw=sum(1 for y in ys if w[0]<=y<=w[1]); print(f'  {row}: 窓{w[0]}〜{w[1]}の内 {inw}/10・開いた種 {len(ys)}/10・初年の中央 {statistics.median(ys) if ys else "-"}・幅 {min(ys) if ys else "-"}〜{max(ys) if ys else "-"}・最初の国 {dict(who.most_common(4))}・20 年の内の国の数 {[k for (_,_,k) in L]}')
