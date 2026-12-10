# (1783) c233dh の紙の台本（読むだけ・記録＝採否の門にしない）。c230ow/paper_ow.py と variants2.py の写しを、教訓②〈伝わりを含めた上の限も数える〉に合わせて組み直した。
# 発見の自国の項 s÷(s＋h)（s＝自国の親の産業の技師÷世界の和）の半分点 h だけを差し替え、基線の生（今の h 0.005 の軌道）を数え直す。
#   基線の E 行（開いた国・開いた四半期）ごとに：技術の項 te＝70×段×s÷(s＋0.005) から段を戻し、案の h で技術の項を数え直す。
#   開いた後の四半期は、s・必要の項・伝わりの項をその E 行の値のまま凍らせ、段だけ clock_s の stageNew（8 四半期ごと）で進める（遅れて開く国を数える）。
#   下の限（伝わり 0）：70×段×s÷(s＋h)＋必要 ≧ 100。上の限（伝わりを基線の値で入れた写し）：同じ＋基線のその国の E 行の transmitTerm。
#     基線は h 0.005 で開いた国が多い＝売り手が多い＝伝わりは案の世界より大きいか等しい（h ≧ 0.005 の案では自国の項がどの国でも下がる）。
#   T 行（2 年ごとの未発見の国）は伝わり 0 で同じ式（基線で開かなかった時点＝h ≧ 0.005 の案では届かない見込みだが数える）。
# 案：今＝h 0.005（基線の写し＝上の限が基線の実際の E 行を写すかの確かめ）・H1 の格子・H2＝h＝1÷その四半期の国の数（nation_s の行の数＝Nations.Count）。
# 使い方：python -I -X utf8 paper_dh.py <基線の生> <種の起点> <種の数> [h のコンマ区切り]
import sys, csv, collections, statistics, bisect
base = sys.argv[1]; s0 = int(sys.argv[2]); ns = int(sys.argv[3])
HS = [float(x) for x in sys.argv[4].split(',')] if len(sys.argv) > 4 else [0.005, 0.008, 0.01, 0.016, 0.02, 0.03, 0.05, 0.1]
H0 = 0.005
seeds = list(range(s0, s0 + ns))
TARGET = ['ルブラン法', '甜菜糖', 'ガス灯', '機関車', '転炉鋼']
OUTSIDE = ['缶詰', '電動機', '蒸気機関']
ROWS = TARGET + OUTSIDE
WIN = {'ルブラン法': (1770, 1819), '甜菜糖': (1790, 1839), 'ガス灯': (1790, 1839), '機関車': (1810, 1859), '転炉鋼': (1830, 1889),
       '缶詰': (1790, 1830), '電動機': (1860, 1950), '蒸気機関': (1760, 1800)}

def rd(p):
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); return {k: i for i, k in enumerate(h)}, list(r)

def fl(x):
    try: return float(x)
    except ValueError: return float('nan')

V = [('今', None)] + [(f'h{h:g}', h) for h in HS] + [('H2', 'N')]
B = ['下', '上']
res = {(v, b): collections.defaultdict(list) for v, _ in V for b in B}
actual = collections.defaultdict(list)
chk = collections.Counter(); NR = []
for s in seeds:
    ix, E = rd(f'{base}/engineer_s{s}.tsv')
    dix, D = rd(f'{base}/disc_s{s}.tsv')
    cix, C = rd(f'{base}/clock_s{s}.tsv')
    nix, NT = rd(f'{base}/nation_s{s}.tsv')
    nq = collections.Counter(); qyear = {}
    for r in NT:
        q = int(r[nix['quarter']]); nq[q] += 1; qyear[q] = int(r[nix['year']])
    NR += list(nq.values())
    stage = collections.defaultdict(list)
    for c in C:
        if c[0] == 'T' and c[cix['stageNew']] not in ('nan', ''): stage[c[cix['row']]].append((int(c[cix['quarter']]), float(c[cix['stageNew']])))
    tt = {}; actE = collections.defaultdict(list)
    for r in D:
        if r[0] != 'E' or r[dix['row']] not in ROWS: continue
        key = (r[dix['nation']], r[dix['row']])
        if key not in tt: tt[key] = fl(r[dix['transmitTerm']]); actE[r[dix['row']]].append((int(r[dix['year']]), r[dix['nation']]))
    ev = collections.defaultdict(list); samp = collections.defaultdict(list)
    for e in E:
        row = e[4]
        if row not in ROWS: continue
        q = int(e[1]); yr = int(e[2]); n = e[3]; te = fl(e[7]); ne = fl(e[9]); sh = fl(e[13])
        if not (sh == sh): sh = 0.0
        if int(e[5]) <= 1780: sh = float('inf')   # d≦0 の行（蒸気機関）は自国の項が 1（OwnWorldShare の端）＝h に依らない
        if e[0] == 'E':
            if any(x[2] == n for x in ev[row]): continue
            ev[row].append((q, yr, n, te, ne, sh, tt.get((n, row), 0.0)))
        elif e[0] == 'T' and e[8] != '1' and te == te:
            samp[row].append((q, yr, n, te, ne, sh))
    for row in ROWS:
        L = sorted(actE[row]); actual[row].append((L[0] if L else None, len({n for y, n in L if y <= L[0][0] + 20}) if L else 0))
        st = sorted(stage[row]); sq = [x[0] for x in st]
        for v, hv in V:
            def h_at(q):
                if hv is None: return H0
                if hv == 'N': return 1.0 / nq[q] if nq.get(q) else float('nan')
                return hv
            q0 = None   # 下の限の最初の国が開いた四半期（最初の国は伝わりを持てない＝上の限も伝わりはこの四半期から）
            for b in B:
                opens = {}; oq = {}
                # 基線の E 行：開いた四半期から、段だけ進めて案の式で数え直す
                for (q, yr, n, te, ne, sh, trn) in ev[row]:
                    own0 = (1.0 if sh == float('inf') else sh / (sh + H0)) if sh > 0 else 0.0
                    if not (own0 > 0):
                        sg0 = 0.0
                    else:
                        sg0 = te / (70.0 * own0)
                    addv = trn if (b == '上' and trn == trn) else 0.0
                    cand = [(q, sg0)] + [(cq, max(sg0, cs)) for (cq, cs) in st[bisect.bisect_right(sq, q):]]
                    for (cq, sg) in cand:
                        h = h_at(cq) if cq in nq else h_at(q)
                        own = (1.0 if sh == float('inf') else sh / (sh + h)) if sh > 0 else 0.0
                        add = addv if (q0 is not None and cq >= q0) else 0.0
                        if 70.0 * sg * own + ne + add >= 100.0 - 1e-9:
                            y = qyear.get(cq, yr)
                            if n not in opens or y < opens[n]: opens[n] = y; oq[n] = cq
                            break
                    if v == '今' and b == '上' and row in TARGET:   # 蒸気機関（d≦0・開幕から知る国と伝わりで開く行）は確かめの外
                        chk['E 行'] += 1
                        if not (70.0 * sg0 * own0 + ne + (addv if q0 is not None and q >= q0 else 0.0) >= 100.0 - 1e-6): chk['今の上の限で E 行が 100 に届かない'] += 1
                # T 行（未発見の国・伝わり 0）
                for (q, yr, n, te, ne, sh) in samp[row]:
                    sq_i = bisect.bisect_right(sq, q + 1) - 1
                    sg = st[sq_i][1] if sq_i >= 0 else float('nan')
                    if not (sg == sg): continue
                    own = (1.0 if sh == float('inf') else sh / (sh + h_at(q))) if sh > 0 else 0.0
                    if 70.0 * sg * own + ne >= 100.0 - 1e-9:
                        if n not in opens or yr < opens[n]: opens[n] = yr; oq[n] = q
                if b == '下' and oq: q0 = min(oq.values())
                if opens:
                    y0 = min(opens.values()); first = sorted(n for n, y in opens.items() if y == y0)
                    c20 = sum(1 for y in opens.values() if y <= y0 + 20)
                    res[(v, b)][row].append(((y0, first[0], len(first)), c20))
                else:
                    res[(v, b)][row].append((None, 0))
print(f'# 生 {base}・種 {seeds[0]}〜{seeds[-1]}（{ns} 種）・下＝伝わり 0・上＝伝わりを基線の E 行の値で入れた写し（下の限の最初の国が開いた四半期から）・段は clock_s で進める')
print(f'# 確かめ：{dict(chk)}（5 行で、今の上の限で E 行が届かない件が 0 なら、写しは基線の開いた国を全て写す）')
def line(label, L, row):
    ys = [f[0] for f, _ in L if f]; w = WIN[row]; inw = sum(1 for y in ys if w[0] <= y <= w[1])
    who = collections.Counter(f[1] for f, _ in L if f); tie = [f[2] for f, _ in L if f]
    c = [k for _, k in L]
    return inw, f'  {row}{"" if row in TARGET else "（狙いの外）"}: 窓{w[0]}〜{w[1]}の内 {inw}/{len(L)}・開いた種 {len(ys)}・初年の中央 {statistics.median(ys) if ys else "-"}・最初の国 {dict(who.most_common(4))}・同じ年に並んだ最初の国の数の中央 {statistics.median(tie) if tie else "-"}・20 年の内の国の数 {c}・中央 {statistics.median(c)}'
print('## 基線の実際（disc_s の E 行）')
for row in ROWS:
    L = [((f[0], f[1], 1) if f else None, k) for f, k in actual[row]]
    print(line('実際', L, row)[1])
for v, _ in V:
    for b in B:
        print(f'## 案 {v}・{b}の限')
        tot = 0
        for row in ROWS:
            inw, t = line(v, res[(v, b)][row], row)
            if row in TARGET: tot += inw
            print(t)
        print(f'  5 行の窓の内の合計 {tot}/{5 * ns}')
print(f'## 国の数（nation_s の行の数・四半期ごと＝H2 の 1÷N の N）：最小 {min(NR)}・中央 {statistics.median(NR)}・最大 {max(NR)}')
