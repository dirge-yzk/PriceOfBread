"""(2256) c349na/first_na.py の写し（合流が腕の前に直した所：陸の力を q から q−3 までさかのぼって引く＝fm_s は 9 国の外を年 1 回だけ書くため・〈?〉の種の数を 1 行に足した。判定の字・閾値・年・窓は同じ）。
(2253) c349na 新兵器 6 財の〈世界で最初の年と国〉と、この線の止める線 ①②④ を読む（事前登録 [6][7]・腕の前に固定）。
使い方：python -I -X utf8 first_na.py <生のフォルダ> 1,2,…   読む表＝disc_s・region_s（必ず）と fm_s（在れば陸の力。無い時は〈?〉と書き、〈陸の力 0〉は数えない）。
港の有無＝州の表の持ち主×エンジンの IsPort と同じ出どころ（国の州＝world.json の coastal・昇格した植民地＝landmass.json の coastal）。年は disc_s の year の列（四半期の後の年）。"""
import collections, json, os, sys
D, SEEDS = sys.argv[1], sys.argv[2].split(',')
HERE = os.path.dirname(os.path.abspath(__file__))
SEA = ('装甲艦', '弩級戦艦'); ROWS = ('装甲艦', '機関銃', '弩級戦艦', '戦車', '軍用機', '化学兵器')
EARLY = {'装甲艦': 1829, '機関銃': 1854, '弩級戦艦': 1876, '戦車': 1886, '軍用機': 1881, '化学兵器': 1885}   # 実用化の年−30＝この年以前なら止める線 ①
NINE = {'清', 'イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', 'アメリカ', '日本', 'オスマン'}
WIN = 80   # 止める線 ② の窓（四半期）
COAST = {x['name']: x.get('coastal', True) for x in json.load(open(HERE + '/../../../PriceOfBread.SimCore/landmass.json', encoding='utf-8'))}
COAST.update((x['city'], x.get('coastal', False)) for n in json.load(open(HERE + '/../../../PriceOfBread.SimCore/world.json', encoding='utf-8'))['nations'] for x in n.get('provinces') or [])   # Simulation.cs の IsPort = p.Coastal
def table(p):
    with open(p, encoding='utf-8') as f:
        h = {k: i for i, k in enumerate(f.readline().rstrip('\n').split('\t'))}; n = len(h)
        for l in f:
            a = l.rstrip('\n').split('\t')
            if len(a) >= n: yield h, a
opened = collections.Counter(); stop1 = []; stop4 = []; alone = []; zero = []; unk = []; unknown = set()
for s in SEEDS:
    E = collections.defaultdict(list)
    for h, a in table(f'{D}/disc_s{s}.tsv'):
        if a[h['kind']] == 'E' and a[h['row']] in ROWS: E[a[h['row']]].append((int(a[h['quarter']]), int(a[h['year']]), a[h['nation']]))
    port = set(); lastQ = 0
    for h, a in table(f'{D}/region_s{s}.tsv'):
        q = int(a[h['quarter']]); lastQ = max(lastQ, q); r = a[h['region']]
        if r not in COAST: unknown.add(r)
        elif COAST[r]: port.add((q, a[h['nation']]))
    land = {}
    if os.path.exists(f'{D}/fm_s{s}.tsv'):
        for h, a in table(f'{D}/fm_s{s}.tsv'): land[int(a[h['quarter']]), a[h['nation']]] = a[h['landPotentialIndex']]
    out = []
    for r in ROWS:
        if not E[r]: continue
        opened[r] += 1; q0 = min(x[0] for x in E[r]); first = [x for x in E[r] if x[0] == q0]
        if first[0][1] <= EARLY[r]: stop1.append((s, r, first[0][1]))
        for q, y, n in first:
            hp = any((k, n) in port for k in (q, q - 1)); note = '' if hp else '〔港なし〕'
            if r in SEA and not hp: stop4.append((s, r, y, n))
            if r not in SEA:
                L = next((land[q - k, n] for k in range(4) if (q - k, n) in land), '?'); note += f'〔陸の力 {L}〕'
                if r == '機関銃' and L != '?' and float(L) <= 0: zero.append((s, y, n))
                if r == '機関銃' and L == '?': unk.append((s, y, n))
            out.append(f'{r} {y} {n}{note} 開いた国 {len(E[r])}')
        if r == '機関銃' and not any(x[2] in NINE for x in first):
            later = {x[2] for x in E[r] if q0 <= x[0] <= q0 + WIN} - ({first[0][2]} if len(first) == 1 else set())
            if not later: alone.append((s, first[0][1], first[0][2], '' if q0 + WIN <= lastQ else '窓が走りの終わりで切れた'))
    print('種', s, '／'.join(out) or '6 財とも 0'); sys.stdout.flush()
N = len(SEEDS)
print('開いた種の数（' + str(N) + ' 種の内）', '・'.join(f'{r} {opened[r]}' for r in ROWS))
print('止める線①（実用化の年より 30 年以上早い）', '★当たる' if stop1 else '当たらない', stop1)
print('止める線②（機関銃が 9 国の外の 1 国だけで 80 四半期）', '★当たる' if len(alone) * 2 > opened['機関銃'] else '当たらない', len(alone), '/', opened['機関銃'], alone)
print('止める線④（海の兵器の最初の国が港なし）', '★当たる' if stop4 else '当たらない', stop4)
print('記録：機関銃の最初の国が陸の力 0 の種', len({z[0] for z in zero}), zero, '／陸の力が読めない（?）種', len({z[0] for z in unk}), unk, '／海沿いの印の無い州', sorted(unknown))
