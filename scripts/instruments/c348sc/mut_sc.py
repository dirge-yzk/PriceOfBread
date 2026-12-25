"""(2248) c348sc 突然変異の台本（事前登録 [5]）。
使い方：python -I -X utf8 mut_sc.py <出力の表> <着手前のコミットの木> <使い捨ての木>...  [--only 名の頭,名の頭]
使い捨ての木（この枝の写し・同時に回す）の SimCore を 1 か所ずつ壊してビルドし、StateCutFirstFlowTests を回して、赤になった門を予言と照らす。赤の門の集まりが予言と等しい時だけ〈はい〉。
着手前の木（SimCore は着手前のまま）にはこの試験だけを置く＝何もしない実装。木は毎回元へ戻す。"""
import os, re, subprocess, sys, queue, threading
A = sys.argv[1:]; ONLY = None
if '--only' in A: i = A.index('--only'); ONLY = set(A[i + 1].split(',')); del A[i:i + 2]
OUT, OLD, *TREES = A
S = 'PriceOfBread.SimCore/'; M, W, I, B = (S + x for x in ('InternationalMarket.cs', 'World.cs', 'Instruments/Instruments.cs', 'Instruments/InstrumentsBuyShadow.cs'))
TEST = 'PriceOfBread.Tests/StateCutFirstFlowTests.cs'; INIT = '_moTrend = ratio; _prevTradeFlow = CumulativeTradeFlow;'
MU = [
 ('mu0 対照（字を変えない）', [], []),
 ('mu1 受け手が空の枝に stateCut = 0 を戻す', ['G1', 'G8'], [(M, '            wt = null;   // (2248)', '            stateCut = 0; wt = null;   // (2248)')]),
 ('mu2 商人へ代金の全額も渡す', ['G1', 'G2', 'G4'], [(M, 'World.Transfer(from, (w, to, wt), amount - stateCut,', 'World.Transfer(from, (w, to, wt), amount,')]),
 ('mu3 国の取り分を国庫へ渡さない', ['G1', 'G2', 'G4'], [(M, '        if (stateCut > 0)\n', '        if (stateCut < 0)\n')]),
 ('mu4 初回の前の値の書きを消す', ['G5', 'G5b', 'G7'], [(W, INIT, '_moTrend = ratio;')]),
 ('mu5 初回に前の値へ 0 を書く', ['G5', 'G5b', 'G7'], [(W, INIT, '_moTrend = ratio; _prevTradeFlow = default;')]),
 ('mu6 計器の額を代金の全額に戻す', ['G8'], [(M, 'from.Pops is not null, minted, amount - stateCut);', 'from.Pops is not null, minted, amount);')]),
 ('mu7 計器の写しを初回に進めない', ['G7'], [(I, '        BsBiasRead(w, gdp, early);', '        if (!early) BsBiasRead(w, gdp, early);')]),
 ('mu8 計器の写しが初回の呼びも観測に数える（結果の後に足した）', ['G7'], [(B, '        if (early || w.WarmupFrozen) return;', '        if (w.WarmupFrozen) return;')]),
 ('mu9 受け手が空なら代金の全額を国庫へ（反証の後に足した）', ['G3', 'G8'], [(M, '            wt = null;   // (2248)', '            stateCut = amount; wt = null;   // (2248)')]),
 ('mu10 為替が貿易の収支を読まない（反証の後に足した）', ['G5', 'G5b', 'G6', 'G7'], [(W, 'double tradeBal = (CumulativeTradeFlow - _prevTradeFlow).Value;', 'double tradeBal = 0.0 * (CumulativeTradeFlow - _prevTradeFlow).Value;')]),
]
WOLD = ['G1', 'G5', 'G5b', 'G7', 'G8']
rd = lambda t, f: open(f'{t}/{f}', 'rb').read()
def wr(t, f, b): open(f'{t}/{f}', 'wb').write(b)
def run(tree):
    p = subprocess.run(['dotnet', 'test', f'{tree}/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '-p:NuGetAudit=false', '--filter', 'FullyQualifiedName~StateCutFirstFlowTests'], capture_output=True, cwd=tree)
    o = p.stdout.decode('utf-8', 'replace') + p.stderr.decode('utf-8', 'replace'); err = sorted(set(l.strip() for l in o.splitlines() if 'error CS' in l))
    if err: return {'ビルドの失敗': err[0][:200]}, 'ビルドの失敗'
    red = {m[1]: m[2].strip() for m in re.finditer(r'失敗 PriceOfBread\.Tests\.StateCutFirstFlowTests\.(.+?) \[[^\n\]]*\]\s*\n\s*エラー メッセージ:\s*\n\s*([^\n]*(?:\n[^\n]*){0,3})', o)}
    return red, next((l.strip() for l in o.splitlines() if re.search(r'(成功|失敗)!\s+-失敗', l)), '件数の行が無い')
RES = {}
def note(name, want, red, tail):
    got = sorted({k.split('_')[0] for k in red}); ok = got == sorted(want) and '件数の行が無い' not in tail
    RES[name] = (f"{name}\t{' '.join(want) or '無し'}\t{' '.join(got) or '無し'}\t{'はい' if ok else '★いいえ'}\t{len(red)}\t{tail}", red); print(RES[name][0], flush=True)
q = queue.Queue()
for m in MU:
    if not ONLY or m[0].split()[0] in ONLY: q.put(m)
def work(tree):
    while True:
        try: name, want, subs = q.get_nowait()
        except queue.Empty: return
        keep = {f: rd(tree, f) for f, _, _ in subs}
        try:
            for f, a, b in subs:
                s = rd(tree, f).decode('utf-8'); assert s.count(a) == 1, (name, s.count(a)); wr(tree, f, s.replace(a, b).encode('utf-8'))
            note(name, want, *run(tree))
        except AssertionError as e: note(name, want, {'字が合わない': str(e)}, '字が合わない')
        finally:
            for f, b in keep.items(): wr(tree, f, b)
def old():
    try: wr(OLD, TEST, SRC); note('muold 着手前の SimCore（何もしない実装）', WOLD, *run(OLD))
    finally:
        if os.path.exists(f'{OLD}/{TEST}'): os.remove(f'{OLD}/{TEST}')
SRC = rd(TREES[0], TEST)
TH = [threading.Thread(target=work, args=(t,)) for t in TREES] + ([threading.Thread(target=old)] if not ONLY or 'muold' in ONLY else [])
for t in TH: t.start()
for t in TH: t.join()
order = [m[0] for m in MU if m[0] in RES] + [k for k in RES if k.startswith('muold')]
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('突然変異\t予言の赤の門\t見た赤の門\t予言どおりか\t赤の件数\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f"{n}｜{' '.join(x.split())[:240]}\n" for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('\tはい\t' in RES[k][0] for k in order), '/', len(order))
