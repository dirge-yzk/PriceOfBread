# (1459) 名乗りの型の数え：共通（読むだけ）。ソースの写しは git show 7db965c3a の物。
# (1478) 注：過去の台本。下の正規表現（FormationRule・CultureRealms の表）は今の CultureRealms.cs の形に当たらない＝7db965c3a の写しでだけ動く。
import json, re, collections, os
W = os.environ.get('R1459_WORK', 'D:/PoB_work/r1459_work/')
KEEP = os.environ.get('R1459_KEEP', 'D:/PoB_work/keep_1454/base_ins/')
world = json.load(open(W + 'src_world.json', encoding='utf-8-sig'))
REL = {}; CUL = {}
for n in world['nations']:
    for p in n['provinces']:
        REL[p['city']] = p.get('religion', ''); CUL[p['city']] = p.get('culture', '')
for r in json.load(open(W + 'src_places.json', encoding='utf-8-sig')):
    if r['name'] not in REL: REL[r['name']] = r.get('religion') or ''
LM = {r['name']: r['landmass'] for r in json.load(open(W + 'src_landmass.json', encoding='utf-8-sig'))}
CHR = {'カトリック', 'プロテスタント', '正教', 'エチオピア正教'}; ISL = {'イスラム', 'シーア派', 'ザイド派'}
def fam(r):
    if r in CHR: return 'キ'
    if r in ISL: return 'イ'
    if r in ('ヒンドゥー教', 'シク教'): return 'ヒ'
    if r in ('上座部仏教', 'チベット仏教'): return '仏'
    return r
def parse_rules():
    t = open(W + 'src_Formations.cs', encoding='utf-8-sig').read()
    t = t[:t.index('public static void Check')]
    out = []
    for m in re.finditer(r'new FormationRule\("([^"]+)", Tier: (\d+),(.*?)\),\r?\n', t, re.S):
        body = m.group(3); d = {'name': m.group(1), 'tier': int(m.group(2)), 'src': 'Rules'}
        for k in ['BaseNames', 'CultureIs', 'ReligionIs', 'ExcludeBaseNames', 'RequiredAll', 'ReligionAnyOf', 'AnyOfSet', 'AnyOfMin', 'NewCapital', 'CultureOrigin']:
            mm = re.search(k + r': (null|"[^"]*"|\[[^\]]*\]|\d+)', body, re.S)
            v = None
            if mm:
                s = mm.group(1)
                if s == 'null': v = None
                elif s[0] == '[': v = re.findall(r'"([^"]*)"', s)
                elif s[0] == '"': v = s[1:-1]
                else: v = int(s)
            d[k] = v
        d['AnyOfMin'] = d['AnyOfMin'] or 0
        out.append(d)
    ct = open(W + 'src_CultureRealms.cs', encoding='utf-8-sig').read()
    table = re.findall(r'new\("([^"]+)", "([^"]+)", "([^"]+)", "([^"]+)"\)', ct)
    byc = collections.defaultdict(list)
    for n in world['nations']:
        for p in n['provinces']:
            if p.get('culture'): byc[p['culture']].append(p['city'])
    for cu, nm, gn, cap in table:
        c = byc[cu]; n = len(c)
        if n < 2: continue
        base = dict(BaseNames=None, CultureIs=cu, ReligionIs=None, ExcludeBaseNames=None, ReligionAnyOf=None, NewCapital=cap, CultureOrigin=cu, src='CultureRealms')
        out.append(dict(base, name=gn, tier=3, RequiredAll=list(c), AnyOfSet=None, AnyOfMin=0))
        half = n // 2 + 1
        if half < n: out.append(dict(base, name=nm, tier=2, RequiredAll=[], AnyOfSet=list(c), AnyOfMin=half))
    return out
# 都の欄が無い規則の都と、宗教の系統の読み替えは材料（formation_template.md §1）と同じ〈AI の推奨・確認待ち〉
CAPFIX = {'神聖ローマ': 'ウィーン', 'ドイツ': 'ベルリン', '北ドイツ連邦': 'ベルリン', '大英帝国': 'ロンドン'}
RELFIX = {'ローマ': 'キ', '大チベット': '仏', 'バーラト': 'ヒ'}
def newtype(r):
    cap = r['NewCapital'] or CAPFIX[r['name']]
    rng = []
    for x in (r['RequiredAll'] or []) + (r['AnyOfSet'] or []) + [cap]:
        if x not in rng: rng.append(x)
    rel = None
    if r['name'] in RELFIX: rel = RELFIX[r['name']]
    elif r['ReligionAnyOf']: rel = fam(r['ReligionAnyOf'][0])
    elif r['ReligionIs']: rel = fam(r['ReligionIs'])
    return dict(name=r['name'], tier=r['tier'], src=r['src'], cap=cap, rng=rng, n=len(rng), n0=len(r['RequiredAll']) + r['AnyOfMin'], rel=rel)
def label(i, nt):
    return '%02d:%s[%s%d]' % (i, nt['name'], 'R' if nt['src'] == 'Rules' else 'C', nt['tier'])
KS = [0.3, 0.4, 0.5, 0.6, 0.7]
