# (2307) c360mr の突然変異：使い捨ての写し（git archive で出した木）で 1 つずつ字を変え、事前登録の表の試験のクラスだけを回す
# python -I -X utf8 mut_mr.py <使い捨ての写し> <線の木（git show の元）> <着手前のコミット> <出力> [番号…]
import subprocess, sys, re
T, G, BASE, OUT = sys.argv[1:5]; ONLY = sys.argv[5:]; S = T + '/PriceOfBread.SimCore/'
ES, BM, MO, SI, IV, CE = 'EconomyStep.cs', 'BilateralMarket.cs', 'Model.cs', 'Simulation.cs', 'Invariants.cs', 'Instruments/InstrumentsCearn.cs'
ME, PR, SU, EP, SF, MA = 'MerchantReceiptTests', 'ProduceAtClearingTests', 'SubsistenceFirstTests', 'EmptyPopReceiptsTests', 'StateFactoryTests', 'MadeOutputClearingTests'
WT = 'scratch.ActOut[pi] = s.Scale; scratch.ActSum[s.GoodId] += s.Scale;'
M = [('m0 対照（字を変えない）', [ME, PR, SU, EP, SF, MA], '無し', []),
('m1 割合を 0 に固定', [ME, PR, SU, EP], 'G1・G2・G4・G5・G6', [(ES, ': m.MerchantShare.Value);', ': 0.0);')]),
('m2 着いた荷が割合を混ぜない', [ME, PR, EP], 'G1・G4〜G7', [(MO, 'MerchantShare = new Share((MerchantShare.Value * s + q) / Stock);', '')]),
('m3 作った量を混ぜない', [ME, PR, SU], 'G1・G2', [(ES, 'm.MixOutput();', '')]),
('m4 規模の重みを一律 1', [EP], 'G4', [(ES, WT, WT.replace('s.Scale', '1.0'))]),
('m5 重みを置く行を消す', [EP, ME, MA], 'G4・G1', [(ES, WT, '')]),
('m6 商人へ渡した額を売り上げから引かない', [ME, SU, EP], 'G2・G5', [(ES, 'revenue[gi] -= cut;', '')]),
('m7 空の層から人の居る層へ渡す行を消す', [EP], 'G5', [(ES, 'EmptyPopEstate.PassIncome(world, region, absentee, absLand);', '')]),
('m8 造幣の代金を全部作り手へ', [SF], 'G7', [(SI, 'want * m.MerchantShare.Value', '0.0')]),
('m9 清算の荷を混ぜない（旧の 2 行）', [ME], 'G7', [(BM, 'm.ReceiveCargo(qA);', 'm.Stock += qA; m.LastImport += qA;')]),
('m10 準備の金属を混ぜない（旧の 2 行）', [ME], 'G7', [(SI, 'm.ReceiveCargo(sold);', 'm.Stock += sold; m.LastImport += sold;')]),
('m11 計器の列へ積まない', [ME], 'G8', [(CE, '.StockSales += cut;', '.StockSales += 0;')]),
('m12 何もしない実装（売り上げの分け・造幣・荷の着く所を着手前のファイルへ。割合の欄だけ残す）', [ME, PR, SU, EP, SF], 'G1・G2・G4・G5・G7', 'BASE'),
('m13 見張り：割合の範囲を見ない（登録の外で足した）', [ME], '見張り', [(IV, 'if (!(m.MerchantShare.Value >= 0 && m.MerchantShare.Value <= 1))', 'if (m.Stock < -1)')]),
('m14 見張り：商人の量を見ない（登録の外で足した）', [ME], '見張り', [(IV, 'if (mer > m.PrevStock + m.LastImport + 1e-6)', 'if (m.Stock < -1)')]),
('m15 見張り：作り手の量を見ない（登録の外で足した）', [ME], '見張り', [(IV, 'if (m.Stock - mer > m.PrevStock + m.LastProduced - m.LastSold + 1e-6)', 'if (m.Stock < -1)')])]
g = lambda *a: subprocess.run(['git', '-C', G, *a], capture_output=True).stdout
out = open(OUT, 'w', encoding='utf-8', newline='\n'); det = []
def w(s): out.write(s + '\n'); out.flush(); print(s, flush=True)
w('木 ' + g('rev-parse', 'HEAD').decode().strip() + '・着手前 ' + BASE); w('突然変異\t回した試験\t予言の赤\t見た赤\t件数の行')
for n, cl, exp, ed in M:
    if ONLY and n.split()[0] not in ONLY: continue
    fs = [ES, BM, SI] if ed == 'BASE' else [e[0] for e in ed]; keep = {f: open(S + f, 'rb').read() for f in fs}
    try:
        if ed == 'BASE':
            for f in fs: open(S + f, 'wb').write(g('show', f'{BASE}:PriceOfBread.SimCore/{f}'))
        else:
            for f, o, r in ed:
                x = open(S + f, 'rb').read().decode('utf-8'); assert x.count(o) == 1, (n, f, x.count(o)); open(S + f, 'wb').write(x.replace(o, r).encode('utf-8'))
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--logger', 'console;verbosity=normal', '--filter', '|'.join('FullyQualifiedName~' + c for c in cl)], capture_output=True)
        L = r.stdout.decode('utf-8', 'replace').splitlines()
        red = [re.sub(r' \[[^\]]*\]$', '', l.strip()[len('失敗 '):]).split('Tests.', 1)[-1] for l in L if re.match(r'\s+失敗 ', l)]
        err = [l for l in L if ' error ' in l][:2]
        w(f'{n}\t{" ".join(cl)}\t{exp}\t{len(red)}：{"｜".join(red) or "無し"}{" ビルドの誤り " + err[0] if err else ""}\t' + ' '.join(l.strip() for l in L if re.search(r'^(テストの合計数|\s+(合格|失敗|成功|スキップ):)', l)))
        for i, l in enumerate(L):
            if 'エラー メッセージ' in l: det.append(n.split()[0] + ' ' + ' '.join(x.strip() for x in L[i + 1:i + 5])[:260])
    finally:
        for f, b in keep.items(): open(S + f, 'wb').write(b)
w('\n赤の文'); [w(d) for d in det]
