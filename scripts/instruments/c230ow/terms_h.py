# 読むだけ：engineer_s（2 年ごとの国×行の a・技術の項・必要の項）と clock_s（行ごとの段 stageNew）から、
# 自国の項 own＝技術÷(70×段) を戻し、行ごとに 100 に届かない訳を数える。伝わりの項は、どの国も開いていない行では 0（接触は開いた国からの買いと招聘だけ・MultiNationSim.cs:470-493）。
# 案 A の写し：s＝a_n÷Σa（親の産業の技師の世界の和に対する自国の割合）・own_A＝s÷(s＋h)。
import sys, csv, collections
base = sys.argv[1]; seeds = [int(s) for s in sys.argv[2].split(',')]; detail = sys.argv[3] == '1' if len(sys.argv) > 3 else True
AM = 8.92e-4
ROWS = ['ルブラン法','甜菜糖','缶詰','魚の缶詰','ガス灯','機関車','蒸気機関','転炉鋼','電動機']
HS = [0.005, 0.01, 0.02]
def rd(p):
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); next(r); return list(r)
summ = collections.defaultdict(list)
for s in seeds:
    E = rd(f'{base}/engineer_s{s}.tsv'); C = rd(f'{base}/clock_s{s}.tsv')
    stage = {}
    for c in C:
        if c[0]=='T' and c[18] not in ('nan',''): stage[(int(c[1]), c[3])] = float(c[18])
    opened = collections.defaultdict(list)
    samp = collections.defaultdict(list); asum = collections.defaultdict(float)
    for e in E:
        if e[4] not in ROWS: continue
        if e[0]=='E': opened[e[4]].append((int(e[2]), e[3])); continue
        q = int(e[1]); a = float(e[6]); asum[(e[4], q)] += a if a > 0 else 0
        if e[8] == '1' or e[7]=='nan': continue
        samp[(e[4], q)].append((e[3], a, float(e[7]), float(e[9]), int(e[2])))
    if detail: print(f'## 種 {s}')
    for row in ROWS:
        op = sorted(opened[row])
        if detail: print(f'  {row}: 開いた国 {len(op)}・最初 {op[:3]}')
        qs = sorted(q for (r,q) in samp if r==row)
        firstA = {h: None for h in HS}; nA = {h: set() for h in HS}
        maxsum = (-1, None); maxneed = -1; nneed30 = 0
        for q in qs:
            L = samp[(row,q)]; yr = L[0][4]
            sg = stage.get((q+1,row), 1.0 if row=='蒸気機関' else float('nan'))
            W = asum[(row,q)]
            for h in HS:
                for (n,a,te,ne,_) in L:
                    sh = a/W if W>0 else 0
                    sc = 70*sg*(sh/(sh+h)) + ne if sg==sg else 0
                    if sc >= 100:
                        if firstA[h] is None: firstA[h] = (yr, n)
                        if yr <= firstA[h][0] + 20: nA[h].add(n)
            best = max(L, key=lambda t: t[2]+t[3])
            if best[2]+best[3] > maxsum[0]: maxsum = (best[2]+best[3], yr, best[0])
            maxneed = max(maxneed, max(t[3] for t in L))
            if not detail or (yr % 10 != 3 and yr != 1785): continue
            mn = max(L, key=lambda t: t[3]); n30 = [t for t in L if t[3] >= 30]
            n, a, te, ne, _ = best
            own = te/(70*sg) if sg and sg>0 else float('nan')
            req = (100-ne)/(70*sg) if sg and sg>0 else float('inf')
            mult = (req/(1-req))/(own/(1-own)) if 0<req<1 and own==own and 0<own<1 else float('inf')
            o30 = max((t[2]/(70*sg) for t in n30), default=float('nan')) if sg and sg>0 else float('nan')
            print(f'   {yr} 段{sg:.2f}｜最良 {n} 技{te:.1f}＋必{ne:.1f}＝{te+ne:.1f}（自国{own:.2f}・要る自国{req:.2f}・x を{mult:.1f}倍）｜必要の最大 {mn[0]} {mn[3]:.1f}｜必要≧30 の国 {len(n30)}（その中の自国の最大 {o30:.2f}）｜首位の割合 {max(t[1] for t in L)/W if W>0 else 0:.2f}')
        summ[row].append((s, op[0] if op else None, len(op), maxsum, round(maxneed,1), {h: (firstA[h], len(nA[h])) for h in HS}))
print('## 要約（種ごと）：今の初年と国数・1950 年までの（技＋必）の最大・必要の最大・案 A の初年と 20 年の内に開く国の数（伝わり無し）')
for row in ROWS:
    print(f'  {row}')
    for (s, f, n, ms, mn, A) in summ[row]:
        print(f'    種{s}: 今 {f} {n}国｜和の最大 {ms[0]:.1f}（{ms[1]} {ms[2]}）｜必要の最大 {mn}｜' + '・'.join(f'h{h}: {A[h][0]} {A[h][1]}国' for h in HS))
