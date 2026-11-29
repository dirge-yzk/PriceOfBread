# (1460) c157ed 問い 3・4：資本家の入口と出口・押し込みの行き先（読むだけ）
# 使い方: python q3_cap.py <生のフォルダ> <種の最初> <種の最後> <出力ファイル>
# 読む表: class（年末は全ての国）・merch・pop（国の行の出生と死）・lawgate（urbanHome）・labor（失業）
# 近似と名乗る所：転落と昇格の線は州ごとに判定される。ここは国の合計で均した比＝〈近似〉。
import csv, sys, os, statistics as st, collections

base, s0, s1, outp = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
seeds = list(range(s0, s1 + 1))
out = open(outp, 'w', encoding='utf-8', newline='\n')
def P(*a):
    out.write(' '.join(str(x) for x in a) + '\n')
def fl(x):
    try:
        return float(x)
    except Exception:
        return float('nan')
def med(v):
    v = [x for x in v if x == x]
    return st.median(v) if v else float('nan')
def rng(v, f='{:.3f}'):
    v = [x for x in v if x == x]
    if not v: return 'nan'
    return (f + '[' + f + '〜' + f + ']').format(st.median(v), min(v), max(v))

MAJ = ['イギリス', 'フランス', 'プロイセン', 'アメリカ', '日本', 'ロシア', 'オーストリア', '清']
CAP, FARM, WORK, MERCH, ART = '資本家', '農民', '工場労働者', '商人', '職人'
MID = ['技師', '教師', '官僚', '医者']
RURAL = ['農民', '貴族', '聖職者', '兵士']
YEARS = [1790, 1810, 1830, 1850, 1870, 1880, 1890, 1910, 1930]
F_ANCHOR, RISE, UFALL, MFALL = 0.3, 8.0, 0.8, 0.4   # Coefficients p03:52・p02:113・115・117（読んだ値・式の写し）

# cls[(seed,nation,year)][class] = (size, savings, earnedPerMonth)   年末の行（q%4==3）と open・warm
cls = collections.defaultdict(dict); opn = collections.defaultdict(dict)
for s in seeds:
    p = os.path.join(base, f'class_s{s}.tsv')
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r)
        for row in r:
            t = row[0]
            v = (fl(row[5]), fl(row[6]), fl(row[8]))
            if t in ('open', 'warm'):
                opn[(s, row[1], t)][row[4]] = v
            elif t[0] == 'q' and int(t[1:]) % 4 == 3:
                cls[(s, row[1], int(row[2]))][row[4]] = v

def tot(d): return sum(v[0] for v in d.values())
def share(d, names):
    T = tot(d)
    return sum(d[n][0] for n in names if n in d) / T if T > 0 else float('nan')
def avg_asset(d):
    T = tot(d)
    return sum(max(0.0, v[1]) for v in d.values()) / T if T > 0 else float('nan')
def anchor_ratio(d, n):
    # 1 人あたりの資産 ÷ ((1−f)×平均の資産 + f×1 人あたりの年の稼ぎ)
    if n not in d or not d[n][0] > 0: return float('nan')
    sz, sav, earn = d[n]
    pc = sav / sz
    e = earn if earn == earn else 0.0
    a = (1 - F_ANCHOR) * avg_asset(d) + F_ANCHOR * 12.0 * max(0.0, e) / sz
    return pc / a if a > 0 else float('nan')

P('# (1460) q3_cap 生:', base, '種', s0, '〜', s1)
P('\n## 1. 資本家の人数・割合・貯蓄（年末・種の中央[最小〜最大]）と、1 人あたりの資産÷転落と昇格の錨（国で均した近似）')
P('   錨の比が', UFALL, '未満＝転落の線の下・', RISE, '超＝昇格の線の上（中流と商人と職人の列）')
for n in MAJ:
    P(' ', n)
    for tag in ('open', 'warm'):
        v = [opn[(s, n, tag)] for s in seeds if (s, n, tag) in opn]
        if v:
            P(f"   {tag}: 資本家 {med([d[CAP][0] for d in v if CAP in d]):.0f}千人 割合 {rng([share(d,[CAP]) for d in v])} 貯蓄 {med([d[CAP][1] for d in v if CAP in d]):.0f} 非農村 {rng([1-share(d,RURAL) for d in v])}")
    for y in YEARS:
        v = [cls[(s, n, y)] for s in seeds if (s, n, y) in cls and CAP in cls[(s, n, y)]]
        if not v: continue
        P(f"   {y}: 資本家 {med([d[CAP][0] for d in v]):.0f}千人 割合 {rng([share(d,[CAP]) for d in v])} 貯蓄 {med([d[CAP][1] for d in v]):.0f}"
          f" 1人あたり {med([d[CAP][1]/d[CAP][0] if d[CAP][0]>0 else float('nan') for d in v]):.0f} 平均の資産 {med([avg_asset(d) for d in v]):.0f}"
          f" 錨の比: 資本家 {med([anchor_ratio(d,CAP) for d in v]):.2f} 商人 {med([anchor_ratio(d,MERCH) for d in v]):.2f} 職人 {med([anchor_ratio(d,ART) for d in v]):.2f}"
          f" 技師 {med([anchor_ratio(d,'技師') for d in v]):.2f} 官僚 {med([anchor_ratio(d,'官僚') for d in v]):.2f} 農民 {med([anchor_ratio(d,FARM) for d in v]):.2f} 労働者 {med([anchor_ratio(d,WORK) for d in v]):.2f}")

# ---- 2. 物差し：資本家の割合の山 ----
P('\n## 2. 物差し：資本家の割合の山（種ごとの最大の年と高さ）・1870 年の高さ・非農村の 1850→1910 年の差')
allnat = sorted({k[1] for k in cls})
peak = collections.defaultdict(list)
for (s, n, y), d in cls.items():
    if CAP in d: peak[(s, n)].append((share(d, [CAP]), y))
for n in MAJ:
    pk = [max(peak[(s, n)]) for s in seeds if peak.get((s, n))]
    s1870 = [share(cls[(s, n, 1870)], [CAP]) for s in seeds if (s, n, 1870) in cls]
    d1 = [(1 - share(cls[(s, n, 1910)], RURAL)) - (1 - share(cls[(s, n, 1850)], RURAL)) for s in seeds if (s, n, 1910) in cls and (s, n, 1850) in cls]
    P(f"  {n}: 山の高さ {rng([p[0] for p in pk])} 山の年 {rng([p[1] for p in pk], '{:.0f}')} ・1870 年 {rng(s1870)} ・1910 年 {rng([share(cls[(s,n,1910)],[CAP]) for s in seeds if (s,n,1910) in cls])}"
      f" ・非農村(全域・階級の表) 1910−1850 {rng(d1)} 負の種 {sum(x<0 for x in d1)}/{len(d1)}")
hi = []
for n in allnat:
    v = [max(peak[(s, n)])[0] for s in seeds if peak.get((s, n))]
    if v: hi.append((med(v), n))
P('  山の高さの中央が 0.10 以上の国:', sum(h >= 0.10 for h, _ in hi), '/', len(hi), '・0.05 以上:', sum(h >= 0.05 for h, _ in hi))
# lawgate の urbanHome（本国）
uh = collections.defaultdict(dict)
for s in seeds:
    p = os.path.join(base, f'lawgate_s{s}.tsv')
    if not os.path.exists(p): continue
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); iu = h.index('urbanHome')
        for row in r:
            if int(row[0]) % 4 == 3 and row[1] in ('1850', '1910'):
                uh[(s, row[2])][int(row[1])] = fl(row[iu])
for n in MAJ:
    d = [uh[(s, n)][1910] - uh[(s, n)][1850] for s in seeds if len(uh.get((s, n), {})) == 2]
    if d: P(f"  {n}: urbanHome(本国・lawgate) 1850 {rng([uh[(s,n)][1850] for s in seeds if (s,n) in uh and 1850 in uh[(s,n)]])} 1910−1850 {rng(d)} 負の種 {sum(x<0 for x in d)}/{len(d)}")

# ---- 3. 流れ：merch の道と、国の自然増の率で均した残り ----
nat = collections.defaultdict(lambda: [0.0, 0.0])   # (s,nation,year) -> [births−deaths, popK 年末]
for s in seeds:
    p = os.path.join(base, f'pop_s{s}.tsv')
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        cb = ix['birthsK']; cd = [ix[k] for k in ('deathsNormalK', 'deathsFamineK', 'deathsOtherK', 'warDeadK')]
        for line in f:
            if not line.startswith('N\t'): continue
            row = line.split('\t', cd[-1] + 2)
            k = (s, row[ix['nation']], int(row[ix['year']]))
            nat[k][0] += fl(row[cb]) - sum(fl(row[i]) for i in cd)
            nat[k][1] = fl(row[ix['popK']])
flow = collections.defaultdict(lambda: collections.Counter())   # (s,nation,period) -> route sums
PER = [(1784, 1850), (1851, 1870), (1871, 1890), (1891, 1910)]
def per_of(y):
    for a, b in PER:
        if a <= y <= b: return (a, b)
    return None
RT = ['merchCapRiseOut', 'merchFallOut', 'artisanFallOut', 'merchPettyIn', 'artisanPettyIn', 'merchFallGateIn']
for s in seeds:
    p = os.path.join(base, f'merch_s{s}.tsv')
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        ri = [ix[k] for k in RT]
        for line in f:
            row = line.rstrip('\n').split('\t')
            pr = per_of(int(row[1]))
            if pr is None: continue
            c = flow[(s, row[2], pr)]
            for k, i in zip(RT, ri):
                x = fl(row[i])
                if x == x: c[k] += x
P('\n## 3. 流れ（千人・期の和・種の中央）：階級の増減 − 国の自然増の率で均した自然増 ＝ 移りの残り（近似）')
P('   merch の道は実際に移った人数（商人→資本家 merchCapRiseOut ほか）。職人→資本家と中流→資本家と資本家の転落は表に無い＝残りにまとまる')
CL = [CAP, MERCH, ART] + MID + [FARM, WORK, '使用人', '貴族']
for n in MAJ:
    P(' ', n)
    for a, b in PER:
        res = collections.defaultdict(list); fl_ = collections.defaultdict(list); dsz = collections.defaultdict(list)
        for s in seeds:
            y0 = a - 1
            if (s, n, y0) not in cls or (s, n, b) not in cls: continue
            for c in CL:
                if c not in cls[(s, n, b)] or c not in cls[(s, n, y0)]: continue
                natinc = 0.0
                for y in range(a, b + 1):
                    k = (s, n, y); d = cls.get((s, n, y - 1))
                    if d is None or c not in d or not nat[k][1] > 0: continue
                    natinc += nat[k][0] / nat[k][1] * d[c][0]
                dz = cls[(s, n, b)][c][0] - cls[(s, n, y0)][c][0]
                dsz[c].append(dz); res[c].append(dz - natinc)
            for k in RT: fl_[k].append(flow[(s, n, (a, b))][k])
        if not res: continue
        P(f"   {a}〜{b}: 増減 " + ' '.join(f"{c}{med(dsz[c]):+.0f}" for c in CL if dsz[c]))
        P(f"            残り " + ' '.join(f"{c}{med(res[c]):+.0f}" for c in CL if res[c]))
        P(f"            merch の道 " + ' '.join(f"{k}{med(fl_[k]):.0f}" for k in RT))

# ---- 4. 押し込みの行き先：下の層で 1 人あたりの稼ぎが最も高いのは農民か労働者か（国で均した近似）と失業 ----
P('\n## 4. 押し込みの行き先（下の層で稼ぎが最も高い階級＝Meritocracy の押し込みの選び方・国で均した近似）と、その階級の失業')
un = {}
for s in seeds:
    p = os.path.join(base, f'labor_s{s}.tsv')
    if not os.path.exists(p): continue
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ip, if_ = h.index('plainUnemploymentShare'), h.index('farmUnemploymentShare')
        for row in r:
            if int(row[0]) % 4 == 3: un[(s, row[2], int(row[1]))] = (fl(row[ip]), fl(row[if_]))
LOW = [FARM, WORK, '使用人']
for n in MAJ:
    P(' ', n)
    for a, b in [(1790, 1850), (1851, 1870), (1871, 1890), (1891, 1910)]:
        win = collections.Counter(); up = []; uf = []; midpc = []; fw = []
        for s in seeds:
            for y in range(a, b + 1):
                d = cls.get((s, n, y))
                if not d: continue
                inc = {c: d[c][2] / d[c][0] for c in LOW if c in d and d[c][0] > 0 and d[c][2] == d[c][2]}
                if not inc: continue
                win[max(inc, key=inc.get)] += 1
                if FARM in inc and WORK in inc and inc[WORK] > 0: fw.append(inc[FARM] / inc[WORK])
                if (s, n, y) in un: up.append(un[(s, n, y)][0]); uf.append(un[(s, n, y)][1])
                ms = sum(d[c][0] for c in MID if c in d); me = sum(d[c][2] for c in MID if c in d and d[c][2] == d[c][2])
                if ms > 0: midpc.append(me / ms)
        T = sum(win.values())
        if T: P(f"   {a}〜{b}: 稼ぎの首位 " + ' '.join(f"{c}{win[c]/T:.2f}" for c in LOW) + f" ・農民÷労働者の稼ぎ 中央 {med(fw):.2f} ・失業 労働者 {med(up):.3f} 農民 {med(uf):.3f} ・中流の 1 人あたりの月の稼ぎ 中央 {med(midpc):.2f}")
out.close()
