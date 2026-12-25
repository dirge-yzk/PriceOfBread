"""(2278) c354ck 門と止める線の読み手（事前登録 measurements/m2278_20261225_prereg_ck.txt の [4]）。
使い方：python -I -X utf8 read_ck.py <生の置き場> <最初の種> <最後の種> [gate]　（P1 の線と P5 の記録の境は種 1〜10 の和の数＝ほかの種では数だけ出す）
読む表：labeltier_s・secession_s・cwend_s（列の名で読む）。gate を付けると、破れか読めない生で終了 1。
〈主流なのに中核でない行〉の数え方は設計の台本 base2.py と同じ：secession_s の本国格の州の行（計器が選んだ国は毎四半期・ほかの国は年の末だけ）で、州の文化が国の札と同じなのに中核の割合 0.3 未満。
P5（分離独立の戦争の終わり）は世界の数＝記録だけで、破れても終了 1 にしない（事前登録の追記 2・README_線の担当 §2・台帳 A042）。
植民地だけの独立の〈前の割合〉は、親の国（cwend_s の parentName。戦争が終わっていなければ、その四半期に植民地格の州が減った国）の同じ文化の植民地格の州のうち、次の年の末の表から消えた州（新しい国の首都）で引く。
首都は secession_s に無い＝人口は本国格の和からの差・中核は 1 と置く。州の文化は world.json と places.json の字（州の文化は動かない）。"""
import collections, csv, json, os, sys
ROOT, S0, S1, GATE = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), 'gate' in sys.argv[4:]
SC = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'PriceOfBread.SimCore')
P1_STOP, P5_STOP, CORE_KEEP, COLONY_MIN = 144, 6, 0.9, 0.5
cul = {}
for f in ('places.json', 'world.json'):
    st = [json.load(open(os.path.join(SC, f), encoding='utf-8'))]
    while st:
        o = st.pop()
        if isinstance(o, dict):
            k = o.get('city') or o.get('name')
            if k and 'culture' in o: cul[k] = o['culture'] or ''
            st += [v for v in o.values() if isinstance(v, (dict, list))]
        elif isinstance(o, list): st += [v for v in o if isinstance(v, (dict, list))]
def rows(t, s):
    with open(f'{ROOT}/{t}_s{s}.tsv', encoding='utf-8') as fh: yield from csv.DictReader(fh, delimiter='\t')
tot = collections.Counter(); chgN = collections.Counter(); swapN = collections.Counter(); restN = collections.Counter(); civil = []; colony = []; bad = []; miss = set(); share = True
for s in range(S0, S1 + 1):
    for t in ('labeltier', 'secession'):
        if not os.path.exists(f'{ROOT}/{t}_s{s}.tsv'): bad.append(f'種 {s} の {t}_s が無い')
    if bad: continue
    lab = {}; by = collections.defaultdict(list); chg = 0
    for r in rows('labeltier', s):
        q, n = int(r['quarter']), r['nation']
        if by[n] and by[n][-1][1]['powerCulture'] != r['powerCulture']: chg += 1; chgN[n] += 1
        lab[q, n] = r; by[n].append((q, r)); share &= 'coreEthnicShare' in r
        if (n, r['powerCulture']) in (('日本', '漢'), ('イギリス', 'フランス')): tot['cross'] += 1
    g = collections.defaultdict(list); pre = collections.defaultdict(list); reg = collections.defaultdict(dict)   # reg＝四半期ごとの（州→国・州の文化・植民地格か・中核の割合）。 pre＝（四半期・国・州の文化・植民地格か）ごとの中核の割合
    for r in rows('secession', s):
        pre[int(r['quarter']), r['nation'], cul.get(r['region'], ''), r['tier'] == 'Colonial'].append(float(r['coreShareMeanShare']))
        reg[int(r['quarter'])][r['region']] = (r['nation'], cul.get(r['region'], ''), r['tier'] == 'Colonial', float(r['coreShareMeanShare']))
        if r['tier'] == 'Colonial': continue
        if r['region'] not in cul: miss.add(r['region'])
        g[int(r['quarter']), r['nation']].append((cul.get(r['region'], ''), float(r['coreShareMeanShare']), float(r['popK'])))
    a = b = 0
    for (q, n), rs in g.items():
        l = lab.get((q, n))
        if l is None or not l['powerCulture']: continue
        t = collections.Counter(); pw = 0.0
        for k, v, p in rs:
            if k: t[k] += v * p; pw += p
        t[l['capCulture']] += max(0.0, float(l['homeLabelledPopC']) - pw)
        core = max(t, key=t.get) if max(t.values()) > 0 else l['powerCulture']
        x = sum(1 for k, v, p in rs if k == l['powerCulture'] and v < 0.3)
        if core != l['powerCulture']: a += x; swapN[n] += x
        else: b += x; restN[n] += x
    ev = list(rows('cwend', s)) if os.path.exists(f'{ROOT}/cwend_s{s}.tsv') else []   # 1 件も無い種は表が無い
    sec = sum(e['secessionFlag'] == '1' for e in ev)
    def before(q0, culture, col, nation=None):   # 建国の前の最後の年の末の、同じ文化の州の中核の割合の最小（首都は表に無い）
        v = [(q, min(x)) for (q, n, c, k), x in pre.items() if q0 - 8 <= q <= q0 and c == culture and k == col and nation in (None, n)]
        top = max((q for q, _ in v), default=None); return min((x for q, x in v if q == top), default=None)
    def before_col(n, q0, culture):   # 植民地だけの独立の前の、親の行が在る最後の四半期の割合と、引いた州の名
        par = {e['parentName'] for e in ev if e['rebelName'] == n} or {m for (q, m), l in lab.items() if q == q0 - 1 and ((q0, m) not in lab or int(lab[q0, m]['colonialRegions']) < int(l['colonialRegions']))}
        top = max((q for q in reg if q0 - 8 <= q < q0 and any(v[0] in par for v in reg[q].values())), default=None); nxt = min((q for q in reg if q >= q0 and q % 4 == 3), default=None)
        if top is None: return None, []
        c = {k: v[3] for k, v in reg[top].items() if v[0] in par and v[1] == culture and v[2]}
        gone = {k: v for k, v in c.items() if nxt is not None and k not in reg[nxt]}   # 首都は表に無い
        c = gone or c; return min(c.values(), default=None), sorted(c)[:4]
    onlycol = set()   # 親が植民地格の州だけの国だった反乱国（この線の前と同じく裏返る＝門の外）
    for e in ev:
        rb0 = by[e['rebelName']]; p0 = lab.get((rb0[0][0] - 1, e['parentName'])) if rb0 else None
        if p0 is not None and p0['regions'] == p0['colonialRegions']: onlycol.add(e['rebelName'])
        if e['secessionFlag'] == '1': continue
        rb = [r for q, r in by[e['rebelName']] if q <= int(e['quarter'])]
        if not rb: civil.append((s, e['quarter'], e['rebelName'], None, None, None)); continue
        q0 = next(q for q, r in by[e['rebelName']]) - 1; pl = lab.get((q0, e['parentName']))
        same = pl is not None and pl['powerCulture'] == rb[0]['powerCulture'] and e['rebelName'] not in onlycol
        civil.append((s, e['quarter'], e['rebelName'], same, min(float(r['coreEthnicShare']) for r in rb) if share else None, before(q0, rb[0]['capCulture'], False, e['parentName'])))
    for n, v in by.items():
        q, r = v[0]
        if q > 0 and r['regions'] == r['colonialRegions']: colony.append((s, q, n, float(r['coreEthnicShare']) if share else None, *before_col(n, q, r['capCulture']), n in onlycol))
    print(f'種 {s}\t札が入れ替わった国の〈主流なのに中核でない行〉 {a}\t入れ替わっていない国の同じ行 {b}\t札の変わり {chg}\t分離独立の戦争の終わり {sec}\t政体の内戦の終わり {len(ev) - sec}')
    tot['a'] += a; tot['b'] += b; tot['chg'] += chg; tot['sec'] += sec
print('文化の字が無い州', sorted(miss)[:5])
print('P1 の国ごと', swapN.most_common(12)); print('P2 の国ごと', [x for x in restN.most_common(8) if x[1]]); print('P3 の国ごと', chgN.most_common(12)); print('日本の札〈漢〉とイギリスの札〈フランス〉の四半期', tot['cross'])
print('政体の内戦（種・終わり・反乱国・親と同じ札で親に本国が在るか・中核の割合の最小・前の年の末の親の表の割合）', civil); print('植民地だけの独立（種・最初の四半期・国・中核の割合・前の年の末の割合・引いた州・親も植民地格だけか）', colony)
if not share: bad.append('labeltier_s に coreEthnicShare の列が無い（P4 と植民地だけの独立は読めない）')
R = [('P1 札が入れ替わった国の行（予言 70 以下）', tot['a'], tot['a'] <= P1_STOP, f'{P1_STOP} 以下')] if (S0, S1) == (1, 10) else []
if share:
    lo = [c for c in civil if c[3] and not (c[4] >= (CORE_KEEP if c[5] is None else min(CORE_KEEP, c[5] - 0.02)))]; R.append(('P4 同じ札の反乱国の中核の割合', lo or f'{sum(bool(c[3]) for c in civil)} 件とも満たす', not lo, f'{CORE_KEEP} 以上（前の割合が 0.92 未満なら前−0.02 以上）'))
    lo = [c for c in colony if not (c[3] >= COLONY_MIN) and not c[6] and not (c[4] is not None and c[4] > 0.5)]; R.append(('植民地だけの独立の中核の割合', lo or f'{len(colony)} 件とも満たす', not lo, f'{COLONY_MIN} 以上'))
    lo = [c for c in colony if not (c[3] >= COLONY_MIN) and (c[6] or (c[4] is not None and c[4] > 0.5))]
    if lo: print('記録：前から半分より中核だった植民地が今までどおり裏返って 0.5 未満（この線で変わらない道）', lo)
print('P3 札の変わり（予言 15 以下・門でない）', tot['chg']); print('記録：P1 と P2 の和（減り幅はこの和で読む。P1 だけの減りは配線の確かめ）', tot['a'] + tot['b'])
if (S0, S1) == (1, 10): print('記録：P5 分離独立の戦争の終わり（世界の数・止めない）', tot['sec'], '｜ 基線の 2 倍', P5_STOP, 'を超えた＝記録の先頭に書く' if tot['sec'] > P5_STOP else '以下')
for n, v, ok, lim in R: print('通る' if ok else '★破れ', n, v, '｜', lim)
for x in bad: print('★読めない', x)
if GATE and (bad or not all(r[2] for r in R)): sys.exit(1)
