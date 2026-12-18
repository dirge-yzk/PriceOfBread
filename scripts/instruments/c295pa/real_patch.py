import sys
src,dst=sys.argv[1],sys.argv[2]
s=open(src,'rb').read().decode('utf-8')
assert '\r\n' not in s
i0=s.index("            for (int col = 0; col < k; col++)   // 部分ピボットの消去")
i1=s.index("                double vNeed = B[i] / A[i, i];")+len("                double vNeed = B[i] / A[i, i];")
new='''            // (2032) c295pa 連立は〈特異に近い列の個体〉を外して解く：POP の起きている相手が全て組に入ると行の和が 0（取り分の和は 1＝1 人を増やす分は他の減り）＝連立は特異で、
            // 1 人あたりの付加価値 v が 1e15 の桁へ飛び信号が目標と合わない。Δf が 0（ΔS＝0）の行・有限でない行も同じ。部分ピボットの消去で枢軸が対角の最大の PivotTol 倍以下になった列の個体を連立から外し
            // （その v は盤面のまま＝相手の式の右辺へ）、残りを同時に置く（置けた個体は信号が目標と一致する）。外した個体は置かない（そのまま）。
            const double PivotTol = 1e-6;
            double scale = 0.0;
            for (int i = 0; i < k; i++) if (double.IsFinite(A[i, i])) scale = Math.Max(scale, Math.Abs(A[i, i]));
            double Den(Producer p)
            {
                double price = rg.Markets[p.GoodId].Price;
                double mc = EconomyStep.MineralSelfCost(p, rg, c, w) + EconomyStep.InputCostPerUnit(p, rg, rg, c);
                double den = Discovery.Gate(rg, p) * EconomyStep.ProfitFactor(p, price, mc, c) * (price - mc);
                return double.IsFinite(den) ? den : 0.0;
            }
            var live = new List<int>();
            for (int i = 0; i < k; i++)
            {
                bool fin = double.IsFinite(B[i]);
                for (int j = 0; j < k && fin; j++) fin = double.IsFinite(A[i, j]);
                if (fin && Den(S[i].P) > 0.0) live.Add(i);   // 生産性への換算の分母が正でない個体は置けない＝連立から外す
            }
            var vSol = new double[k];
            while (live.Count > 0)
            {
                int n = live.Count;
                var M = new double[n, n]; var R = new double[n];
                for (int r = 0; r < n; r++)
                {
                    R[r] = B[live[r]];
                    for (int cc = 0; cc < k; cc++) if (!live.Contains(cc)) R[r] -= A[live[r], cc] * Val(S[cc].P);   // 外した個体は盤面の v
                    for (int cc = 0; cc < n; cc++) M[r, cc] = A[live[r], live[cc]];
                }
                int bad = -1;
                for (int col = 0; col < n && bad < 0; col++)   // 部分ピボットの消去
                {
                    int piv = col;
                    for (int r = col + 1; r < n; r++) if (Math.Abs(M[r, col]) > Math.Abs(M[piv, col])) piv = r;
                    if (!(Math.Abs(M[piv, col]) > PivotTol * scale)) { bad = col; break; }
                    if (piv != col) { for (int cc = 0; cc < n; cc++) (M[col, cc], M[piv, cc]) = (M[piv, cc], M[col, cc]); (R[col], R[piv]) = (R[piv], R[col]); }
                    for (int r = 0; r < n; r++)
                    {
                        if (r == col) continue;
                        double f = M[r, col] / M[col, col];
                        for (int cc = 0; cc < n; cc++) M[r, cc] -= f * M[col, cc];
                        R[r] -= f * R[col];
                    }
                }
                if (bad >= 0) { live.RemoveAt(bad); continue; }
                for (int r = 0; r < n; r++) vSol[live[r]] = R[r] / M[r, r];
                int before = live.Count;
                live.RemoveAll(i => !(vSol[i] > 0.0 && double.IsFinite(vSol[i])));   // v が正でない解は置けない（NonSeatValue は正の v だけ数える）＝外して解き直す
                if (live.Count == before) break;
            }
            foreach (int i in live)
            {
                var p = S[i].P;
                double vNeed = vSol[i];'''
s=s[:i0]+new+s[i1:]
open(dst,'wb').write(s.encode('utf-8'))
