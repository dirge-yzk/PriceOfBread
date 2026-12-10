# 読むだけ：史実の年＋7 年ごろの標本で、（技＋必）の上位 5 国の 自国の項・必要の項・a・世界の割合 s・L＝a÷x を並べる。
# 案 A（割合）の感度。蒸気機関と機関車の伝わりの項の最大（disc_s の T 行）。電力の発見の数。
import sys, csv, collections
base = sys.argv[1]; seeds = [int(s) for s in sys.argv[2].split(',')]
AM = 8.92e-4
AT = {'ルブラン法': 1797, '甜菜糖': 1811, '缶詰': 1819, 'ガス灯': 1819, '機関車': 1835, '転炉鋼': 1857, '電動機': 1891, '蒸気機関': 1801}
def rd(p):
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); next(r); return list(r)
open_all = collections.Counter()
for s in seeds:
    E = rd(f'{base}/engineer_s{s}.tsv'); C = rd(f'{base}/clock_s{s}.tsv')
    st = {(int(c[1]), c[3]): float(c[18]) for c in C if c[0]=='T' and c[18] not in ('nan','')}
    by = collections.defaultdict(list); W = collections.defaultdict(float)
    for e in E:
        if e[0]=='E': open_all[e[4]] += 1; continue
        if e[0]!='T' or e[4] not in AT or int(e[2]) != AT[e[4]]: continue
        a = float(e[6]); W[e[4]] += max(a, 0)
        if e[8]=='1' or e[7]=='nan': continue
        by[e[4]].append((e[3], a, float(e[7]), float(e[9]), int(e[1])))
    print(f'## 種 {s}')
    for row, L in by.items():
        q = L[0][4]; sg = st.get((q+1,row), 1.0)
        L.sort(key=lambda t: -(t[2]+t[3]))
        cells = []
        for (n,a,te,ne,_) in L[:5]:
            own = te/(70*sg) if sg>0 else float('nan')
            x = AM*own/(1-own) if 0<own<1 else float('nan')
            cells.append(f'{n} 技{te:.0f}＋必{ne:.0f}（自国{own:.2f}・a{a:.1f}・s{a/W[row] if W[row]>0 else 0:.3f}・L{a/x if x==x and x>0 else float("nan"):.0f}）')
        hn = sorted(L, key=lambda t: -t[3])[:3]
        print(f'  {row} {AT[row]} 段{sg:.2f} 世界a{W[row]:.1f}｜' + '／'.join(cells))
        print(f'     必要の上位：' + '／'.join(f'{n} 必{ne:.0f} 自国{te/(70*sg) if sg>0 else 0:.2f} s{a/W[row] if W[row]>0 else 0:.4f}' for (n,a,te,ne,_) in hn))
    D = rd(f'{base}/disc_s{s}.tsv')
    tr = collections.defaultdict(float); nd = collections.defaultdict(float)
    for d in D:
        if d[0]=='T': tr[d[4]] = max(tr[d[4]], float(d[7])); nd[d[4]] = max(nd[d[4]], float(d[6]))
    print('  伝わりの最大（未発見の国）：' + '・'.join(f'{k} {v:.1f}（必要の最大 {nd[k]:.1f}）' for k, v in tr.items()))
print('## 10 種の発見の数（国の数の和）：' + '・'.join(f'{k} {open_all[k]}' for k in ['石炭火力','水力発電','石油火力','送電網','電動機','汽船','機関車','蒸気機関','転炉鋼','内燃機関']))
