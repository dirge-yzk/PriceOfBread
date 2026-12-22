"""(2204) c339em 突然変異の台本。
使い方：python -I -X utf8 mut_em.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表> [名の頭…＝その突然変異だけ・着手前の木は回さない]
使い捨ての木の SimCore へ突然変異を 1 つずつ入れ、門の試験の 3 クラスを回し、赤になった試験の名と文を表に書く。
mold は着手前の木に、この枝の試験のファイル 3 つを置いて回す（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]; ONLY = sys.argv[5:]
DP = 'PriceOfBread.SimCore/Diplomacy.cs'
CL = ['TensionPoliticsTests', 'EmbargoFromWarTests', 'RetiredNameRosterTests']
FILT = '|'.join('FullyQualifiedName~PriceOfBread.Tests.%s.' % c for c in CL)
GATE = {'緊張の操作は待ちなしで積み': 'E1', '開戦で交易の率は': 'E2', '挑発しても率は動かず': 'E3', '交戦中の毎四半期の交易アクセスは': 'E4', '廃止した名を読む行の数は': 'E5'}
SET = '    private readonly HashSet<long> _alliance = [];'
SETM = SET + ' private readonly HashSet<long> _mutPairs = [];'
COND = 'if (AtWar(fr, p)) lost += p.TradeWeight;'
RT = 'long dk = DirKey(actor, target);'
END = 'long k = Key(war.A, war.B);'
MUT = [
    ('mu0 対照（字を変えない）', '無し', []),
    ('M1 挑発で相手の比重を率から失わせる（終戦で消す＝着手前と同じ動き）', 'E1 E3', [(DP, SET, SETM), (DP, COND, 'if (_mutPairs.Contains(Key(fr, p)) || AtWar(fr, p)) lost += p.TradeWeight;'),
        (DP, '_tensionRamp.GetValueOrDefault(dk) + c.ActionTensionStep;', '_tensionRamp.GetValueOrDefault(dk) + c.ActionTensionStep; _mutPairs.Add(Key(actor, target));'), (DP, END, END + ' _mutPairs.Remove(k);')]),
    ('M2 率の条件から交戦を外す', 'E2 E3 E4', [(DP, COND, '')]),
    ('M3 HasEmbargo の宣言を戻す', 'E5', [(DP, '    public void SeedTension(', '    public bool HasEmbargo(Power a, Power b) => false;\n    public void SeedTension(')]),
    ('M4 開戦で印を付け終戦で消さない（片方向の錠）', 'E3', [(DP, SET, SETM), (DP, COND, 'if (_mutPairs.Contains(Key(fr, p)) || AtWar(fr, p)) lost += p.TradeWeight;'), (DP, '        Wars.Add(war);\n', '        Wars.Add(war); _mutPairs.Add(Key(war.A, war.B));\n')]),
    ('M5 失う割合を自国の比重で数える', 'E2 E3 E4', [(DP, COND, 'if (AtWar(fr, p)) lost += fr.TradeWeight;')]),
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
        k = next((g for a, g in GATE.items() if m[2].startswith(a)), m[1] + '.' + m[2])
        red.setdefault(k, ' '.join(x.strip() for x in m[3].splitlines())[:300])
    tail = [l.strip() for l in o.splitlines() if '合計:' in l]
    return ' '.join(sorted(red)) or '無し', (tail or ['?' + o[-300:]])[-1], '\n'.join(f'{k}：{v}' for k, v in sorted(red.items()))
rows = []
for name, want, edits in MUT:
    if ONLY and name.split()[0] not in ONLY: continue
    orig = {p: rd(T + '/' + p) for p in {e[0] for e in edits}}; s = dict(orig); bad = []
    for p, o, n in edits:
        if '\r\n' in orig[p]: o, n = o.replace('\n', '\r\n'), n.replace('\n', '\r\n')
        if orig[p].count(o) != 1: bad.append(o[:40])
        s[p] = s[p].replace(o, n)
    if bad: rows.append((name, want, '置けない：' + '・'.join(bad), '', '')); print(rows[-1], flush=True); continue
    try:
        for p in s: wr(T + '/' + p, s[p])
        r = run(T, ART + '/m')
    finally:
        for p in orig: wr(T + '/' + p, orig[p])
    rows.append((name, want) + r); print(name, '｜予言', want, '｜見た', r[0], r[2] if 'ビルド' in r[0] else '', flush=True)
if not ONLY:
    for c in CL: wr(OLD + f'/PriceOfBread.Tests/{c}.cs', rd(T + f'/PriceOfBread.Tests/{c}.cs'))
    rows.append(('mold 着手前のコミット（何もしない実装）', 'E1 E3 E5') + run(OLD, ART + '/o')); print(rows[-1][:3], flush=True)
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t件数\n')
    for r in rows: w.write('\t'.join(r[:4]) + '\n')
    w.write('\n赤の文（試験ごとに 1 件）\n')
    for r in rows: w.write('## ' + r[0] + '\n' + r[4] + '\n')
