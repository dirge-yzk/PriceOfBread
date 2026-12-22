"""(2203) c339sb 突然変異の台本。
使い方：python -I -X utf8 mut_sb.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表> [名の頭…＝その突然変異だけ・着手前の木は回さない]
使い捨ての木の SimCore へ突然変異を 1 つずつ入れ、門の試験のクラスを回し、赤になった試験の名と文を表に書く。
muold は着手前の木に、この枝の試験の 3 クラスを置いて回す（何もしない実装）。試験が呼ぶ口だけを足す：ConstructionAfford(州, 係数)＝旧の関数の中身のまま・AddStateClaim を internal に。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]; ONLY = sys.argv[5:]
WO = 'PriceOfBread.SimCore/World.cs'; SI = 'PriceOfBread.SimCore/Simulation.cs'; SP = 'PriceOfBread.SimCore/SelfPlay.cs'; EC = 'PriceOfBread.SimCore/EconomyStep.cs'
CL = ['BuildAffordPriceLevelTests', 'FactoryTierTests', 'OpeningFiscalAlignTests']
FILT = '|'.join('FullyQualifiedName~PriceOfBread.Tests.%s.' % c for c in CL)
RET = 'return c.FactoryBuildAfford(EconomyStep.BundleCost(r, c), EconomyStep.BundleRef(c));'
CAN = 'if (WarmupFrozen) return (false, "開始前");'
BF = 'if (WarmupFrozen) return false;\n        double payPerDay'
GB = (WO, BF, 'if (WarmupFrozen) return false;\n        if (ConstructionAfford(r, Coef) < 0.15) return false;\n        double payPerDay')
MUT = [
    ('mu0 対照（字を変えない）', '無し', []),
    ('mu1a 着工の門を 2 か所へ戻す', 'T4', [(WO, CAN, CAN + ' if (ConstructionAfford(r0, Coef) < 0.15) return (false, "建材");'), GB]),
    ('mu1b 着工の門を BuildFactory だけへ戻す', 'T4', [GB]),
    ('mu2 請求の工賃を満額へ戻す', 'T5', [(SI, '(pr.ConstructionPayPerDay) * World.ConstructionAfford(r, w.Coef);', '(pr.ConstructionPayPerDay);')]),
    ('mu3 枠の見積りの工賃に採算率を掛ける', 'OpeningFiscalAlign.着工前の月の出費の見積りは着工後の記帳と一致する', [(SP, 'return Calendar.PerDayToPerMonth(payPerDay) + World.', 'return Calendar.PerDayToPerMonth(payPerDay) * World.ConstructionAfford(rg, w.Coef) + World.')]),
    ('mu4 1 本の関数の参照に物価を掛ける', 'T1 T2 T3', [(WO, RET, RET.replace('BundleRef(c))', 'BundleRef(c) * Math.Max(r.PriceLevel, 1e-9))'))]),
    ('mu5 1 本の関数の 0 を 1 へ替える', 'T6', [(WO, RET, 'double aM = c.FactoryBuildAfford(EconomyStep.BundleCost(r, c), EconomyStep.BundleRef(c)); return aM > 0 && aM <= 1 ? aM : 1.0;')]),
    ('mu6 工事の進みが首都の州の値段を読む', 'FactoryTier.工事の進みは建てる州の建材の価格を読む', [(WO, 'double buildAfford = ConstructionAfford(r, Coef);', 'double buildAfford = ConstructionAfford(Regions[0], Coef);')]),
    ('mu7 材料の買いが採算率を読まない（満額で買う）', 'T7', [(EC, 'buildAfford = World.ConstructionAfford(region, coef);', 'buildAfford = 1.0;')]),
    ('mu8 材料の費用の見込みが採算率を読まない', 'T6', [(WO, '/ cpuRef * ConstructionAfford(r, c);', '/ cpuRef;')]),
]
SHIM = [(WO, '    public static double ConstructionAfford(World w, Region? region = null)', '''    public static double ConstructionAfford(Region r, Coefficients c)
    {
        int sg = c.SteelGoodId, mg = c.MachineGoodId, cg = c.CementGoodId, lg = c.LumberGoodId;
        if (sg >= r.Markets.Length || mg >= r.Markets.Length || cg >= r.Markets.Length || lg >= r.Markets.Length) return 1.0;
        double a = c.FactoryBuildAfford(EconomyStep.BundleCost(r, c), EconomyStep.BundleRef(c) * Math.Max(r.PriceLevel, 1e-9));
        return a > 0 && a <= 1 ? a : 1.0;
    }
    public static double ConstructionAfford(World w, Region? region = null)'''), (SI, 'private static void AddStateClaim(', 'internal static void AddStateClaim(')]
def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))
def run(tree, art):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode:
        o = b.stdout.decode('utf-8', 'replace'); return 'ビルド失敗', '', '\n'.join(sorted({l[:250] for l in o.splitlines() if 'error' in l})[:3])
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', FILT], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace'); red = {}
    for m in re.finditer(r'失敗 PriceOfBread\.Tests\.(\w+?)Tests\.([^\s\[(]+)[^\n]*\n\s*エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,4})', o):
        k = m[2].split('_')[0]; k = k if m[1] == 'BuildAffordPriceLevel' else m[1] + '.' + m[2]
        red.setdefault(k, ' '.join(x.strip() for x in m[3].splitlines())[:260])
    tail = [l.strip() for l in o.splitlines() if '合計:' in l]
    return ' '.join(sorted(red)) or '無し', (tail or ['?' + o[-300:]])[-1], '\n'.join(f'{k}：{v}' for k, v in sorted(red.items()))
def put(root, edits):
    orig = {p: rd(root + '/' + p) for p in {e[0] for e in edits}}; s = dict(orig)
    for p, o, n in edits:
        assert s[p].count(o) == 1, (p, s[p].count(o), o[:60]); s[p] = s[p].replace(o, n)
    for p in s: wr(root + '/' + p, s[p])
    return orig
rows = []
for name, want, edits in MUT:
    if ONLY and name.split()[0] not in ONLY: continue
    orig = put(T, edits)
    try: r = run(T, ART + '/m')
    finally:
        for p in orig: wr(T + '/' + p, orig[p])
    rows.append((name, want) + r); print(name, '｜予言', want, '｜見た', r[0], r[2] if 'ビルド' in r[0] else '', flush=True)
if not ONLY:
    for c in CL: wr(OLD + f'/PriceOfBread.Tests/{c}.cs', rd(T + f'/PriceOfBread.Tests/{c}.cs'))
    orig = put(OLD, SHIM)
    try: r = run(OLD, ART + '/o')
    finally:
        for p in orig: wr(OLD + '/' + p, orig[p])
    rows.append(('muold 着手前のコミット（何もしない実装・試験が呼ぶ口だけ足す）', 'T4 T5 T6（T1〜T3 は前提で赤になりうる）') + r); print(rows[-1][:3])
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t件数\n')
    for r in rows: w.write('\t'.join(r[:4]) + '\n')
    w.write('\n赤の文（試験ごとに 1 件）\n')
    for r in rows: w.write('## ' + r[0] + '\n' + r[4] + '\n')
