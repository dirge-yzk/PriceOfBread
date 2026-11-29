# (1452) c156po 読む線：政体の名の 2 本の式を同じ行で並べる（読むだけ・コミットしない）
# 使い方: python po.py <repo> <keep> <out> [seedLo seedHi]
import sys, os, re, io, collections
repo, keep, out = sys.argv[1], sys.argv[2], sys.argv[3]
lo, hi = (int(sys.argv[4]), int(sys.argv[5])) if len(sys.argv) > 5 else (1, 10)
seeds = range(lo, hi + 1)
POL = ['Absolutist', 'Despotic', 'Shogunate', 'ConstitutionalMonarchy', 'Republic', 'BourgeoisDictatorship',
       'ProletarianDictatorship', 'MilitaryDictatorship', 'Anarchy']
JA = ['絶対王政', '専制', '幕府', '立憲君主', '共和', 'ブル独裁', 'プロ独裁', '軍事独裁', '無政府']
PI = {n: i for i, n in enumerate(POL)}
os.makedirs(out, exist_ok=True)
def W(name, text):
    with open(os.path.join(out, name), 'wb') as f: f.write(text.encode('utf-8'))

# ---- 正解の表を HistoricalReference.cs から写す（正規表現・手で写さない）
src = open(os.path.join(repo, 'PriceOfBread.SimCore/HistoricalReference.cs'), 'rb').read().decode('utf-8-sig')
tb = src[src.index('HistoricalEntry[] Table ='):]
tb = re.sub(r'Note:\s*"(?:[^"\\]|\\.)*"', 'Note: ""', tb)
tb = re.sub(r'//[^\n]*', '', tb)
parts = re.split(r'\n\s*new\("', tb)[1:]
def pols(s): return [PI[x] for x in re.findall(r'Polity\.(\w+)', s)]
def named(body, key):
    m = re.search(r'\b' + key + r':\s*\[([^\]]*)\]', body)
    return m.group(1) if m else None
Table = []
for p in parts:
    m = re.match(r'([^"]*)",\s*"([^"]*)",\s*\[([^\]]*)\],\s*\[([^\]]*)\]', p)
    e = dict(nation=m.group(1), cap=m.group(2), exact=pols(m.group(3)), near=pols(m.group(4)))
    body = p[m.end():]
    for k in ('Exact1820', 'Exact1870', 'Exact1920', 'Exact1950', 'Near1950'):
        v = named(body, k); e[k] = pols(v) if v is not None else None
    for k in ('SuzerainsOk1950', 'SuzerainsOk'):
        v = named(body, k); e[k] = re.findall(r'"([^"]*)"', v) if v is not None else None
    e['SubjugatedOk'] = bool(re.search(r'\bSubjugatedOk:\s*true', body))
    Table.append(e)
W('table_parsed.tsv', 'nation\texact\tnear\tsubjOk\tsuzOk\tex1820\tex1870\tex1920\tex1950\tnear1950\tsuzOk1950\n' + ''.join(
    '\t'.join(str(x) for x in (e['nation'], e['exact'], e['near'], e['SubjugatedOk'], e['SuzerainsOk'], e['Exact1820'],
                               e['Exact1870'], e['Exact1920'], e['Exact1950'], e['Near1950'], e['SuzerainsOk1950'])) + '\n' for e in Table))

def match(pol, suz, exact, near, subjOk, suzOk):   # HistoricalReference.cs:202 PolityMatch の写し
    subj = subjOk and len(suz) > 0
    ex = (subj and (suzOk is None or suz in suzOk)) or pol in exact
    return ex, ex or subj or (near is not None and pol in near)

SECT = {151: '1820', 351: '1870', 551: '1920', 523: '主(1914)', 667: '1950'}
pair = collections.Counter(); pairN = collections.Counter(); name3 = collections.Counter()
rowsTot = 0
sectRow = {}        # (seed,q,nation) -> (pol,der)
runs = {}           # (seed,nation) -> [(q,pol,der)]
for s in seeds:
    with io.open(os.path.join(keep, 'base_ins', 'center_s%d.tsv' % s), encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t')
        iq, inn, ip, inm, idr = h.index('quarter'), h.index('nation'), h.index('polityCode'), h.index('nameCode'), h.index('derivedPolityCode')
        for ln in f:
            c = ln.rstrip('\n').split('\t')
            q, n, p, nm, d = int(c[iq]), c[inn], int(c[ip]), int(c[inm]), int(c[idr])
            rowsTot += 1
            pair[(p, d)] += 1; pairN[(n, p, d)] += 1; name3[(p, nm)] += 1
            if q in SECT: sectRow[(s, q, n)] = (p, d)
            runs.setdefault((s, n), []).append((q, p, d))

# ---- 問い 1：組の表
L = ['# 問い 1：同じ行（同じ世界・同じ四半期の終わり）の w.Polity × PolityFromShares（M・種 %d〜%d・国×四半期 %d）' % (lo, hi, rowsTot),
     'w.Polity\\画面の式\t' + '\t'.join(JA) + '\t計\t一致\t不一致の割合']
for p in range(9):
    tot = sum(pair[(p, d)] for d in range(9))
    L.append(JA[p] + '\t' + '\t'.join(str(pair[(p, d)]) for d in range(9)) + '\t%d\t%d\t%s' % (tot, pair[(p, p)], ('%.1f%%' % (100 * (1 - pair[(p, p)] / tot))) if tot else '-'))
L.append('計\t' + '\t'.join(str(sum(pair[(p, d)] for p in range(9))) for d in range(9)) + '\t%d' % rowsTot)
mis = rowsTot - sum(pair[(p, p)] for p in range(9))
ds = sum(pair[(p, d)] for p in (1, 2) for d in range(9))
misNoDS = mis - sum(pair[(p, d)] for p in (1, 2) for d in range(9) if d != p)
L.append('不一致（全て）\t%d / %d = %.1f%%' % (mis, rowsTot, 100 * mis / rowsTot))
L.append('専制の行\t%d（画面の式が専制を出した行 %d）' % (sum(pair[(1, d)] for d in range(9)), sum(pair[(p, 1)] for p in range(9))))
L.append('幕府の行\t%d（画面の式が幕府を出した行 %d）' % (sum(pair[(2, d)] for d in range(9)), sum(pair[(p, 2)] for p in range(9))))
L.append('不一致（専制と幕府の行を母数からも外す）\t%d / %d = %.1f%%' % (misNoDS, rowsTot - ds, 100 * misNoDS / (rowsTot - ds)))
L.append('専制→絶対王政・幕府→絶対王政 を一致と見なした時の不一致\t%d / %d = %.1f%%' % (mis - pair[(1, 0)] - pair[(2, 0)], rowsTot, 100 * (mis - pair[(1, 0)] - pair[(2, 0)]) / rowsTot))
m3 = sum(v for (p, nm), v in name3.items() if p != nm)
L.append('w.Polity と nameCode（PowerCenter.NameOf）の不一致\t%d / %d' % (m3, rowsTot))
W('q1_pair.tsv', '\n'.join(L) + '\n')

# ---- ヌル腕：w.Polity の周辺だけ（center が無い）
L = ['# w.Polity の周辺の分布（parlseat の polityCode・国×四半期）。n1・n2 には center が無い＝組の表は作れない', '腕\t' + '\t'.join(JA) + '\t計']
for arm in ('base_ins', 'n1', 'n2'):
    cnt = collections.Counter(); ok = True
    for s in seeds:
        fp = os.path.join(keep, arm, 'parlseat_s%d.tsv' % s)
        if not os.path.exists(fp): ok = False; break
        with io.open(fp, encoding='utf-8-sig') as f:
            h = f.readline().rstrip('\n').split('\t'); ip = h.index('polityCode')
            for ln in f: cnt[int(ln.split('\t')[ip])] += 1
    L.append(arm + '\t' + ('\t'.join(str(cnt[p]) for p in range(9)) + '\t%d' % sum(cnt.values()) if ok else '表が無い'))
W('q1_null_marginal.tsv', '\n'.join(L) + '\n')

# ---- 宗主の状態を dep の出来事から組む
def suz_at(s):
    ev = []
    with io.open(os.path.join(keep, 'base_ins', 'dep_s%d.tsv' % s), encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t')
        for i, ln in enumerate(f):
            c = ln.rstrip('\n').split('\t')
            ev.append((int(c[1]), i, int(c[0]), c[5], c[6], c[14], c[15]))
    ev.sort(key=lambda x: (x[0], 0 if x[2] == 1 else 1, x[1]))
    state = {}; snaps = {}; fin = None; qs = sorted(SECT); k = 0
    for (mo, i, kind, su, de, lb, la) in ev:
        while k < len(qs) and mo // 3 > qs[k]: snaps[qs[k]] = dict(state); k += 1
        if kind == 1: state[de] = su
        elif kind == 3:
            if state.get(de) == su: del state[de]
        elif kind == 2: fin = lb or la
    while k < len(qs): snaps[qs[k]] = dict(state); k += 1
    return snaps, len(state), fin
SUZ = {}; L = ['seed\t組んだ終局のリンクの数\tdep の終局の行の数（linksBeforeCount）']
for s in seeds:
    SUZ[s], nfin, fin = suz_at(s); L.append('%d\t%d\t%s' % (s, nfin, fin))
W('q2_suzerain_check.tsv', '\n'.join(L) + '\n')

# ---- 問い 2：節ごとの exact・near
def sect_keys(e, q):
    if q == 151: return e['Exact1820'], None, False, None
    if q == 351: return e['Exact1870'], None, False, None
    if q == 551: return e['Exact1920'], None, False, None
    if q == 667: return e['Exact1950'], e['Near1950'], e['SuzerainsOk1950'] is not None, e['SuzerainsOk1950']
    return e['exact'], e['near'], e['SubjugatedOk'], e['SuzerainsOk']
L = ['# 問い 2：節ごと・国ごと。der＝PolityFromShares（今の物差し）・lab＝w.Polity（替えた時）。n＝center に行が在った種の数',
     '節\t国\tn\t行なし\texact_der\texact_lab\tnear_der\tnear_lab\t従属の種\t種ごとの w.Polity\t種ごとの 画面の式']
S = ['# 問い 2 の要約：国ごとの割合の平均（成績表と同じ作り＝国ごとの割合を国で平均）', '節\t国の数\texact_der\texact_lab\t差(lab−der)\tnear_der\tnear_lab\t差\t種×国で数えた exact_der\texact_lab\t行なし（種×国）']
for q in (151, 351, 551, 523, 667):
    acc = []; cx = [0, 0, 0, 0, 0, 0]
    for e in Table:
        ex, nr, sj, so = sect_keys(e, q)
        if ex is None: continue
        n = xd = xl = nd = nl = miss = subj = 0; pl = []; dl = []
        for s in seeds:
            r = sectRow.get((s, q, e['nation']))
            if r is None: miss += 1; continue
            suz = SUZ[s][q].get(e['nation'], '')
            if suz: subj += 1
            a, b = match(r[1], suz, ex, nr, sj, so); c, d = match(r[0], suz, ex, nr, sj, so)
            n += 1; xd += a; nd += b; xl += c; nl += d; pl.append(JA[r[0]]); dl.append(JA[r[1]])
        cx[0] += xd; cx[1] += xl; cx[2] += n; cx[3] += miss
        if n: acc.append((xd / n, xl / n, nd / n, nl / n))
        L.append('%s\t%s\t%d\t%d\t%d\t%d\t%d\t%d\t%d\t%s\t%s' % (SECT[q], e['nation'], n, miss, xd, xl, nd, nl, subj, ' '.join(pl), ' '.join(dl)))
    m = [sum(a[i] for a in acc) / len(acc) for i in range(4)]
    S.append('%s\t%d\t%.1f%%\t%.1f%%\t%+.1fpt\t%.1f%%\t%.1f%%\t%+.1fpt\t%d/%d\t%d/%d\t%d' % (SECT[q], len(acc), 100 * m[0], 100 * m[1], 100 * (m[1] - m[0]),
             100 * m[2], 100 * m[3], 100 * (m[3] - m[2]), cx[0], cx[2], cx[1], cx[2], cx[3]))
    S.append('  国ごとの割合の和\texact_der %.1f\texact_lab %.1f' % (sum(a[0] for a in acc), sum(a[1] for a in acc)))
W('q2_sections_by_nation.tsv', '\n'.join(L) + '\n'); W('q2_sections_summary.tsv', '\n'.join(S) + '\n')

# ---- 問い 3：差の大きい国・1 年だけの揺れ
byN = collections.Counter(); totN = collections.Counter()
for (n, p, d), v in pairN.items():
    totN[n] += v
    if p != d: byN[n] += v
L = ['# 問い 3a：国ごとの不一致（国×四半期・10 種の和。÷4 で国×年）', '国\t行\t不一致\t割合\t主な組（w.Polity→画面の式: 四半期）']
for n, v in sorted(byN.items(), key=lambda x: -x[1])[:25]:
    top = sorted(((pp, dd, vv) for (nn, pp, dd), vv in pairN.items() if nn == n and pp != dd), key=lambda x: -x[2])[:4]
    L.append('%s\t%d\t%d\t%.1f%%\t%s' % (n, totN[n], v, 100 * v / totN[n], ' / '.join('%s→%s:%d' % (JA[a], JA[b], c) for a, b, c in top)))
W('q3_by_nation.tsv', '\n'.join(L) + '\n')
def flick(col):
    nrun = 0; nq = 0; ch = 0; by = collections.Counter(); bynat = collections.Counter()
    for (s, n), rs in runs.items():
        rs.sort(); seg = []
        for (q, p, d) in rs:
            v = (p, d)[col]
            if seg and seg[-1][0] == v and seg[-1][2] + 1 == q: seg[-1][2] = q
            else: seg.append([v, q, q])
        ch += sum(1 for i in range(1, len(seg)) if seg[i][1] == seg[i - 1][2] + 1)
        for i in range(1, len(seg) - 1):
            a, b, c = seg[i - 1], seg[i], seg[i + 1]
            ln = b[2] - b[1] + 1
            if ln <= 4 and a[0] == c[0] and a[2] + 1 == b[1] and b[2] + 1 == c[1]:
                nrun += 1; nq += ln; by[(a[0], b[0])] += 1; bynat[n] += 1
    return nrun, nq, ch, by, bynat
L = ['# 問い 3b：名が 4 四半期以下だけ別の名になって元の名へ戻る区間（A→B→A・B の長さ 1〜4 四半期・10 種の和）', '式\t区間の数\t国×四半期\t名の変わり目の総数\t主な型\t多い国']
for col, nm in ((0, 'w.Polity'), (1, '画面の式')):
    a, b, c, by, bn = flick(col)
    L.append('%s\t%d\t%d\t%d\t%s\t%s' % (nm, a, b, c, ' / '.join('%s→%s→戻る:%d' % (JA[x], JA[y], v) for (x, y), v in by.most_common(6)),
                                 ' / '.join('%s:%d' % kv for kv in bn.most_common(8))))
W('q3_flicker.tsv', '\n'.join(L) + '\n')
print('done', rowsTot, len(Table))
