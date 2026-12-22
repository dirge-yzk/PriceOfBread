"""(2198) c338md 突然変異の台本。
使い方：python -I -X utf8 mut_md.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表> [名の頭…＝その突然変異だけ・着手前の木は回さない]
使い捨ての木の SimCore へ突然変異を 1 つずつ入れ、門の試験のクラスを回し、赤になった試験の名と文を表に書く。
μold は着手前の木に、この枝の試験のファイル（TerritoryTests・HungerFlightTests・RecruitVacancyTests）を置いて回す（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]; ONLY = sys.argv[5:]
TE = 'PriceOfBread.SimCore/Territory.cs'; MN = 'PriceOfBread.SimCore/MultiNationSim.cs'
CL = ['TerritoryTests', 'HungerFlightTests', 'RecruitVacancyTests', 'OpportunityUnempOnceTests']
FILT = '|'.join('FullyQualifiedName~PriceOfBread.Tests.%s.' % c for c in CL)
RET = 'return r.ProductivityBonus * wagePull * land * housingFriction;'
AVG = 'double dM = 0, zM = 0; foreach (var pM in r.Pops) if (pM.IsCommoner) { dM += %s * pM.Size; zM += pM.Size; } double uM = zM > 0 ? dM / zM : 0; '
DIS = 'Politics.Discontent(null!, c, pM)'
def back(push): return [(TE, RET, push + 'return r.ProductivityBonus * wagePull * land * Math.Max(0, pushM) * housingFriction;')]
# 呼び手の側だけに掛ける形：州 X の庶民の不満度の平均を式の中で組む
def one(x, c='_coef'): return '(1.0 - %s.Pops.Where(pM => pM.IsCommoner).Sum(pM => Politics.Discontent(null!, %s, pM) * pM.Size) / %s.Pops.Where(pM => pM.IsCommoner).Sum(pM => pM.Size))' % (x, c, x)
MUT = [
    ('mu0 対照（字を変えない）', '無し', []),
    ('M1 不満度の項を戻す', 'MD2 MD4 MD5 MD6', back(AVG % DIS + 'double pushM = 1.0 - uM; ')),
    ('M2 犯罪の項だけ戻す', 'MD2 MD4 MD5 MD6', back('double pushM = 1.0 - 6.0 * r.CrimeRate; ')),
    ('M3 州の闘争度を引く', 'MD2 MD4 MD5 MD6', back(AVG % 'pM.Militancy' + 'double pushM = 1.0 - uM; ')),
    ('M4a 国をまたぐ側の出る州だけに掛ける', 'MD5', [(MN, 'double push = Territory.StayValue(r, _coef);', 'double push = Territory.StayValue(r, _coef) * %s;' % one('r'))]),
    ('M4b 国をまたぐ側の行き先だけに掛ける', 'MD5', [(MN, 'double ov = Territory.MoveValue(r, o);', 'double ov = Territory.MoveValue(r, o) * %s;' % one('r'))]),
    ('M5 残る値打ちから食の充足を外す', 'MD1 T1 T3', [(TE, '=> opportunity * Holding(r, c) * r.FoodFill;', '=> opportunity * Holding(r, c);')]),
    ('M6 住居の摩擦を外す', 'MD1 MD3', [(TE, RET, 'return r.ProductivityBonus * wagePull * land;')]),
    ('M7a 招聘の受け入れだけに掛ける', 'MD6', [(MN, 'vacSum += v; ow += v * o;', 'vacSum += v; ow += v * o * %s;' % one('r'))]),
    ('M7b 招聘の送り出しだけに掛ける', 'MD6', [(MN, 'srcOpp[sIdx] = Territory.Opportunity(bR, _coef);', 'srcOpp[sIdx] = Territory.Opportunity(bR, _coef) * %s;' % one('bR'))]),
    ('M8a 国の中の移住の出る州だけに掛ける', 'MD4', [(TE, 'stay[i] = StayValue(r, opp[i], c);', 'stay[i] = StayValue(r, opp[i], c) * %s;' % one('r', 'c'))]),
    ('M8b 国の中の移住の入る州だけに掛ける', 'MD4', [(TE, 'dv[i] = MoveValue(r, opp[i]);', 'dv[i] = MoveValue(r, opp[i]) * %s;' % one('r', 'c'))]),
]
def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))
def run(tree, art):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode:
        o = b.stdout.decode('utf-8', 'replace'); return 'ビルド失敗', '', '\n'.join(sorted({l[:250] for l in o.splitlines() if 'error' in l})[:3])
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', FILT], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace'); red = {}
    for m in re.finditer(r'失敗 PriceOfBread\.Tests\.(\w+?)Tests\.([^\s\[(]+)[^\n]*\n\s*エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,4})', o):
        k = m[2].split('_')[0]; k = k if k.startswith('MD') else m[1] + '.' + k
        red.setdefault(k, ' '.join(x.strip() for x in m[3].splitlines())[:260])
    tail = [l.strip() for l in o.splitlines() if '合計:' in l]
    return ' '.join(sorted(red)) or '無し', (tail or ['?' + o[-300:]])[-1], '\n'.join(f'{k}：{v}' for k, v in sorted(red.items()))
rows = []
for name, want, edits in MUT:
    if ONLY and name.split()[0] not in ONLY: continue
    orig = {p: rd(T + '/' + p) for p in {e[0] for e in edits}}; s = dict(orig); bad = []
    for p, o, n in edits:
        if orig[p].count(o) != 1: bad.append(o[:40])
        s[p] = s[p].replace(o, n)
    if bad: rows.append((name, want, '置けない：' + '・'.join(bad), '', '')); print(rows[-1]); continue
    try:
        for p in s: wr(T + '/' + p, s[p])
        r = run(T, ART + '/m')
    finally:
        for p in orig: wr(T + '/' + p, orig[p])
    rows.append((name, want) + r); print(name, '｜予言', want, '｜見た', r[0], r[2] if 'ビルド' in r[0] else '', flush=True)
for c in CL[:3] if not ONLY else []: wr(OLD + f'/PriceOfBread.Tests/{c}.cs', rd(T + f'/PriceOfBread.Tests/{c}.cs'))
if not ONLY: rows.append(('muold 着手前のコミット（何もしない実装）', 'MD2 MD4 MD5 MD6') + run(OLD, ART + '/o')); print(rows[-1][:3])
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t件数\n')
    for r in rows: w.write('\t'.join(r[:4]) + '\n')
    w.write('\n赤の文（試験ごとに 1 件）\n')
    for r in rows: w.write('## ' + r[0] + '\n' + r[4] + '\n')
