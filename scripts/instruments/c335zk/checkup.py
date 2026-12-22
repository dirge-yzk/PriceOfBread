# (2186) 検診の読み手（上書き 37 (g)）。成績表の中の食い違いと、物差し 七・八を表から読む。C# に触れない・結果を変えない。
# 使い方：python -I -X utf8 scripts/instruments/c335zk/checkup.py <成績表> <keep の表のフォルダ（nation_s*.tsv）>
#         python -I -X utf8 scripts/instruments/c335zk/checkup.py --selftest
# 読むもの：①成績表の割合の行の和（100% を超えた行と量）②同じ量を 2 か所に書く行どうしの差 ③物差し 七 ④物差し 八。
# 画面の表（TradeTables.cs の輸出の世界シェアの分母など）は画面の側の件＝ここでは読まない（成績表の中の件と分けて報告に書く）。
# 列の名は表の見出しから引く（無ければ止める）。国は開幕の行の名で引き、同定は pop_s の nationUid（(2215) 国の個体の通し番号）。
# nation_s・region_s の nationIndex は Nations 上の今の位置で、国が消えると詰まって別の国を指す＝鍵に使わない。pop_s の（四半期・国の名）から nationUid を引く。
import csv, glob, os, re, sys
from collections import defaultdict

OPEN_COLS = ('quarter', 'year', 'nation', 'populationK', 'realGdpPerYear', 'coreRegions', 'integratedRegions')
POWERS = ('イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', 'アメリカ', '日本', '清')   # 物差し 七（大国 8）
FOUR = ('イギリス', 'フランス', 'オーストリア', 'プロイセン')                                     # 物差し 八
YEAR_7, YEAR_8 = 1913, 1914
MAJORITY = 5      # 8 国中の過半
ROUND_PER_ITEM_INT = 0.5   # 整数の％表示 1 項目あたりの丸めの幅
ROUND_PER_ITEM_1DP = 0.05  # 小数 1 桁の％表示


# ---------- 成績表 ----------
RX_BLOCK = re.compile(r'^\s+(\S+)\s+(\d+)\s+\(\s*(\d+(?:\.\d+)?)%\)\s*$')
RX_ASCII_TOK = re.compile(r'([A-Za-z_]+)\s*(\d+(?:\.\d+)?)\s*%')
RX_ANY_TOK = re.compile(r'([^\s:：%0-9][^\s:：%0-9]*)\s*(\d+(?:\.\d+)?)\s*%')


def is_over(tot, tol):
    """排他の割合の行の和が、丸めの幅を超えて 100 を超えるか。"""
    return tot > 100 + tol


def sheet_sums(text):
    """割合の行の和。返り値：[(種類, 見出しか行, 項目数, 和, 丸めの幅, 排他か)]。"""
    out = []
    lines = text.split('\n')
    i = 0
    while i < len(lines):
        m = RX_BLOCK.match(lines[i])
        if m:
            head = lines[i - 1].strip() if i else ''
            j, tot, n, cnt = i, 0.0, 0, 0
            while j < len(lines) and RX_BLOCK.match(lines[j]):
                mm = RX_BLOCK.match(lines[j]); tot += float(mm.group(3)); cnt += int(mm.group(2)); n += 1; j += 1
            out.append(('分布', head, n, tot, ROUND_PER_ITEM_1DP * n, True, cnt))
            i = j
            continue
        ln = lines[i]
        if ':' in ln or '：' in ln:
            tail = re.split(r'[:：]', ln, 1)[1]
            toks = RX_ASCII_TOK.findall(tail)
            if len(toks) >= 2 or (len(toks) == 1 and '最頻' in ln):
                out.append(('行', ln.strip(), len(toks), sum(float(v) for _, v in toks), ROUND_PER_ITEM_INT * len(toks), True, 0))
            else:
                toks2 = RX_ANY_TOK.findall(tail)
                if len(toks2) >= 2 and not toks:
                    out.append(('行', ln.strip(), len(toks2), sum(float(v) for _, v in toks2), ROUND_PER_ITEM_INT * len(toks2), False, 0))
        i += 1
    return out


def sheet_cross(text, final_nations, seeds):
    """同じ量を 2 か所に書く行どうしの差。返り値：[(名, 1 つ目, 2 つ目, 差か None, 一致か)]。"""
    res = []
    lines = text.split('\n')
    # 国数×種：分布の見出しの〈全 N 国×seed〉と分布の件数の和と keep の最終四半期の国数の和
    for i, ln in enumerate(lines):
        mm = re.search(r'全(\d+)国×seed', ln)
        if mm:
            hd = int(mm.group(1)); k = i + 1; cnt = 0
            while k < len(lines) and RX_BLOCK.match(lines[k]):
                cnt += int(RX_BLOCK.match(lines[k]).group(2)); k += 1
            res.append(('政体の分布：見出しの国数×種と件数の和', hd, cnt, cnt - hd, cnt == hd))
            if final_nations is not None:
                res.append(('政体の分布の件数の和と keep の最終四半期の国数の和', cnt, final_nations, final_nations - cnt, cnt == final_nations))
            for ii, l2 in enumerate(lines[i + 1:i + 1 + 1]):
                pass
    # 勝者分布の勝ちの和＝種の数
    for i, ln in enumerate(lines):
        if ln.startswith('勝者分布'):
            k = i + 1; w = 0
            while k < len(lines) and re.match(r'^\s+\S+\s+(\d+)\s*勝', lines[k]):
                w += int(re.match(r'^\s+\S+\s+(\d+)\s*勝', lines[k]).group(1)); k += 1
            res.append(('勝者分布の勝ちの和と種の数', w, seeds, w - seeds, w == seeds))
    # 政体の出現プレイ数と分布（件数>0 と出現≥1 が同値）
    dist = {}
    for i, ln in enumerate(lines):
        if '最終政体の分布' in ln:
            k = i + 1
            while k < len(lines) and RX_BLOCK.match(lines[k]):
                mm = RX_BLOCK.match(lines[k]); dist[mm.group(1)] = int(mm.group(2)); k += 1
    appear = {}
    for ln in lines:
        mm = re.match(r'^\s+([A-Za-z]\w*)\s+(\d+)/(\d+)\s+プレイ', ln)
        if mm: appear[mm.group(1)] = int(mm.group(2))
    for nm, c in sorted(dist.items()):
        if nm in appear:
            res.append(('政体 %s：分布の件数>0 と出現プレイ数>0 が同じ' % nm, c, appear[nm], None, (c > 0) == (appear[nm] > 0)))
    # 法の多様性：最頻の値＝並びの先頭の値＝最大
    for ln in lines:
        mm = re.match(r'^\s+(\S+)\s+最頻(\d+)\s*%\s*[:：](.*)$', ln)
        if mm:
            vals = [float(v) for _, v in RX_ASCII_TOK.findall(mm.group(3))]
            if vals:
                res.append(('法 %s：最頻のシェアと並びの最大' % mm.group(1), int(mm.group(2)), max(vals), None, int(mm.group(2)) == int(max(vals))))
    return res


def sheet_pop_gross(text):
    """成績表の〈人口次元の内訳〉の行〈名（実測の人口倍率 平均純・領土込み総）〉から {名: 領土込みの倍率}（Runner/Program.cs の PopGrowthGrossMean）。
    keep の人口は植民地と併合の州を含む総人口なので、比べ先はこちら。〈成長倍率の一致〉の行の値は併合の持ち込みを引いた純の倍率で定義が違う。行が無ければ {}。"""
    return {nm: float(g) for nm, g in re.findall(r'(\S+)（実測の人口倍率 平均\d+(?:\.\d+)?・領土込み(\d+(?:\.\d+)?)）', text)}


def sheet_seeds(text):
    mm = re.search(r'seeds\s+(\d+)\.\.(\d+)', text)
    return (int(mm.group(2)) - int(mm.group(1)) + 1) if mm else None


# ---------- keep の表 ----------
def load_uids(folder, seed):
    """(2215) {(四半期, 国の名): nationUid}。pop_s の scope C の行から（国の個体の通し番号は pop_s にだけある）。"""
    f = os.path.join(folder, 'pop_s%d.tsv' % seed)
    if not os.path.exists(f): raise SystemExit('pop_s%d.tsv が無い（国の通し番号 nationUid を引く表）：%s' % (seed, folder))
    out = {}
    with open(f, encoding='utf-8', newline='') as fh:
        rd = csv.reader(fh, delimiter='\t'); head = next(rd)
        for c in ('scope', 'quarter', 'nationUid', 'nation'):
            if c not in head: raise SystemExit('列が無い：%s（%s）' % (c, f))
        isc, iq, iu, inn = (head.index(c) for c in ('scope', 'quarter', 'nationUid', 'nation'))
        for r in rd:
            if len(r) <= max(isc, iq, iu, inn) or r[isc] != 'C': continue
            try: out[(int(r[iq]), r[inn])] = int(r[iu])
            except ValueError: continue
    return out


def load_keep(folder):
    """{種: {nationUid: {'rows': [(quarter, year, pop, real, core, integ, name)], 'open_name': 名}}} と最終四半期の国数の和。"""
    files = sorted(glob.glob(os.path.join(folder, 'nation_s*.tsv')), key=lambda p: int(re.search(r'nation_s(\d+)\.tsv$', p).group(1)))
    if not files: raise SystemExit('nation_s*.tsv が無い：' + folder)
    data = {}; final = 0
    for f in files:
        seed = int(re.search(r'nation_s(\d+)\.tsv$', f).group(1))
        with open(f, encoding='utf-8', newline='') as fh:
            rd = csv.reader(fh, delimiter='\t')
            head = next(rd)
            uids = load_uids(folder, seed)
            ix = {}
            for c in OPEN_COLS:
                if c not in head: raise SystemExit('列が無い：%s（%s）' % (c, f))
                ix[c] = head.index(c)
            nat = defaultdict(list)
            for r in rd:
                if len(r) <= max(ix.values()): continue
                try:
                    uid = uids.get((int(r[ix['quarter']]), r[ix['nation']]))
                    if uid is None: continue   # pop_s に無い（四半期・名）の行は鍵が引けない＝読まない
                    nat[uid].append((int(r[ix['quarter']]), int(r[ix['year']]), float(r[ix['populationK']]), float(r[ix['realGdpPerYear']]),
                                                          r[ix['coreRegions']], r[ix['integratedRegions']], r[ix['nation']]))
                except ValueError:
                    continue
        d = {}
        lastq = 0
        for k, rows in nat.items():
            rows.sort(); d[k] = {'rows': rows, 'open_name': rows[0][6]}
            lastq = max(lastq, rows[-1][0])
        final += sum(1 for k in d if d[k]['rows'][-1][0] == lastq)
        data[seed] = d
    return data, final


def load_core_pop(folder):
    """{種: {nationUid: {年: 本国（tier が Core）の州の人口和の四半期平均, 'open': 開幕}}}。region_s*.tsv が無ければ {}。"""
    out = {}
    for f in sorted(glob.glob(os.path.join(folder, 'region_s*.tsv'))):
        seed = int(re.search(r'region_s(\d+)\.tsv$', f).group(1))
        with open(f, encoding='utf-8', newline='') as fh:
            rd = csv.reader(fh, delimiter='\t'); head = next(rd)
            for c in ('quarter', 'year', 'nation', 'tier', 'populationK'):
                if c not in head: raise SystemExit('列が無い：%s（%s）' % (c, f))
            iq, iy, inn, it, ip = (head.index(c) for c in ('quarter', 'year', 'nation', 'tier', 'populationK'))
            uids = load_uids(folder, seed)
            acc = defaultdict(float); yq = defaultdict(set); minq = None
            for r in rd:
                if r[it] != 'Core': continue
                q = int(r[iq]); k = uids.get((q, r[inn]))
                if k is None: continue
                acc[(k, q)] += float(r[ip]); yq[(k, int(r[iy]))].add(q)
                if minq is None or q < minq: minq = q
        d = defaultdict(dict)
        for (k, y), qs in yq.items():
            d[k][y] = sum(acc[(k, q)] for q in qs) / len(qs)
        for (k, q), v in acc.items():
            if q == minq: d[k]['open'] = v
        out[seed] = d
    return out


def year_vals(rows, year):
    sel = [r for r in rows if r[1] == year]
    if not sel: return None
    pop = sum(r[2] for r in sel) / len(sel)
    real = sum(r[3] for r in sel)
    popsum = sum(r[2] for r in sel)
    return {'pop': pop, 'pc': (real / popsum) if popsum > 0 else float('nan'), 'core': sel[0][4], 'integ': sel[0][5], 'name': sel[-1][6]}


def measure(data, names, year):
    """国名（開幕の名）ごと・種ごとの {'ratio_pc', 'ratio_pop', 'changed', 'missing', 'why'}。"""
    out = {nm: {} for nm in names}
    for seed, d in data.items():
        by_name = {v['open_name']: k for k, v in d.items() if v['rows'][0][0] == min(x['rows'][0][0] for x in d.values())}
        for nm in names:
            k = by_name.get(nm)
            if k is None:
                out[nm][seed] = {'missing': True, 'why': '開幕に無い'}; continue
            rows = d[k]['rows']; op = rows[0]
            yv = year_vals(rows, year)
            if yv is None:
                out[nm][seed] = {'missing': True, 'why': '%d 年の行が無い' % year}; continue
            why = []
            if yv['core'] != op[4] or yv['integ'] != op[5]: why.append('領域 %s/%s→%s/%s' % (op[4], op[5], yv['core'], yv['integ']))
            if yv['name'] != nm: why.append('変名→' + yv['name'])
            op_pc = op[3] / op[2] if op[2] > 0 else float('nan')
            out[nm][seed] = {'missing': False, 'ratio_pc': yv['pc'] / op_pc if op_pc > 0 else float('nan'), 'ratio_pop': yv['pop'] / op[2] if op[2] > 0 else float('nan'),
                             'changed': bool(why), 'why': ','.join(why)}
    return out


def verdict7(m7, seeds):
    """物差し 七：種ごと（8 国中 MAJORITY 以上が 1 を超える）と種の和（国×種の組の過半）。範囲変化の組は別に数える。"""
    per = {}
    for s in seeds:
        up = sum(1 for nm in m7 if not m7[nm][s]['missing'] and m7[nm][s]['ratio_pc'] > 1)
        miss = sum(1 for nm in m7 if m7[nm][s]['missing'])
        chg = sum(1 for nm in m7 if not m7[nm][s]['missing'] and m7[nm][s]['changed'])
        per[s] = (up, miss, chg, up >= MAJORITY)
    pairs = [(nm, s) for nm in m7 for s in seeds]
    up_all = sum(1 for nm, s in pairs if not m7[nm][s]['missing'] and m7[nm][s]['ratio_pc'] > 1)
    stable = [(nm, s) for nm, s in pairs if not m7[nm][s]['missing'] and not m7[nm][s]['changed']]
    up_stable = sum(1 for nm, s in stable if m7[nm][s]['ratio_pc'] > 1)
    return per, (up_all, len(pairs)), (up_stable, len(stable))


def verdict8(m8, seeds):
    per = {}
    for s in seeds:
        ok = [nm for nm in m8 if not m8[nm][s]['missing'] and m8[nm][s]['ratio_pop'] > 1]
        miss = [nm for nm in m8 if m8[nm][s]['missing']]
        chg = [nm for nm in m8 if not m8[nm][s]['missing'] and m8[nm][s]['changed']]
        per[s] = (len(ok), len(miss), len(chg), len(ok) == len(m8) and not miss)
    return per


def fmt(x): return 'NaN' if x != x else '%.3f' % x


def report(sheet_path, folder, label=''):
    text = open(sheet_path, encoding='utf-8').read()
    data, final = load_keep(folder)
    seeds = sorted(data)
    L = []
    L.append('# 検診の読み手 %s（成績表 %s・keep %s・種 %s）' % (label, os.path.basename(sheet_path), folder, '%d..%d' % (seeds[0], seeds[-1])))
    L.append('## ① 成績表の割合の行の和（100% を超えた行と量・丸めの幅は項目ごと：整数表示 0.5・小数 1 桁表示 0.05）')
    over = 0; loose = []
    for kind, head, n, tot, tol, excl, cnt in sheet_sums(text):
        if not excl:
            loose.append(head.split('：')[0].split(':')[0][:14]); continue
        flag = ''
        if excl and is_over(tot, tol): flag = ' 超過 +%.2f（丸めの幅 %.2f を超える）' % (tot - 100, tol); over += 1
        elif excl and tot > 100: flag = ' 100 超だが丸めの幅の内（+%.2f）' % (tot - 100)
        L.append('  [%s] 項目 %d・和 %.2f%s｜%s' % (kind, n, tot, flag, head[:60]))
    L.append('  重なりを許す型の行（日本語の名の項目＝和が 100 に縛られない・超過に数えない）%d 行：%s' % (len(loose), '・'.join(loose)))
    L.append('  超過の行（丸めの幅を超え・排他の行）：%d 件' % over)
    L.append('## ② 同じ量を 2 か所に書く行どうしの差')
    cross = sheet_cross(text, final, len(seeds))
    bad = 0
    for nm, a, b, d, ok in cross:
        L.append('  %s %s：%s と %s%s' % ('一致' if ok else '不一致', nm, a, b, '' if d is None else '（差 %+d）' % d))
        bad += 0 if ok else 1
    sr = sheet_pop_gross(text)
    m8_all = measure(data, list(sr), YEAR_8) if sr else {}
    L.append('  成績表の〈人口次元の内訳〉の領土込みの倍率と keep（%d 年の人口÷開幕の種の平均）の差（どちらも植民地と併合の州を含む総人口。〈成長倍率の一致〉の行の純の倍率は併合の持ち込みを引いた別の定義＝比べない）：' % YEAR_8)
    if not sr:
        L.append('    領土込みの行が成績表に無い＝比べない（〈成長倍率の一致〉の行の純の倍率は定義が違う量）')
    for nm, r in sr.items():
        vals = [m8_all[nm][s]['ratio_pop'] for s in seeds if not m8_all[nm][s]['missing']]
        mean = sum(vals) / len(vals) if vals else float('nan')
        L.append('    %s：成績表 ×%.2f・keep 平均 %s（%d/%d 種）・差 %s' % (nm, r, fmt(mean), len(vals), len(seeds), fmt(mean - r) if vals else '—'))
    L.append('  不一致 %d 件' % bad)
    m7 = measure(data, POWERS, YEAR_7)
    per7, allp, stp = verdict7(m7, seeds)
    L.append('## ③ 物差し 七：大国 %d 国のうち過半（%d 国以上）で %d 年の 1 人あたりの実質の産出（実質の産出÷人口）が開幕より上（比＝その年÷開幕）' % (len(POWERS), MAJORITY, YEAR_7))
    L.append('  種\t上の国数\t欠\t範囲変化\t過半\t比（' + '・'.join(POWERS) + '）')
    for s in seeds:
        up, miss, chg, ok = per7[s]
        L.append('  %d\t%d\t%d\t%d\t%s\t%s' % (s, up, miss, chg, '満たす' if ok else '満たさない', ' '.join(('欠' if m7[nm][s]['missing'] else fmt(m7[nm][s]['ratio_pc']) + ('*' if m7[nm][s]['changed'] else '')) for nm in POWERS)))
    L.append('  種ごとの過半：%d/%d 種' % (sum(1 for s in seeds if per7[s][3]), len(seeds)))
    L.append('  種の和（国×種の組で上）：全体 %d/%d（過半：%s）・範囲変化と欠を除く %d/%d（過半：%s）' % (allp[0], allp[1], '満たす' if allp[0] * 2 > allp[1] else '満たさない', stp[0], stp[1], '満たす' if stp[0] * 2 > stp[1] else '満たさない'))
    L.append('  国ごとに上の種の数：' + '・'.join('%s %d/%d' % (nm, sum(1 for s in seeds if not m7[nm][s]['missing'] and m7[nm][s]['ratio_pc'] > 1), len(seeds)) for nm in POWERS))
    for nm in POWERS:
        for s in seeds:
            if m7[nm][s]['missing'] or m7[nm][s]['changed']:
                L.append('  範囲変化・欠（別に数える）：%s 種 %d：%s' % (nm, s, m7[nm][s]['why']))
    m8 = measure(data, FOUR, YEAR_8)
    per8 = verdict8(m8, seeds)
    L.append('## ④ 物差し 八：%s の %d 年の人口が開幕より多い（比＝その年÷開幕・4 国全てが 1 を超えるとき満たす）' % ('・'.join(FOUR), YEAR_8))
    L.append('  英の数＝植民地と併合の州を含む総人口（領土込み）の比。本国の州だけの比は下の〈本国の州だけ〉')
    L.append('  種\t上の国数\t欠\t範囲変化\t判定\t比（' + '・'.join(FOUR) + '）')
    for s in seeds:
        up, miss, chg, ok = per8[s]
        L.append('  %d\t%d\t%d\t%d\t%s\t%s' % (s, up, miss, chg, '満たす' if ok else '満たさない', ' '.join(('欠' if m8[nm][s]['missing'] else fmt(m8[nm][s]['ratio_pop']) + ('*' if m8[nm][s]['changed'] else '')) for nm in FOUR)))
    L.append('  満たす種：%d/%d・国ごとに上の種の数：%s' % (sum(1 for s in seeds if per8[s][3]), len(seeds), '・'.join('%s %d/%d' % (nm, sum(1 for s in seeds if not m8[nm][s]['missing'] and m8[nm][s]['ratio_pop'] > 1), len(seeds)) for nm in FOUR)))
    for nm in FOUR:
        for s in seeds:
            if m8[nm][s]['missing'] or m8[nm][s]['changed']:
                L.append('  範囲変化・欠（別に数える）：%s 種 %d：%s' % (nm, s, m8[nm][s]['why']))
    core = load_core_pop(folder)
    if core:
        L.append('  本国の州（region の tier が Core）だけの人口÷開幕（植民地と併合の州を除く＝範囲変化の影響が小さい読み）：')
        ok_core = 0
        for s in seeds:
            cells = []; allup = True
            for nm in FOUR:
                k = next((kk for kk, v in data[s].items() if v['open_name'] == nm), None)
                dd = core.get(s, {}).get(k, {}) if k is not None else {}
                if 'open' in dd and YEAR_8 in dd and dd['open'] > 0:
                    r = dd[YEAR_8] / dd['open']; cells.append(fmt(r)); allup = allup and r > 1
                else:
                    cells.append('欠'); allup = False
            ok_core += 1 if allup else 0
            L.append('  %d\t%s\t%s' % (s, '満たす' if allup else '満たさない', ' '.join(cells)))
        L.append('  本国の州だけで満たす種：%d/%d' % (ok_core, len(seeds)))
    L.append('## 要約：①超過 %d 件・②不一致 %d 件・七 種ごと %d/%d・八 種ごと %d/%d（*＝範囲変化・向きの確認で、バランスの門にしない）' % (
        over, bad, sum(1 for s in seeds if per7[s][3]), len(seeds), sum(1 for s in seeds if per8[s][3]), len(seeds)))
    return '\n'.join(L) + '\n', over, bad


# ---------- 自己点検 ----------
def _synth_keep(tmp, pops, pcs, regions=None, drop=None, gone=()):
    """小さい keep の盤：国×1 種・開幕（四半期 0）と 1913・1914 の行。pops[国]＝(開幕, 1913, 1914)・pcs[国]＝1 人あたりの実質（同じ並び）。
    nation_s の nationIndex は〈その四半期に居る国の中の位置〉（国が消えると詰まる）・pop_s の nationUid は個体の番号（開幕の並びの 100 番台＝位置と別の値）。
    gone＝開幕の後の行が無い国（併合で消えた国）。"""
    cols = list(OPEN_COLS[:2]) + ['nationIndex'] + list(OPEN_COLS[2:]) + ['other']
    nm_list = list(pops)
    path = os.path.join(tmp, 'nation_s1.tsv')
    pop_path = os.path.join(tmp, 'pop_s1.tsv')
    with open(path, 'w', encoding='utf-8', newline='') as fh, open(pop_path, 'w', encoding='utf-8', newline='') as fp:
        fh.write('\t'.join(cols) + '\n')
        fp.write('\t'.join(['scope', 'quarter', 'year', 'nationUid', 'nation', 'popK']) + '\n')
        for (q, y, k) in ((0, 1783, 0), (520, 1913, 1), (524, 1914, 2)):
            alive = [nm for nm in nm_list if not (q > 0 and nm in gone)]
            for pos, nm in enumerate(alive):
                if drop and (nm, y) in drop: continue
                p = pops[nm][k]; pc = pcs[nm][k]
                core = (regions or {}).get((nm, y), '5')
                fh.write('\t'.join([str(q), str(y), str(pos), nm, repr(p), repr(p * pc), core, '0', 'x']) + '\n')
                fp.write('\t'.join(['C', str(q), str(y), str(100 + nm_list.index(nm)), nm, repr(p)]) + '\n')
    return path


def selftest():
    import tempfile, shutil
    res = []
    # T1 割合の行の和
    ok_sheet = '最終政体の分布（全10国×seed）:\n  A   6  (60.0%)\n  B   4  (40.0%)\n'
    over_sheet = '最終政体の分布（全10国×seed）:\n  A   6  (60.0%)\n  B   4  (40.0%)\n  C   1  (10.0%)\n'
    rounding = '法の多様性:\n  参政権    最頻34 %: Aa34 % Bb33 % Cc33 %\n  報道    最頻50 %: Aa50 % Bb51 %\n  土地    最頻50 %: Aa50 % Bb52 %\n'
    s0 = sheet_sums(ok_sheet); s1 = sheet_sums(over_sheet)
    res.append(('T1 和が 100 の分布で超過 0', len(s0) == 1 and not is_over(s0[0][3], s0[0][4]), s0[0][3] if s0 else None))
    res.append(('T1 和が 110 の分布で超過 1', len(s1) == 1 and is_over(s1[0][3], s1[0][4]), s1[0][3] if s1 else None))
    s2 = sheet_sums(rounding)
    res.append(('T1 丸めの幅の内の 101 は超過に数えず、幅を超える 101 は超過', len(s2) == 3 and not is_over(s2[0][3], s2[0][4]) and not is_over(s2[1][3], s2[1][4]) and is_over(s2[2][3], s2[2][4]) and s2[1][3] == 101, [(x[3], x[4]) for x in s2]))
    sp = sheet_sums('最終政体の分布（全10国×seed）:\n  A   6  (60.0%)\n  B   4  ( 40.0%)\n')
    res.append(('T1 括弧の中に空白のある表示（( 4.6%)）も項目に数える', len(sp) == 1 and sp[0][2] == 2 and sp[0][3] == 100.0, [(x[2], x[3]) for x in sp]))
    # T2 重なりを許す行
    ov = '恐慌の原因: 信用過熱先行 99%　不作先行 31%（残りは複合/その他）\n'
    s3 = sheet_sums(ov)
    res.append(('T2 日本語の名の項目の行は重なりを許す行（排他でない）', len(s3) == 1 and s3[0][5] is False and s3[0][3] > 100, [(x[3], x[5]) for x in s3]))
    # T5 照合
    c_ok = sheet_cross('勝者分布:\n  清          3 勝\n最終政体の分布（全6国×seed）:\n  A   4  (66.7%)\n  B   2  (33.3%)\n', 6, 3)
    c_bad = sheet_cross('勝者分布:\n  清          2 勝\n最終政体の分布（全6国×seed）:\n  A   4  (66.7%)\n  B   2  (33.3%)\n', 7, 3)
    res.append(('T5 同じ量が合う盤で不一致 0', all(c[4] for c in c_ok) and len(c_ok) == 3, [c[:3] for c in c_ok]))
    res.append(('T5 食い違う盤（勝ちの和・国数）で不一致が出る', sum(1 for c in c_bad if not c[4]) == 2, [c[:3] for c in c_bad if not c[4]]))
    # T3・T4 keep の盤
    tmp = tempfile.mkdtemp(prefix='checkup_st_')
    try:
        def run(pops, pcs, names, year, **kw):
            for f in glob.glob(os.path.join(tmp, '*.tsv')): os.remove(f)
            _synth_keep(tmp, pops, pcs, **kw)
            d, fin = load_keep(tmp)
            return measure(d, names, year), sorted(d)
        names8 = list(FOUR)
        pops_up = {nm: (100.0, 110.0, 120.0) for nm in names8}; pcs = {nm: (1.0, 1.2, 1.2) for nm in names8}
        m, sd = run(pops_up, pcs, names8, YEAR_8)
        res.append(('T3 人口が増える盤で八は満たす', verdict8(m, sd)[1][3] is True, verdict8(m, sd)[1]))
        pops_dn = dict(pops_up); pops_dn['フランス'] = (100.0, 90.0, 80.0)
        m, sd = run(pops_dn, pcs, names8, YEAR_8)
        res.append(('T3 1 国の人口が減る盤で八は満たさない', verdict8(m, sd)[1][3] is False, verdict8(m, sd)[1]))
        m, sd = run(pops_up, pcs, names8, YEAR_8, drop={('イギリス', 1914)})
        v = verdict8(m, sd)[1]
        res.append(('T3 国の行が欠けた盤は欠に数え、満たしに数えない', v[1] == 1 and v[0] == 3 and v[3] is False, v))
        m, sd = run(pops_up, pcs, names8, YEAR_8, regions={('オーストリア', 1914): '9'})
        v = verdict8(m, sd)[1]
        res.append(('T3 範囲変化の国は範囲変化に数える（比は出す）', v[2] == 1 and m['オーストリア'][1]['changed'], v))
        # 七：8 国のうち 4 国が上・5 国が上
        pops7 = {nm: (100.0, 100.0, 100.0) for nm in POWERS}
        for k, nm in enumerate(POWERS):
            pass
        def pcs7(n_up):
            return {nm: ((1.0, 1.5, 1.5) if k < n_up else (1.0, 0.8, 0.8)) for k, nm in enumerate(POWERS)}
        m, sd = run(pops7, pcs7(4), list(POWERS), YEAR_7)
        p4 = verdict7(m, sd)[0][1]
        m, sd = run(pops7, pcs7(5), list(POWERS), YEAR_7)
        p5 = verdict7(m, sd)[0][1]
        res.append(('T4 8 国中 4 国が上の盤は満たさず、5 国が上の盤は満たす', p4[3] is False and p5[3] is True and p4[0] == 4 and p5[0] == 5, (p4, p5)))
        m, sd = run(pops7, pcs7(5), list(POWERS), YEAR_7, regions={('イギリス', 1913): '9'})
        pr = verdict7(m, sd)
        res.append(('T4 範囲変化の組は〈範囲変化を除く〉の数から外れる', pr[1] == (5, 8) and pr[2] == (4, 7), (pr[1], pr[2])))
        # T6 成績表の人口の比べ先は〈領土込み〉（純の倍率の行ではない）
        sheet6 = ('  人口: 成長倍率の一致 14 %（合格 1.0/7カ国）　フランス×0.84　日本×1.30\n'
                  '    0 %  フランス（実測の人口倍率 平均0.84・領土込み0.90）\n'
                  '    0 %  日本（実測の人口倍率 平均1.30・領土込み1.55）\n')
        tg = sheet_pop_gross(sheet6)
        res.append(('T6 比べ先は領土込みの倍率（純の 0.84・1.30 ではなく 0.90・1.55）', tg == {'フランス': 0.90, '日本': 1.55}, tg))
        res.append(('T6 領土込みの行が無い成績表では比べ先が空（比べをやめる）', sheet_pop_gross('  人口: 成長倍率の一致 14 %　フランス×0.84\n') == {}, None))
        # T7 (2215) 国が 1 つ消える盤：国は nationUid で引く（nationIndex は詰まって別の国を指す）
        pops_g = {nm: (100.0, 110.0, 120.0) for nm in names8}; pops_g['プロイセン'] = (100.0, 90.0, 80.0)
        m, sd = run(pops_g, pcs, names8, YEAR_8, gone=('フランス',))
        res.append(('T7 消えた国は欠・後ろの国は隣の値を読まない（オーストリア 1.2・プロイセン 0.8）',
                    m['フランス'][1]['missing'] and abs(m['オーストリア'][1]['ratio_pop'] - 1.2) < 1e-9 and abs(m['プロイセン'][1]['ratio_pop'] - 0.8) < 1e-9
                    and not m['オーストリア'][1]['changed'],
                    {nm: (m[nm][1].get('ratio_pop'), m[nm][1].get('missing')) for nm in names8}))
        m, sd = run(pops_g, pcs, names8, YEAR_8, gone=('フランス',))
        v = verdict8(m, sd)[1]
        res.append(('T7 消えた国があれば八は満たさない（欠 1・上 2）', v[1] == 1 and v[0] == 2 and v[3] is False, v))
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    bad = [r for r in res if not r[1]]
    for nm, ok, info in res: print('%s %s：%s' % ('緑' if ok else '赤', nm, str(info)[:90]))
    print('selftest %s（%d 件中 赤 %d）' % ('合格' if not bad else '不合格', len(res), len(bad)))
    return 0 if not bad else 1


def main(argv):
    if argv[:1] == ['--selftest']: return selftest()
    if len(argv) < 2:
        print(__doc__); return 2
    txt, over, bad = report(argv[0], argv[1], argv[2] if len(argv) > 2 else '')
    sys.stdout.buffer.write(txt.encode('utf-8'))
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
