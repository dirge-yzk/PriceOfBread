# (2098) c312dr（後半・追記3 で (n3) の受け手の作り手の列 N3R・N3P を足した）使い捨ての木に数えのフック（DrDiag.cs.txt）を同じ行の頭か後ろへ足す（行を足さない＝呼び手の行の鍵を動かさない）。
#   基線の木（3825d9fdc）と線の木（直しの後）の両方に当たる＝模様は直しの前と後で共通の頭だけを使う。
#   呼び方：python -I -X utf8 diag_patch.py <木> <この台本のフォルダ>
import sys, os, shutil
tree, here = sys.argv[1], sys.argv[2]
S = os.path.join(tree, 'PriceOfBread.SimCore')
W, M, I, Sim = (os.path.join(S, f) for f in ('World.cs', 'Model.cs', 'InternationalMarket.cs', 'Simulation.cs'))
R = [
 (W, b'        if (!(amount > 0)) return 0;\n        if ((from.Pops is not null && from.W is null)', b'        DrDiag.N0In(amount); if (!(amount > 0)) return 0;\n        if ((from.Pops is not null && from.W is null)'),
 (W, b'            if (tp.Count == 0 || !(tw > ', b'            DrDiag.N1(routeFile, routeLine, to.Weights is null, tw, amount); if (tp.Count == 0 || !(tw > '),
 (W, b'        return moved;\n    }\n\n    /// <summary>\n    /// \xe3\x80\x94\xe5\xb1\xa5\xe6\xad\xb4 World.cs#97', b'        DrDiag.N0Out(amount, moved); return moved;\n    }\n\n    /// <summary>\n    /// \xe3\x80\x94\xe5\xb1\xa5\xe6\xad\xb4 World.cs#97'),
 (M, b'            if (!(take > 0)', b'            DrDiag.N2(take, held); if (!(take > 0)'),
 (I, b'        if (totalOut > ', b'        DrDiag.N3(r is null, totalOut, amount); DrDiag.N3R(r, goodId, totalOut); if (totalOut > '),
 (I, b'                if (!merchantEmpty || !clearing || minted) to.Add(r.Pops[r.MerchantPopIndex]);', b'                if (!merchantEmpty || !clearing || minted) to.Add(r.Pops[r.MerchantPopIndex]); if (!clearing) DrDiag.MerchPath = true;'),
 (I, b'        if (Instruments.On && from.W is null && from.Pops is null && amount - moved > 1e-9) PayDiag.CountUnmoved(w, minted, amount - moved);', b'        DrDiag.MerchPath = false; DrDiag.N5(from.Pops is not null, routeFile, routeLine, amount, moved); if (Instruments.On && from.W is null && from.Pops is null && amount - moved > 1e-9) PayDiag.CountUnmoved(w, minted, amount - moved);'),
 (I, b'        PaySales(buyer is null ? (w, null) : (w, [buyer]), r, g, pay, w, cat, routeFile: routeFile, routeLine: routeLine);', b'        DrDiag.InProc = true; PaySales(buyer is null ? (w, null) : (w, [buyer]), r, g, pay, w, cat, routeFile: routeFile, routeLine: routeLine); DrDiag.InProc = false;'),
 (I, b'                    if (wages >= 0) { pr.LastRevenue += amt; pr.LastCost += wages; }', b'                    if (wages >= 0) { pr.LastRevenue += amt; pr.LastCost += wages; } DrDiag.N3P(pr, amt, revBefore, costBefore);'),
 (Sim, b'            double impShare = totOut > ', b'            DrDiag.N7(totOut, qty * price); double impShare = totOut > '),
]
for p, a, b in R:
    s = open(p, 'rb').read()
    if s.count(a) != 1: sys.exit(f'当たりが 1 つでない {p} {a[:60]!r} {s.count(a)}')
    open(p, 'wb').write(s.replace(a, b)); print('ok', os.path.basename(p), a[:50])
shutil.copyfile(os.path.join(here, 'DrDiag.cs.txt'), os.path.join(S, 'DrDiag.cs'))
shutil.copyfile(os.path.join(here, 'DrDiagProbeTests.cs.txt'), os.path.join(tree, 'PriceOfBread.Tests', 'DrDiagProbeTests.cs'))
print('ok copy')
