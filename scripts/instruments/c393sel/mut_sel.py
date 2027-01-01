# (2448) c393sel 突然変異の台本：使い捨ての木（線の木の写し）の中だけを書き換え、名指した試験のクラスを回し、木を戻す。
#   python -I -X utf8 mut_sel.py <使い捨ての木> <出力.tsv> [m01 m02 …]
import os, re, subprocess, sys
T, OUT, ONLY = sys.argv[1], sys.argv[2], set(sys.argv[3:])
assert os.path.basename(T.rstrip('/\\')) == 'c393sel_mut', '使い捨ての木の名でない'
BM = 'PriceOfBread.SimCore/BilateralMarket.cs'; TS = 'PriceOfBread.SimCore/Instruments/InstrumentsTradeskip.cs'; NEW, UN = 'SellerPriceDownTests', 'SellerUnmetPotentialTests'
CUT = 'bool cut = byAhead && X < qY;'
PA, SP = 'PriceAfterClearingTests', 'ClearingScopePriceTests'; TOP = 'unitA = Math.Min(lp, double.IsPositiveInfinity(secondDelA) ? lp : secondDelA);'
NEED = 'double need = M.TargetStock + M.LastDemand * root - made, pay = PayOf(u / Fac, Duty, Fr, PortT, PortS, Fx), sell = SellSide(Ms, u, RpS, Left);'
M = [
 ('m00', '何も変えない対照', NEW, [], ''), ('u00', '何も変えない対照（通らなかった量）', UN, [], ''),
 ('m01', '下げる枝を消す', NEW, [(BM, CUT, 'bool cut = false;')], 'N1_ N5_ N14_'),
 ('m02', 'いつも言い値まで下げる', NEW, [(BM, 'if (fLo > MarketFlow.Ahead.LnTol)', 'if (fLo > 1e9)')], 'N1_'),
 ('m03', '必要を上の端の単価で読む', NEW, [(BM, NEED, NEED.replace('* root', '* DetMath.Pow(RpT / Lp, Eps)'))], 'N1_'),
 ('m04', '売り手の側を上の端の単価で読む', NEW, [(BM, NEED, NEED.replace('SellSide(Ms, u,', 'SellSide(Ms, Lp,'))], 'N1_'),
 ('m05', '売り手 1 人の時だけ', NEW, [(BM, CUT, 'bool cut = byAhead && X < qY && secondDelA >= lp;')], 'N5_'),
 ('m06', '先読みが切ったかの判定を外す', NEW, [(BM, CUT, 'bool cut = aheadOn;')], 'N6_'),
 ('m07', '今の形へ戻す守りを外す', NEW, [(BM, 'return low.Qty >= oldQ ? why : PayStop.Kept;', 'return why;')], 'N7_'),
 ('m08', '言い値で止まった時に行を閉じる', NEW, [(BM, 'if (cut) candN = DropCand(sc, candN, bestPos); else keepBest = true; continue;', 'if (cut && payStop == PayStop.Ask) { tsWhy = Instruments.TsExit.Dealt; break; } if (cut) candN = DropCand(sc, candN, bestPos); else keepBest = true; continue;')], 'N8_'),
 ('m09', '切られた成約の後に売り手を外さない', NEW, [(BM, 'if (cut) candN = DropCand(sc, candN, bestPos); else keepBest = true; continue;', 'if (!cut) keepBest = true; continue;')], 'N10_'),
 ('m10', '払いから関税を落とす', NEW, [(BM, NEED, NEED.replace('Duty, Fr', '0, Fr'))], 'N12_'),
 ('m11', '払いから港の料金を落とす', NEW, [(BM, NEED, NEED.replace('PortT, PortS', '0, 0'))], 'N12_'),
 ('m12', '尽きた時に全員へ開く', NEW, [(BM, 'if (restrict && !rowCut && budget[t] > 1e-12)', 'if (restrict && budget[t] > 1e-12)')], 'N15_'),
 ('m13', '次の売り手を、着値の計算が済んだ者だけから選ぶ', NEW, [(BM, 'if (cut) rowCut = true;', 'if (cut) { rowCut = true; pendN = 0; }')], 'N9_'),
 ('m14', '下げた単価を次の売り手の上の端へ持ち越す', NEW, [(BM, 'unitA = Math.Min(lp, double.IsPositiveInfinity(secondDelA) ? lp : secondDelA);', 'unitA = Math.Min(rowCut ? unitA : lp, double.IsPositiveInfinity(secondDelA) ? lp : secondDelA);')], 'N8_'),
 ('m15', '目標を先月の需要で読む', NEW, [(BM, NEED, NEED.replace('M.TargetStock', 'M.LastDemand'))], 'N14_'),
 ('m16', '計器の今の形の量に下げた後の量を書く', NEW, [(TS, 'OldQ = qty + oldQ,', 'OldQ = qty + newQ,')], 'P1_'),
 ('m17', '計器に助走の月を混ぜる', NEW, [(TS, 'nations.Count > 0 && !nations[0].World.WarmupFrozen && (Wants', 'nations.Count > 0 && (Wants')], 'P2_'),
 ('m18', '閉じた行に残った安い売り手の数えを外す', NEW, [(BM, 'PayAt got = default; if (at >= 0)', 'PayAt got = default; if (at > 999)')], 'P3_'),
 ('m19', '高い目標の比べを外す', NEW, [(TS, 'if (x.Target > 2 * x.Demand) c[18]++;', 'c[18]++;')], 'P4_'),
 ('u1', 'もう立てた量を引かない', UN, [(BM, 'double q = Math.Min(Math.Min(left[ps], (budget[t] + sellBackPay - wantSellPay) / unitP), wantS - wantSellQ);', 'double q = Math.Min(Math.Min(left[ps], (budget[t] + sellBackPay - wantSellPay) / unitP), wantS);')], 'U1_'),
 ('u2', '行の終わりに、海で通った量を引いた残りまで縮める', UN, [(BM, 'int rmN = 0; double wantSellQ = 0,', 'var pk = new List<(int S, double Q, double W, double H)>(); double seaQ0 = 0, stock0 = m.Stock; int rmN = 0; double wantSellQ = 0,'),
   (BM, 'wantSellQ += q; wantSellPay += q * unitP; }', 'wantSellQ += q; wantSellPay += q * unitP; pk.Add((ps, q, q * potW, q * potW * ks.SeaKm(pn, t, rowBase + pn))); }'), (BM, '                    left[bestA] -= qA;\n', '                    left[bestA] -= qA; if (seaA) seaQ0 += qA;\n'),
   (BM, '                if (ts is not null) ts.Exit(tsWhy);\n', '                if (wantSellQ > 0) { double lack = Math.Max(0, wantStock - stock0 - seaQ0); if (wantSellQ > lack) { double cut9 = 1 - lack / wantSellQ; foreach (var (s9, q9, w9, h9) in pk) { seaWant[s9] -= q9 * cut9; seaWantW[s9] -= w9 * cut9; seaWantH[s9] -= h9 * cut9; } } }\n                if (ts is not null) ts.Exit(tsWhy);\n')], 'U2_'),
 ('v00', '何も変えない対照（値段の歩）', PA, [], ''), ('w00', '何も変えない対照（覚えの単価）', SP, [], ''),
 ('v01', '下げる枝を消す（値段の歩）', PA, [(BM, CUT, 'bool cut = false;')], 'G4_ G7_'),
 ('v02', '財のループの真ん中で歩く', PA, [(BM, 'for (int gIdx = 0; gIdx < gc; gIdx++)\n        {', 'for (int gIdx = 0; gIdx < gc; gIdx++)\n        {\n            if (gIdx == gc / 2) PrepNations(nations, i => nations[i].StepGoodsPrices());')], 'G4_'),
 ('w01', '下げる枝を消す（覚えの単価）', SP, [(BM, CUT, 'bool cut = false;')], '覚えだけの行でも'),
 ('w02', '単価の上の端を自州価格の 0.9 倍', SP, [(BM, TOP, TOP.replace('Min(lp,', 'Min(0.9 * lp,').replace('? lp :', '? 0.9 * lp :'))], '覚えだけの行の単価は'),
 ('w03', '単価を最良の着値で取る', SP, [(BM, TOP, 'unitA = bestDelA;')], '覚えだけの行の単価は'),
]
def rd(p): return open(os.path.join(T, p), 'rb').read()
def wr(p, b): open(os.path.join(T, p), 'wb').write(b)
rows = []
for k, name, cls, edits, want in M:
    if ONLY and k not in ONLY: continue
    keep = {p: rd(p) for p, _, _ in edits}
    try:
        for p, o, n in edits:
            b = rd(p); assert b.count(o.encode()) == 1, f'{k}: {p} に {b.count(o.encode())} 件：{o}'
            wr(p, b.replace(o.encode(), n.encode()))
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--nologo', '-v', 'q', '--filter', f'FullyQualifiedName~{cls}', '--logger', 'console;verbosity=normal'], cwd=T, capture_output=True)
        t = (r.stdout + r.stderr).decode('utf-8', 'replace')
    finally:
        for p, b in keep.items(): wr(p, b)
    red = sorted(set(re.findall(r'^\s*(?:失敗|Failed) \S*?' + cls + r'\.(.+?) \[', t, re.M))); ok = len(re.findall(r'^\s*(?:成功|Passed) ', t, re.M)); hit = [w for w in want.split() if any(x.startswith(w) for x in red)]
    if 'error CS' in t or ok + len(red) == 0: v = 'ビルドか走りの失敗'
    elif not edits: v = '緑' if not red else '対照が赤'
    else: v = '赤（予言どおり）' if len(hit) == len(want.split()) else '赤（予言の門の一部だけ）' if red else '緑＝見張れていない'
    rows.append((k, name, cls, want or '-', str(ok), str(len(red)), v, ' ／ '.join(re.sub(r'\(name: "(.+?)".*', r'〔\1〕', x) for x in red) or '-')); print('\t'.join(rows[-1]), flush=True)
    with open(OUT, 'w', encoding='utf-8', newline='\n') as h:
        h.write('番号\t突然変異\t試験のクラス\t赤になるはずの門\t成功\t失敗\t判定\t赤になった試験\n'); h.writelines('\t'.join(x) + '\n' for x in rows)
