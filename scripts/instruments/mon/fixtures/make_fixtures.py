"""(651) an_mon.py の自己試験の合成入力。項目ごとに 1 つの極端を仕込んだ小さな TSV（6 種×4 国×668 四半期）を <出力>/ins に書く。
  仕込みと期待は selftest.py の EXPECT／ABSENT が持つ（生成と期待は別の場所に書く＝同語反復にしない）。python make_fixtures.py <出力フォルダ>"""
import os, sys

NATIONS = ['N1', 'N2', 'N3', 'N4']
NQ = 668
SEEDS = [1, 2, 3, 4, 5, 6]

def w(d, name, s, header, rows):
    with open(os.path.join(d, '%s_s%d.tsv' % (name, s)), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\t'.join(header) + '\n')
        for r in rows: f.write('\t'.join(str(x) for x in r) + '\n')

# ---- (660) 第 2 段の表の合成入力。名簿・閾値の見出しは C# と別に書く（同語反復にしない）。
AXES = ['EducationLaw', 'Suffrage', 'WomenRights', 'MonetaryStandard', 'CapitalMobility', 'Censorship', 'LaborUnion', 'ShorterHours', 'ChildLabor', 'CornLaws', 'LandReform', 'SerfEmancipation',
        'SocialSecurity', 'ConscriptionLaw', 'SecretBallot', 'Bureaucracy', 'ImmigrationRestriction', 'SpecialistExitBan', 'StateReligion', 'Antitrust', 'Guild', 'MinimumWage', 'WartimeRationing',
        'MilitaryExport', 'CivilianArms', 'OpiumPossession', 'OpiumExport', 'Nationalization', 'Nationalization#2', 'Nationalization#3', 'Nationalization#4', 'Nationalization#5', 'NationalizationAll',
        'ColonialSuffrage', 'MigrantNativeSuffrage', 'Inheritance']
GATES = ['Guild', 'MinimumWage', 'CivilianArms', 'Inheritance']   # 門つきの行（Open != null）
MONGOOD_HDR = ['nationUid', 'nationIndex', 'nation', 'goodName', 'aliveYears', 'activeYears', 'pxYears', 'shortYears_ge0.5', 'glutYears_ge24', 'noProdYears_floorRel0.01', 'pxHiYears_ge20', 'pxLoYears_le0.05',
            'pxHiB1Years_ge50', 'pxLoB1Years_le0.02', 'maxShortShare', 'maxStockMonths', 'maxPxr', 'minPxr', 'demandFloorQty', 'flowFloorQty']
AI_HDR = ['nationUid', 'nationIndex', 'nation', 'field', 'typeName', 'defaultValue', 'changedQuarters', 'aliveQuarters', 'firstChangeYear', 'lastChangeYear', 'firstValue', 'lastValue']
UID = {'N1': 1, 'N2': 2, 'N3': 3, 'N4': 4}


def law_level(axis, n, q, y):
    """現在段（C# の Get の値そのまま＝向きの変換は読み手の仕事）。"""
    if axis == 'EducationLaw': return 2
    if axis == 'Suffrage': return ((y - 1783) // 20) % 3 if n == 'N2' else 1
    if axis == 'ShorterHours':   # enum WorkHours＝Eight0・Ten1・Twelve2・Unlimited3（増えるほど長時間）。N4 は 1880 に 12 時間・1910 に 10 時間へ短縮
        return 3 if n != 'N4' else (3 if y < 1880 else 2 if y < 1910 else 1)
    if axis == 'ChildLabor': return 1 if (n != 'N4' or y < 1900) else 0   # 合法が 1（N4 は 1900 に禁止＝読み手の向きで段が上がる）
    if axis == 'Inheritance': return ((y - 1783) // 20) % 5 if n == 'N4' else 0   # N4 は 20 年ごとに 0→4 を往復（40 年以上の凍結を作らない）
    return 0


def gen_stage2(d, s, blockade, bad_threshold):
    yr = lambda q: 1783 + q // 4
    gates_open = {'Guild': 1, 'MinimumWage': 1, 'CivilianArms': 0, 'Inheritance': 1}
    H = ['quarter', 'year', 'nationUid', 'nationIndex', 'nation', 'polityCode', 'blockadeRiskShare'] + ['lawGateOpen:' + g for g in GATES] + AXES + [a + 'Target' for a in AXES]
    rows = []
    for n in NATIONS:
        for q in range(NQ):
            y = yr(q)
            pol = 3
            if n == 'N3' and s in (3, 4) and 1900 <= y < 1910: pol = 6
            blk = 0.2 if (blockade and n == 'N3' and s == 2 and q == 300) else 0
            cur = [law_level(a, n, q, y) for a in AXES]
            rows.append([q, y, UID[n], NATIONS.index(n), n, pol, blk] + [gates_open[g] for g in GATES] + cur + cur)
    w(d, 'monlaw', s, H, rows)
    # ---- mongood_s：全ての国×全ての財（年数で数え済み）
    goods = ['パン', '米', '茶', '塩', '紙', 'キニーネ', 'ビール', '干物', '砂糖', '石炭', 'ジャガイモ']
    spec = {   # (国, 財) -> {列: 値}（既定は 167 年とも活き・極端 0）
        ('N1', 'パン'): {'shortYears_ge0.5': 80}, ('N2', 'パン'): {'shortYears_ge0.5': 80}, ('N3', 'パン'): {'shortYears_ge0.5': 80},
        ('N2', '米'): {'shortYears_ge0.5': 12}, ('N1', '米'): {'glutYears_ge24': 60},
        ('N1', '茶'): {'noProdYears_floorRel0.01': 100}, ('N1', '塩'): {'noProdYears_floorRel0.01': 100},
        ('N1', '紙'): {'shortYears_ge0.5': 5},
        # (2436) 第 1 段の生（下の pxgoods の N4）と同じ盤を C# の式で数えた年数：食の財は注文で割る（30/68）・食でない財は需要で割る（50/68）
        ('N4', 'ジャガイモ'): {'aliveYears': 68, 'activeYears': 68, 'pxYears': 68, 'shortYears_ge0.5': 30}, ('N4', '紙'): {'aliveYears': 68, 'activeYears': 68, 'pxYears': 68, 'shortYears_ge0.5': 50},
        ('N1', 'キニーネ'): {'pxHiYears_ge20': 60}, ('N1', 'ビール'): {'pxHiYears_ge20': 100, 'pxHiB1Years_ge50': 100}, ('N1', '干物'): {'pxLoYears_le0.05': 60, 'pxLoB1Years_le0.02': 60},
    }
    if s <= 3: spec[('N2', '砂糖')] = {'glutYears_ge24': 50}
    rows = []
    for n in NATIONS:
        for g in goods:
            r = {'aliveYears': 167, 'activeYears': 167, 'pxYears': 167}
            r.update({k: 0 for k in MONGOOD_HDR[7:14]})
            if (n, g) == ('N3', '塩'): r.update({'aliveYears': 20, 'activeYears': 20, 'pxYears': 20, 'shortYears_ge0.5': 9})   # 9 年（<10）：45% でも慢性にしない
            r.update(spec.get((n, g), {}))
            rows.append([UID[n], NATIONS.index(n), n, g, r['aliveYears'], r['activeYears'], r['pxYears']] + [r[k] for k in MONGOOD_HDR[7:14]] + [0.1, 3.0, 1.0, 0.9, 1.0, 1.0])
    hdr = list(MONGOOD_HDR)
    if bad_threshold: hdr[7] = 'shortYears_ge0.6'
    w(d, 'mongood', s, hdr, rows)
    # ---- monai_s：NationPolicy の欄
    fields = [('IncomeTaxTarget', 'Double', '0.3', None, '0.3'), ('DeadField', 'Double', '0.5', 0, '0.5'), ('RareField', 'Int32', '0', 'rare', '0'), ('OneNationField', 'Int32', '0', 'one', '0'),
              ('MovedAtOpening', 'Double', '0.3', 0, '0.5'), ('ArrayField', 'Double[]', '', 'na', '')]
    rows = []
    for n in NATIONS:
        for f, ty, dv, ch, fv in fields:
            if ch is None: c = 500
            elif ch == 'rare': c = 40 if (s == 1 and n == 'N1') else 0
            elif ch == 'one': c = 10 if n == 'N2' else 0
            elif ch == 'na': c = '比較不能'
            else: c = ch
            changed = isinstance(c, int) and c > 0
            rows.append([UID[n], NATIONS.index(n), n, f, ty, dv, c, 640 if ch != 'na' else 640, 1790 if changed else '', 1940 if changed else '', fv, fv])
    w(d, 'monai', s, AI_HDR, rows)


def gen(root, stage2=False, blockade=True, bad_threshold=False, sub=None):
    d = os.path.join(root, sub or ('ins2' if stage2 else 'ins')); os.makedirs(d, exist_ok=True)
    for s in SEEDS:
        qs = range(NQ)
        yr = lambda q: 1783 + q // 4
        # ---- nation_s
        H = ['quarter', 'year', 'nation', 'populationK', 'nominalGdpPerYear', 'civilWarMonths', 'conscriptionLaw', 'mobilizedFlag', 'coreRegions', 'integratedRegions',
             'ledgerBorrowCumulative', 'ledgerDevalueCumulative', 'sovereignDefaultCumulativeCount', 'monopolyPushHitCount', 'priceLevel']
        rows = []
        for n in NATIONS:
            for q in qs:
                gdp = 1000
                if n == 'N3' and q >= 4 * 30: gdp = 0
                civ = 0
                if n == 'N2' and s == 3 and q == 462: civ = 3
                core = 10
                if n == 'N3' and s == 1 and q >= 491: core = 3
                pl = 1.0
                if n == 'N2' and q >= 468: pl = 5000.0
                if n == 'N3' and s == 1 and q >= 500: pl = 5000.0
                if n == 'N4' and s <= 5 and q >= 300: pl = 5000.0
                mob = 1 if (n == 'N1' and s in (1, 2) and q == 100) else 0
                borrow = q if n == 'N1' else 0
                rows.append((q, yr(q), n, 1000, gdp, civ, 1, mob, core, 0, borrow, 0, 0, 0, pl))
        for q in qs:   # N6＝分母（名目 GDP）が 100 年目から自分の中央値の 1% 未満に痩せる国（denom_guard の対照）
            rows.append((q, yr(q), 'N6', 1000, 1000 if q < 400 else 0.001, 0, 1, 0, 10, 0, 0, 0, 0, 0, 1.0))
        w(d, 'nation', s, H, rows)
        # ---- scalars_s
        H = ['quarter', 'year', 'nation', 'polityCode', 'defeatShock', 'educationLaw', 'suffrage', 'censorship', 'nationalizedMaskCode', 'workHoursLawCode']
        rows = []
        for n in NATIONS:
            for q in qs:
                y = yr(q)
                pol = 3
                if n == 'N3' and s in (3, 4) and 1900 <= y < 1910: pol = 6
                suf = 1
                if n == 'N2': suf = ((y - 1783) // 20) % 3
                de = 0.5 if (n == 'N2' and s == 2 and q == 460) else 0.0
                # (2423) 労働時間の法の番号（8 時間 0・10 時間 1・12 時間 2・無制限 3）：N2 だけ 40 年ごとに 1 つ短くなる（3→2→1→0）。ほかは無制限のまま。読み手は 3−番号 で段にする
                wh = 3 - min(3, max(0, (y - 1783) // 40)) if n == 'N2' else 3
                rows.append((q, y, n, pol, de, 2, suf, 0, 0, wh))
        w(d, 'scalars', s, H, rows)
        w(d, 'labor', s, ['quarter', 'year', 'nation', 'lawCode', 'plainTinyPriceRegionShare', 'farmTinyPriceRegionShare'],
          [(q, yr(q), n, 0, 0.0, 0.9 if n == 'N1' else 0.0) for n in NATIONS for q in qs])
        w(d, 'reform', s, ['quarter', 'year', 'nation', 'legitimacyShare'], [(q, yr(q), n, 0.8) for n in NATIONS for q in qs if q % 4 == 3])
        w(d, 'pclamp', s, ['time', 'nation', 'year', 'kind'], [('q%d' % (10 + i), 'N2', 1790, 'floor') for i in range(20)] + [('q%d' % (10 + i), 'N3', 1790, 'floor') for i in range(5)])
        # ---- class_s
        rows = []
        cls = {'0': '貴族', '1': '農民', '10': '商人', '3': '資本家', '4': '技師'}
        for n in NATIONS:
            for i in range(168):
                q = 4 * i + 3
                if n == 'N4':
                    if i < 5: sz = {'1': 980, '0': 10, '10': 10, '3': 0, '4': 0}
                    elif i < 10: sz = {'1': 700, '0': 100, '10': 0.01, '3': 100, '4': 100}
                    else: sz = {'1': 800, '0': 100, '10': 0.01, '3': 60, '4': 40}
                else: sz = {'1': 980, '0': 10, '10': 10, '3': 0, '4': 0}
                for k, v in sz.items(): rows.append(('q%d' % q, n, yr(q), k, cls[k], v))
        for i in range(20):   # N5＝class_s にだけ居る短命の国（Pa が 8 年＝25% 以上だが 10 年に満たない）
            q = 4 * i + 3
            sz = {'1': 980, '0': 10, '10': 10, '3': 0, '4': 0} if i < 8 else {'1': 700, '0': 100, '10': 100, '3': 100, '4': 0}
            for k, v in sz.items(): rows.append(('q%d' % q, 'N5', yr(q), k, cls[k], v))
        rows.append(('open', 'N1', 1783, '1', '農民', 5)); rows.append(('w3', 'N1', 1783, '1', '農民', 5))
        w(d, 'class', s, ['time', 'nation', 'year', 'classId', 'className', 'sizeK'], rows)
        # ---- stock_s
        H = ['time', 'nation', 'year', 'soldierToPopulationShare', 'atWarFlag', 'treasuryStock', 'govDebtStock']
        rows = []
        for n in NATIONS:
            for i in range(168):
                q = 4 * i + 3
                sh = 0.2 if n in ('N2', 'N3') else 0.0
                war = 1 if n == 'N3' else 0
                tre = 2000 if n == 'N1' else 100
                debt = {'N1': 0, 'N2': 4000, 'N3': 0, 'N4': (0 if i < 100 else 100)}[n]
                rows.append(('q%d' % q, n, yr(q), sh, war, tre, debt))
        for i in range(168): rows.append(('q%d' % (4 * i + 3), 'N6', yr(4 * i + 3), 0.0, 0, 500, 100))
        rows.append(('warm', 'N1', 1783, 0, 0, 0, 999))
        w(d, 'stock', s, H, rows)
        # ---- pxgoods_s
        H = ['time', 'nation', 'year', 'goodName', 'lastProducedQty', 'lastDemandQty', 'lastSoldQty', 'lastShortageQty', 'lastImportQty', 'stockQty', 'priceOverRefTimesLevelMedianRatio']
        rows = []
        def row(i, n, g, prod=100, dem=100, sh=0, imp=0, stk=100, pxr=1.0, sold=0): rows.append(('q%d' % (i * 8 + 1), n, 1790, g, prod, dem, sold, sh, imp, stk, pxr))
        for i in range(68):
            for n in ('N1', 'N2', 'N3'): row(i, n, 'パン', sh=60 if i < 30 else 0)
            row(i, 'N1', '米', stk=5000 if i < 30 else 100)
            row(i, 'N1', '茶', prod=0, stk=0)
            row(i, 'N1', '塩', prod=0, stk=500)
            if i < 40: row(i, 'N1', '紙')
            elif i < 60: row(i, 'N1', '紙', prod=0.5, dem=0.5, sh=0.5)
            else: row(i, 'N1', '紙')
            row(i, 'N1', 'キニーネ', pxr=30.0 if i < 40 else 1.0)
            row(i, 'N1', 'ビール', pxr=60.0 if i < 40 else 1.0)
            row(i, 'N1', '干物', pxr=0.01 if i < 40 else 1.0)
            # (2436) N4：30 点は需要で割っても注文で割っても不足（60÷100）・次の 20 点は需要だと 0.9・注文だと 90÷240＝0.375。紙は食でない対照
            for g in ('ジャガイモ', '紙'):
                if i < 30: row(i, 'N4', g, sold=40, sh=60)
                elif i < 50: row(i, 'N4', g, sold=150, sh=90)
                else: row(i, 'N4', g, sold=100)
        rows.append(('w0', 'N1', 1790, 'パン', 100, 100, 0, 100, 0, 100, 1.0))
        w(d, 'pxgoods', s, H, rows)
        # ---- 発見
        E = [('R1', 'N1', 0), ('R2', 'N1', 100), ('R2', 'N2', 100), ('R2', 'N3', 100), ('R3', 'N3', 120), ('R5', 'N1', 50), ('R6', 'N1', 60), ('R7', 'N1', 70),
             ('R8', 'N2', 80), ('R9', 'N4', 140), ('R10', 'N2', 150)]
        w(d, 'disc', s, ['kind', 'quarter', 'year', 'nation', 'row', 'transmitTerm'], [('E', q, yr(q), n, r, 0) for r, n, q in E] + [('T', 0, 1783, 'N1', 'R4', 0)])
        w(d, 'engineer', s, ['kind', 'quarter', 'year', 'nation', 'row'], [('T', 0, 1783, 'N1', 'R%d' % i) for i in range(1, 11)])
        # ---- 動詞
        w(d, 'aib', s, ['quarter', 'year', 'nation', 'startedByCategory'], [(10, 1790, 'N1', '軽工業:2' + (';重工業:1' if s == 1 else ''))])
        w(d, 'wars', s, ['startYear', 'civilWarFlag', 'sideA', 'sideB'], [(1791, 0, 'N1', 'N2'), (1850, 0, 'N2', 'N3')])
        w(d, 'invade', s, ['year', 'invader', 'target', 'submitted'], [(1791, 'N1', 'X', 1), (1792, 'N1', 'Y', 0)])
        w(d, 'canal', s, ['canalId', 'openedQuarter', 'openedYear'], [('suez', 157 if s in (1, 2) else -1, 1822)])
        w(d, 'epi', s, ['quarter', 'year', 'nation', 'region', 'deadK'], ([(464, 1899, 'N2', 'r', 100)] if s == 4 else [(10, 1785, 'N1', 'r', 0.001)]))
        # ---- ファシズム
        fq = 4 * (1900 + s - 1783)
        w(d, 'idn', s, ['quarter', 'year', 'nation', 'knownFas'], [(q, yr(q), n, 1 if (n == 'N1' and q >= fq) else 0) for n in NATIONS for q in qs])
        w(d, 'ideology', s, ['quarter', 'year', 'nation', 'ideoNationalFascismShare'], [(q, yr(q), n, 0.2 if (n == 'N2' and yr(q) >= 1910) else 0.0) for n in NATIONS for q in qs if q % 4 == 3])
        if stage2: gen_stage2(d, s, blockade, bad_threshold and s == 1)
    return d

if __name__ == '__main__':
    print(gen(sys.argv[1]))
