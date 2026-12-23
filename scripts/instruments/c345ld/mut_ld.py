"""(2232) c345ld 突然変異の台本。
使い方：python -I -X utf8 mut_ld.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表> [mu0,M1 …]
使い捨ての木の SimCore へ突然変異を 1 つずつ入れ、門の試験だけを回し、赤になった試験の組を予言（事前登録 [5]）と突き合わせる。muold は着手前の木に門の試験のファイルだけを置く。"""
import os, re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]; ONLY = sys.argv[5].split(",") if len(sys.argv) > 5 else None
S, X = 'PriceOfBread.SimCore/', 'PriceOfBread.Tests/'
FI, C0, C3, C7, WO, SI = S + 'Fiscal.cs', S + 'Coefficients.cs', S + 'Coefficients.p03_debt_money.cs', S + 'Coefficients.p07_wiring_prewarm.cs', S + 'World.cs', S + 'Simulation.cs'
NAMES = {'国債の金利_兌換と議会の握りのどの値でも全ビット同じ': 'G1', '国債の金利_基礎と債務の傾きだけの盤は手の数のとおり': 'G2', '国債の金利_完全な兌換の国の水準は割引を消す前と同じ': 'G3',
         '国債の金利_切り下げの上乗せは兌換と議会で割り引かれない': 'G4', '国債の金利_内訳は6本で和が金利に閉じる': 'G5', '国債の金利_開幕の金利とクーポンは基礎金利の係数から取る': 'G6', '国債の金利_本編の始まりのクーポンは置いた残高の式の金利で助走の長さに依らない': 'G8',
         '廃止した名を読む行の数は名簿の許可表のとおり': 'G7走査', '切り下げは払える額に入り同じ月の支払いに使われ払えなかった請求と同じ額を別に取らない': '月次', '国債の金利_信認の喪失は直近の切り下げの速さで止めた国の上乗せは乗り換えとともに薄まる': '薄まる'}
DORM = 'DormantIdentityTests'
ALL = ['G1', 'G2', 'G3', 'G4', 'G5', 'G6', 'G7走査', 'G7名簿', 'G8', '月次', '薄まる']
PRE = 'double bondPre = BondRateUncapped(c, dGdp, fisher, distrust, w.InterestRate);'
COUP = 'GovAvgCouponPerYear = new RatePerYear(Fiscal.BondRateUncapped(Coef, Calendar.ToGdpYear(GovDebt, gdpYear), 0, 0, InterestRate));'
BODY = PRE[len('double bondPre = '):-1]
MUT = [('mu0 対照（字を変えない）', [], []),
       ('M1 兌換の割引を式へ戻す', [(FI, PRE, f'double bondPre = ({BODY}) * (1.0 - 0.4 * w.Convertibility);')], ['G1', 'G2', 'G3', 'G4', 'G5', '月次']),
       ('M2 議会の割引を式へ戻す', [(FI, PRE, f'double bondPre = ({BODY}) * (1.0 - 0.1 * w.ParliamentControl);')], ['G1', 'G2', 'G4', 'G5']),
       ('M3 基礎を 0.04 へ戻す', [(C0, 'BondBaseRatePerYear = new(0.024);', 'BondBaseRatePerYear = new(0.04);')], ['G2', 'G3', 'G5', 'G8']),
       ('M4 債務の傾きを 0.018 へ戻す', [(C0, 'BondRateDebtScale = 0.0108;', 'BondRateDebtScale = 0.018;')], ['G2', 'G3', 'G5', 'G8']),
       ('M5 期待インフレの重みを 0.5 へ戻す', [(C3, 'FisherInflationWeight = 0.3;', 'FisherInflationWeight = 0.5;')], ['G3', 'G5']),
       ('M6 政策金利の重みを 0.02 へ戻す', [(C3, 'PolicyRateBondWeight = 0.012;', 'PolicyRateBondWeight = 0.02;')], ['G3', 'G5', 'G8']),
       ('M7 開幕の値を字の 0.04 へ戻す', [(WO, 'GovBondRatePerYear = GovAvgCouponPerYear = coef.BondBaseRatePerYear;', 'GovBondRatePerYear = GovAvgCouponPerYear = new RatePerYear(0.04);')], ['G6']),
       ('M8 切り下げの不信へ 0.6 を掛ける', [(FI, 'double distrust = c.BondRateDistrustScale * devalSpeed;', 'double distrust = 0.6 * c.BondRateDistrustScale * devalSpeed;')], ['G4', 'G5', '月次', '薄まる']),
       ('M9 内訳から政策金利の行を落とす', [(FI, '            bl.Add("BondRate", "政策金利", c.PolicyRateBondWeight * w.InterestRate);\n', '')], ['G5']),
       ('M10 議会の割引の係数を戻す', [(C7, 'public sealed partial class Coefficients\n{\n', 'public sealed partial class Coefficients\n{\n    public Share BondRateRepresentationDiscount = new(0.1);\n')], ['G7走査', 'G7名簿']),
       ('M11 月次決算が切り下げの額を渡さない', [(FI, 'double devalSpeed = devalued > 0 ?', 'double devalSpeed = devalued > 0 && w.Explain is not null ?')], ['G4', '月次', '薄まる']),
       ('M12 開幕の国債の置きがクーポンを置かない（構築の値から助走を通す＝前半の形）', [(WO, COUP, '')], ['G8']),
       ('M13 開幕のクーポンへその月の市場の金利を写す', [(WO, COUP, 'GovAvgCouponPerYear = GovBondRatePerYear;')], ['G8']),
       ('M14 開幕のクーポンが残高を読まない', [(WO, COUP, COUP.replace('Calendar.ToGdpYear(GovDebt, gdpYear)', 'default'))], ['G8'])]
def rd(p): return open(p, 'rb').read()
def run(tree, art):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode: return None, b.stdout.decode('utf-8', 'replace')[-900:], ''
    flt = '|'.join('FullyQualifiedName~.' + n for n in NAMES) + '|FullyQualifiedName~DormantIdentityTests.' + '削除した'
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', flt, '--logger', 'console;verbosity=normal'], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace'); red = set(); seen = set(); nr = ng = 0
    for l in o.splitlines():
        m = re.match(r'\s*(成功|失敗) PriceOfBread\.Tests\.(\w+?)\.(.+?) \[', l)
        if not m: continue
        k = 'G7名簿' if m[2] == DORM else NAMES[re.sub(r'\(.*$', '', m[3])]
        seen.add(k)
        if m[1] == '失敗': red.add(k); nr += 1
        else: ng += 1
    msgs = [' '.join(x.split()) for x in re.findall(r'エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,3})', o)]
    if seen != set(ALL): return None, f'門の試験が足りない {set(ALL) - seen}\n' + o[-900:], ''
    return red, f'赤 {nr}・緑 {ng}', ' ／ '.join(m[:150] for m in msgs[:2])
order = lambda v: ' '.join(sorted(v, key=ALL.index)) or '無し'
rows = []
def add(name, want, r):
    if r[0] is None: print(name, r[1]); sys.exit(1)
    rows.append((name, order(want), order(r[0]), 'はい' if set(want) == set(r[0]) else 'いいえ', r[1], r[2])); print('\t'.join(rows[-1]), flush=True)
for name, eds, want in MUT:
    if ONLY and name.split()[0] not in ONLY: continue
    keep = {p: rd(T + '/' + p) for p, _, _ in eds}
    try:
        for p, a, b in eds:
            s = rd(T + '/' + p); assert s.count(a.encode()) == 1, (name, p, s.count(a.encode()), a); open(T + '/' + p, 'wb').write(s.replace(a.encode(), b.encode()))
        add(name, want, run(T, ART))
    finally:
        for p, s in keep.items(): open(T + '/' + p, 'wb').write(s)
if not ONLY or 'muold' in ONLY:
    keep = {}
    try:
        for f in ('FiscalTests.cs', 'RetiredNameRosterTests.cs', 'DormantIdentityTests.cs'):
            keep[f] = rd(OLD + '/' + X + f); open(OLD + '/' + X + f, 'wb').write(rd(T + '/' + X + f))
        add('muold 着手前のコミットの木（何もしない実装）', ['G1', 'G2', 'G4', 'G5', 'G6', 'G7走査', 'G7名簿', 'G8'], run(OLD, ART + '_old'))
    finally:
        for f, s in keep.items(): open(OLD + '/' + X + f, 'wb').write(s)
open(OUT, 'wb').write(('突然変異\t予言の赤\t見た赤\t一致\t件数\t赤の文（初めの 2 つ）\n' + '\n'.join('\t'.join(r) for r in rows) + '\n').encode())
