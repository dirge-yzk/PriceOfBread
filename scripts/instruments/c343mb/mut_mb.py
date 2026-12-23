"""(2222) c343mb 突然変異の台本。
使い方：python -I -X utf8 mut_mb.py <使い捨ての木（この枝）> <着手前のコミットの木> <出力の表> [突然変異の名の頭。例 mu10＝その 1 つだけ・muold は回さない]
使い捨ての木の SimCore へ突然変異を 1 つずつ入れてビルドし、門の試験 MerchantBillTests を回して、赤になった門と文を表に書く。muold は着手前の木に門の試験だけを置く（何もしない実装）。木は最後に元へ戻す。"""
import re, subprocess, sys
T, OLD, OUT = sys.argv[1:4]; ONLY = sys.argv[4] if len(sys.argv) > 4 else None
B, M, C, I = ('PriceOfBread.SimCore/' + x for x in ('BilateralMarket.cs', 'Meritocracy.cs', 'Instruments/InstrumentsCearn.cs', 'Instruments/InstrumentsMerch.cs'))
X = 'PriceOfBread.Tests/MerchantBillTests.cs'
FRAME = 'merchPay.Debt.Value > 0 ? merchBack : double.PositiveInfinity'
LEND = 'if (due > 0 && tr[t].r.MerchantPop is { } mer) Bank.Lend(w0, mer, due);'
CAP = 'NetAsset(capitalist) + seatWorth'
MU = [
    ('mu0 対照（字を変えない）', '無し', []),
    ('mu1 貯金を先に払う形へ戻す', 'G1 G2 G3 G7', [(B, LEND, 'if (tr[t].r.MerchantPop is { } mer && due > Math.Max(0, mer.Savings.Value)) Bank.Lend(w0, mer, due - Math.Max(0, mer.Savings.Value));')]),
    ('mu2 返し残しでも枠を上限なし', 'G2 G3 G6', [(B, FRAME, 'double.PositiveInfinity')]),
    ('mu3 返し残しなら枠 0', 'G2 G3 G6', [(B, FRAME, FRAME.replace('merchBack', '0'))]),
    ('mu4 貸す額を荷の 0.99 倍', 'G1 G2 G3 G4 G6', [(B, LEND, LEND.replace('mer, due)', 'mer, 0.99 * due)'))]),
    ('mu5 個人の資産を貯金だけで読む', 'G5', [(M, 'AssetPerCap(Pop p) => NetAsset(p) /', 'AssetPerCap(Pop p) => p.Savings.Value /')]),
    ('mu6 平均の側だけ貯金の総額で読む', 'G5', [(M, 'Math.Max(0, NetAsset(p))', 'Math.Max(0, p.Savings.Value)')]),
    ('mu7 計器の枠を貯金のままにする', 'G6', [(C, '        a.ImpBudget += frame;\n', '        if (m is not null) frame = m.Debt.Value > 0 ? System.Math.Max(0, m.Savings.Value) : double.PositiveInfinity;\n        a.ImpBudget += frame;\n')]),
    ('mu8 昇りの相手（資本家）だけ貯金で読む', 'G5', [(M, CAP, 'capitalist.Savings.Value + seatWorth')]),
    ('mu9 計器 merch_s の平均を貯金で読む', 'G6', [(I, 'totalSav += System.Math.Max(0, NetOf(p));', 'totalSav += System.Math.Max(0, p.Savings.Value);')]),
    ('mu11 計器 merch_s の末尾の列を貯金で読む（事前登録の後に足した）', 'G6', [(I, 'NetOf(t) / t.Size', 't.Savings.Value / t.Size')]),
    ('mu10 聖職者の貧しさの 0 の守りを外す（事前登録の後に足した）', 'G5', [(M, 'Math.Max(0, AssetPerCap(clergyOut))', 'AssetPerCap(clergyOut)')]),
]
MANY = {'Math.Max(0, NetAsset(p))': 3, CAP: 2}
def run(tree):
    p = subprocess.run(['dotnet', 'test', f'{tree}/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '-p:NuGetAudit=false', '--filter', 'FullyQualifiedName~MerchantBillTests'], capture_output=True, cwd=tree)
    o = p.stdout.decode('utf-8', 'replace') + p.stderr.decode('utf-8', 'replace')
    if 'error CS' in o: raise SystemExit('ビルドの失敗\n' + '\n'.join(sorted(set(l for l in o.splitlines() if 'error CS' in l))[:5]))
    red = {}
    for m in re.finditer(r'失敗 PriceOfBread\.Tests\.MerchantBillTests\.(G\d)_(\S+) \[[^\n]*\n\s*エラー メッセージ:\s*\n\s*([^\n]*)', o): red.setdefault(m[1], []).append(f'{m[2]}：{m[3].strip()}')
    tail = next((l.strip() for l in o.splitlines() if re.search(r'(成功|失敗)!\s+-失敗', l)), '件数の行が無い')
    return red, tail
rd = lambda t, f: open(f'{t}/{f}', 'rb').read()
def wr(t, f, b): open(f'{t}/{f}', 'wb').write(b)
rows, notes = [], []
def note(name, want, red, tail):
    got = ' '.join(sorted(red)) or '無し'
    rows.append(f"{name}\t{want}\t{got}\t{'はい' if got == want else 'いいえ'}\t{tail}"); notes.append('## ' + name); notes.extend(f'{g}｜{x}' for g in sorted(red) for x in red[g]); notes.append('')
    print(rows[-1], flush=True)
for name, want, subs in MU:
    if ONLY and name.split()[0] != ONLY: continue
    keep = {f: rd(T, f) for f, _, _ in subs}
    try:
        for f, a, b in subs:
            s = rd(T, f).decode('utf-8'); assert s.count(a) == MANY.get(a, 1), (name, s.count(a)); wr(T, f, s.replace(a, b).encode('utf-8'))
        note(name, want, *run(T))
    finally:
        for f, b in keep.items(): wr(T, f, b)
if not ONLY: wr(OLD, X, rd(T, X)); note('muold 着手前のコミット（何もしない実装）', 'G1 G2 G3 G5 G6 G7', *run(OLD))
open(OUT, 'w', encoding='utf-8', newline='\n').write('突然変異\t予言の赤\t見た赤\t一致\t件数\n' + '\n'.join(rows) + '\n\n赤の文\n' + '\n'.join(notes))
