# (1882) c260lu：機能の台帳に 13 列目〈使う側〉を足す。classify.py の出力（uses.tsv）から写す。
# 使い方: python -I -X utf8 mk_col13.py <台帳 md（入力）> <uses.tsv> <台帳 md（出力）>
# 13 列目＝最後の列（直す／消す／残す の右）。値は `区分：file:line → file:line`。
# 区分＝世界・画面・世界（操作）・計器（測る道具）・無し・未判定（錨なし）。
# 印：［4 段で打ち切り］＝先を追わず門の行で止めた物・［名で引いた］＝錨が無く欄の名で引いた物・［手で］＝この台本の手の直し。
import sys, re, csv, collections
src, uses, dst = sys.argv[1:4]
text = open(src, 'rb').read().decode('utf-8')
U = {}
for r in list(csv.reader(open(uses, encoding='utf-8'), delimiter='\t'))[1:]:
    U[r[0]] = r
CAT = {'世界': '世界', '画面': '画面', '計器だけ': '計器（測る道具）', '無し': '無し', '判定できず': '未判定（錨なし）', '錨の名が木に無い': '未判定（錨なし）'}

# 手の直し（台帳の事実に合わせる）。消した＝錨の印のとおり機構ごと消えている行
GONE = ['S19-20', 'S19-22', 'S25-09', 'S25-10', 'S25-33', 'S13-24', 'S09-16', 'S09-17', 'S10-H030d', 'S04-05', 'S04-48',
        'S27-H049', 'S22-H039', 'S11-H015', 'S11-H014c', 'S11-H014j', 'S22-H042', 'S04-50']
GONE_JUDGE = '消した（(1882) c260lu：錨の印のとおり名と機構が木に無い・使う側の読みで直した）'
ANCHOR = {
    'S11-H015': '—（PatentInnovationBonus は消した＝(1840) c249pt・4ac46e01a）;—（PatentLaw は消した＝(1840) c249pt・be95a67a9）',
    'S11-H014c': '—（CatchupAbsorptionBlend は消した＝(1840) c249pt・4ac46e01a）',
    'S11-H014j': '—（WarmupTech は消した＝(1840) c249pt・be95a67a9）;—（StartWarmupTechIterations は消した＝(1840) c249pt・4ac46e01a）',
    'S22-H042': '—（画面の債務の見出し UpdateDebtHeader は消した＝画面の作り直し・6cf129169）',
    'S04-50': '—（ContrabandProductionFactor は消した＝(1849) c252al・06406e77e）',
}
# 一部の錨だけ消えた行：消えた名の部分だけ差し替える（旧の部分文字列→新）
PARTIAL = {
    'S05-H008': [('EconomyStep.cs:1067:construction;EconomyStep.cs:1069:maintBudget', 'EconomyStep.cs:978:construction;—（maintBudget は消した＝(1803) c239sw・c25c7c511）')],
    'S05-H009': [('EconomyStep.cs:1064:railCoalGate', '—（railCoalGate は消した＝(1803) c239sw・c25c7c511）')],
    'S09-01': [('BilateralMarket.cs:893:wedgeHome', '—（wedgeHome は消した＝(1823) c245tb・644bba9f0）')],
}
# 使う側の手の値（classify が誤った所・錨が無い所）
AREA = {
    'S16-44': '世界：Politics.cs:771 → Politics.cs:772［手で・門の行］',
    'S14-H018': '世界：Ideology.cs:140 → Ideology.cs:141［手で・先は追っていない］',
    'S10-H026': '世界：World.cs:872 → World.cs:867 → Simulation.cs:1635［手で・classify は計器と誤読＝流行の発生の抽選が読む］',
    'S22-H007': '世界：Simulation.cs:2324 → Simulation.cs:2334［手で・錨が無いので根拠の欄の行から］',
    'S11-H010b': '無し：World.EliteCore は書く所 1 つと宣言だけ・読み手 0［手で］',
}
JUDGE = {
    'S11-H010b': '働かない（World.EliteCore は書く所 1 つと宣言だけで読み手 0・(1882) c260lu の読み・消すのは次の波の浮いた値の線）',
}
# 画面（Display・App）だけが読む行：本体は読まない＝文書を事実へ
SCREEN_NOTE = {
    'S23-H010': '未確かめ（画面だけが読む＝徴兵の 4 係数は本体の読み手 0・本体は Military.cs の平らな割合だけを読む・(1882) c260lu の読み・消すのは次の波の浮いた値の線）',
}
# S01-H006d は特許と株式会社に割る（株式会社の側を残し、特許の側を S01-H006e の新しい行へ）
SPLIT_NEW = ('S01-H006e', '特許の効き（革新 ×1.5）',
             '—（PatentInnovationBonus は消した＝(1840) c249pt・4ac46e01a）;—（PatentLaw は消した＝(1840) c249pt・be95a67a9）')

def area_of(r, sysn):
    cat = CAT.get(r[3], '未判定（錨なし）')
    if r[3] == '世界' and '画面の操作の口から呼ぶ' in r[7]:
        cat = '世界（操作）'
    path = r[4].strip() or '—'
    mark = ''
    if '打ち切り' in r[7] or '先を追わず' in r[7]: mark = '［4 段で打ち切り］'
    elif '名で引いた' in r[7]: mark = '［名で引いた］'
    if cat in ('無し', '未判定（錨なし）'): path = '—'
    if cat == '未判定（錨なし）' and r[3] == '錨の名が木に無い': mark = '［錨の名が木に無い］'
    if cat == '未判定（錨なし）' and sysn == 'S29': pass
    return f'{cat}：{path}{mark}'

out = []; seen = collections.Counter(); changed = []
lines = text.split('\n')
i = 0
while i < len(lines):
    l = lines[i]
    if l.startswith('| 行 | 系統 |'):
        assert l.count('|') == 13, l[:40]
        out.append(l + ' 使う側 |')
        i += 1
        sep = lines[i]
        assert sep.startswith('|---') or sep.startswith('| ---') or set(sep) <= set('|- :'), sep[:30]
        out.append(sep + '---|')
        i += 1; continue
    if re.match(r'^\| S\d\d-', l):
        cells = [c.strip() for c in l.strip().strip('|').split('|')]
        assert len(cells) == 12, (cells[0], len(cells))
        rid, sysn = cells[0], cells[1]
        if rid in ANCHOR: cells[4] = ANCHOR[rid]; changed.append(rid)
        if rid in PARTIAL:
            for a, b in PARTIAL[rid]:
                assert a in cells[4], (rid, a); cells[4] = cells[4].replace(a, b)
            changed.append(rid)
        if rid in GONE: cells[8] = GONE_JUDGE; changed.append(rid)
        if rid in JUDGE: cells[8] = JUDGE[rid]; changed.append(rid)
        if rid in SCREEN_NOTE: cells[8] = SCREEN_NOTE[rid]; changed.append(rid)
        if rid == 'S01-H006d':
            # (1936) 注：(1931) c272js で株式会社の行・JointStockInvestBonus・1.6 倍は消えた。ここは消える前の台帳の写しを作る一回きりの台本（読み直さない）
            cells[4] = 'EconomyStep.cs:1004:JointStockInvestBonus'
            cells[2] = '制度の効き（株式会社）'
            cells[3] = '株式会社＝工業化の投資×1.6（L652）'
            cells[9] = cells[9] + '。(1882) c260lu：特許の側は S01-H006e の新しい行へ割った（特許は (1840) c249pt で消えた）'
            changed.append(rid)
        if rid in AREA: val = AREA[rid]
        elif rid in GONE: val = '無し：消した（錨の印のとおり）'
        elif rid in U: val = area_of(U[rid], sysn)
        else: val = '未判定（錨なし）：—［この行は読みの表に無い］'
        if sysn == 'S29' and val.startswith(('未判定', '無し')): val = '計器（測る道具）：—［S29＝測る道具の系統・手で］'
        cells.append(val)
        seen[val.split('：')[0]] += 1
        out.append('| ' + ' | '.join(cells) + ' |')
        if rid == 'S01-H006d':
            nid, nfeat, nanc = SPLIT_NEW
            c2 = list(cells)
            c2[0] = nid; c2[2] = nfeat; c2[3] = '特許は発見の表の制度の行の 2 値・革新 ×1.5（L652・L2028）'; c2[4] = nanc
            c2[8] = GONE_JUDGE; c2[9] = '(1882) c260lu：S01-H006d の特許の側を割った行。(1840) c249pt で消えた（台帳 A078）'
            c2[10] = '—'; c2[11] = '—'; c2[12] = '無し：消した（錨の印のとおり）'
            out.append('| ' + ' | '.join(c2) + ' |')
            seen['無し'] += 1
        i += 1; continue
    out.append(l); i += 1
open(dst, 'wb').write('\n'.join(out).encode('utf-8'))
print('行の使う側の区分', dict(seen))
print('手で直した行', len(set(changed)), sorted(set(changed)))
