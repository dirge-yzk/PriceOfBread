# (2318) c362em の突然変異：使い捨ての写し（git archive で出した木）で 1 つずつ字を変え、事前登録 [4] の表が名指した試験のクラスだけを回す
# python -I -X utf8 mut_em.py <使い捨ての写し> <線の木（頭を名乗る用）> <出力> [番号…]
import subprocess, sys, re
T, G, OUT = sys.argv[1:4]; ONLY = sys.argv[4:]; S = T + '/PriceOfBread.SimCore/'
E, B, I, C = 'EmptyPopEstate.cs', 'BilateralMarket.cs', 'InternationalMarket.cs', 'Instruments/InstrumentsCearn.cs'
EM, PS, BB, CT, MB = 'EmptyMerchantImportTests', 'PaySalesMerchantTests', 'BillBlockedColumnsTests', 'CearnTradeColumnsTests', 'MerchantBillTests'
WHO = 'var who = payerOf[t2] = EmptyPopEstate.CargoPayers(r2);\n'; WHO0 = 'var who = payerOf[t2] = merchPay is not null ? [merchPay] : EmptyPopEstate.CargoPayers(r2);\n'
BUD = 'else foreach (var p2 in who) budget[t2] += p2.CargoRoom;'; SPL = 'double x = i == n - 1 ? due : Math.Min(p.CargoRoom, due * (p.Size / rest[i]));'
COMM = ('EmptyPopEstate.AddReceiver(to, wt, rS, merchComm, due);', 'to.Add(merchComm); wt.Add(due);'); SUB = ('EmptyPopEstate.AddReceiver(ms, mw, tr[t].r, merchTar, expReg[t]);', '{ ms.Add(merchTar); mw.Add(expReg[t]); }')
INH = [(E, 'p.BondHoldings = default; p.Debt = default; }', 'p.BondHoldings = default; }'), (E, 'p.Debt += upToD - prevD; prevD = upToD;', '')]; POPPAY = (I, 'if (!merchantEmpty || minted) to.Add', 'if (!merchantEmpty || !clearing || minted) to.Add')
M = [('m0 対照（字を変えない）', '無し', (EM, PS, BB, CT, MB), []),
('m1 空の商人へ貸す', 'A・B・C・D・D2・D3・F・G・J・K・L・T', (EM, CT), [(B, WHO, WHO0)]),
('m2 枠を上限なしに', 'C・D・F2・K・L', (EM,), [(B, BUD, 'else budget[t2] = double.PositiveInfinity;')]),
('m3 枠を今返した額に（返し残した人が居れば）', 'C・D・F2・K・L', (EM,), [(B, BUD, 'else { bool owes = false; foreach (var p2 in who) owes |= p2.Debt.Value > 0; budget[t2] = owes ? merchBack : double.PositiveInfinity; }')]),
('m4 枠を州の貯蓄の和−借りの和に', 'D', (EM,), [(B, BUD, 'else { foreach (var p2 in who) budget[t2] += p2.Savings.Value - p2.Debt.Value; budget[t2] = Math.Max(0, budget[t2]); }')]),
('m5 層の上限を見ず人数の比だけで割る', 'D・D2・D3', (EM,), [(E, SPL, 'double x = i == n - 1 ? due : due * (p.Size / rest[i]);')]),
('m6 〈貯蓄−借り〉の比で割る', 'D3', (EM,), [(E, SPL, 'double rr = 0; for (int j = i; j < n; j++) rr += who[order[j]].CargoRoom; double x = i == n - 1 ? due : due * (p.CargoRoom / rr);')]),
('m7 並べ替えずに割る', 'D2', (EM,), [(E, 'return k != 0 ? k : a - b; });', 'return a - b; });')]),
('m8 相続で借りを移さない', 'E・H', (EM, BB), INH),
('m9 借りだけの州で相続の段を飛ばす', 'E', (EM,), [(E, ' && !(debts > default(MoneyStock))) continue;', ') continue;')]),
('m10 口銭を空の商人へ', 'I', (EM,), [(B, *COMM)]),
('m11 補助を空の商人へ', 'I', (EM,), [(B, *SUB)]),
('m12 関税の分を貸し忘れる', 'J・M', (EM, MB), [(B, 'Bank.Lend(w0, who[k], duty + load);', 'Bank.Lend(w0, who[k], load);')]),
('m13 住民と国庫の代金を動かさない', 'P', (PS,), [POPPAY]),
('m14 何もしない実装（着手前の挙動へ全部戻し、計器だけ残す）', 'A・B・C・D・D2・D3・E・F・F2・G・I・J・K・L・P', (EM, PS), [(B, WHO, WHO0), (B, 'if (merchPay is not null && EmptyPopEstate.Lives(merchPay)) budget[t2]', 'if (merchPay is not null) budget[t2]'), (B, *COMM), (B, *SUB), *INH, POPPAY]),
('m15 計器：借りの重さを貯蓄の全部と比べる', 'K', (EM,), [(C, 'heirDebt > 0.5 * CearnSavings(r)', 'heirDebt > 1.0 * CearnSavings(r)')]),
('m16 計器：枠の使い切りを枠の半分から数える', 'K', (EM,), [(C, 'a.ImpPaidClr >= 0.98 * a.NoMerchFrame', 'a.ImpPaidClr >= 0.5 * a.NoMerchFrame')]),
('m17 計器：枠の使い切りを枠の丸ごとだけ数える', 'K', (EM,), [(C, 'a.ImpPaidClr >= 0.98 * a.NoMerchFrame', 'a.ImpPaidClr >= 1.001 * a.NoMerchFrame')]),
('m18 商人の居ない州の借りを返させない', 'B・D・D2・E・K・L', (EM,), [(B, 'if (p2.Debt.Value > 0) { double back = p2.BillDue;', 'if (p2.Debt.Value > 0 && merchPay is { } mm && EmptyPopEstate.Lives(mm)) { double back = p2.BillDue;')]),
]
def gate(x):
    c, t = x.split('.')[-2:] if x.count('.') else ('', x)
    if c == EM: return t.split('_')[0]
    return {PS: 'P', BB: 'H', CT: 'T', MB: 'M'}.get(c, c)
out = open(OUT, 'w', encoding='utf-8', newline='\n'); det = []
def w(s): out.write(s + '\n'); out.flush(); print(s, flush=True)
w('木 ' + subprocess.run(['git', '-C', G, 'rev-parse', 'HEAD'], capture_output=True).stdout.decode().strip() + '・門の字＝EmptyMerchantImportTests の頭の字、P＝PaySalesMerchantTests、H＝BillBlockedColumnsTests、T＝CearnTradeColumnsTests、M＝MerchantBillTests'); w('突然変異\t予言の門\t見た門\t判定\t赤の数\t赤の試験\t件数の行')
for n, exp, cl, ed in M:
    if ONLY and n.split()[0] not in ONLY: continue
    keep = {f: open(S + f, 'rb').read() for f, *_ in ed}
    try:
        for f, o, r in ed:
            x = open(S + f, 'rb').read().decode('utf-8'); assert x.count(o) == 1, (n, f, o, x.count(o)); open(S + f, 'wb').write(x.replace(o, r).encode('utf-8'))
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--logger', 'console;verbosity=normal', '--filter', '|'.join('FullyQualifiedName~' + c for c in cl)], capture_output=True)
        L = r.stdout.decode('utf-8', 'replace').splitlines()
        red = [re.sub(r' \[[^\]]*\]$', '', l.strip()[len('失敗 '):]) for l in L if re.match(r'\s+失敗 ', l)]
        names = [re.match(r'(?:PriceOfBread\.Tests\.)?([^(]*)', x)[1] for x in red]; seen = sorted({gate(x) for x in names}); want = set() if exp == '無し' else set(exp.split('・'))
        err = [l for l in L if ' error ' in l][:2]; cnt = ' '.join(l.strip() for l in L if re.search(r'^\s*(テストの合計数|成功|失敗|スキップ)\s*:', l))
        ok = 'ビルドか走りの誤り' if err or not cnt else '対照は緑' if not ed and not red else '★対照が赤' if not ed else '★緑' if not red else '赤・予言どおり' if set(seen) == want else '赤・予言の門は全て赤（ほかも赤）' if want <= set(seen) else '赤・★予言の門の一部が緑 ' + '・'.join(sorted(want - set(seen)))
        w(f'{n}\t{exp}\t{"・".join(seen) or "無し"}\t{ok}\t{len(red)}\t{"｜".join(x.split("PriceOfBread.Tests.")[-1] for x in red) or "無し"}{" 誤り " + err[0] if err else ""}\t{cnt}')
        for i, l in enumerate(L):
            if 'エラー メッセージ' in l: det.append(n.split()[0] + ' ' + ' '.join(x.strip() for x in L[i + 1:i + 5])[:240])
    finally:
        for f, b in keep.items(): open(S + f, 'wb').write(b)
w('\n赤の文'); [w(d) for d in det]
