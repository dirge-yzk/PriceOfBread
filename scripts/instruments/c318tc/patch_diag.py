import sys
root=sys.argv[1]; tag=sys.argv[2]
def rw(p,f):
    b=open(p,'rb').read(); s=b.decode('utf-8'); n=f(s); assert n!=s,p; open(p,'wb').write(n.encode('utf-8'))
def rep(s,a,b):
    assert s.count(a)==1,(a,s.count(a)); return s.replace(a,b)
rw(root+'/PriceOfBread.SimCore/Model.cs',lambda s:rep(s,'    public double NeedMet;','    public double NeedMet;\r\n    public double[]? DiagMet;' if '\r\n' in s else '    public double NeedMet;\n    public double[]? DiagMet;'))
def es(s):
    s=rep(s,'p.NeedMet = 0; p.NeedTotal = 0;','p.NeedMet = 0; p.NeedTotal = 0; if (p.DiagMet != null) System.Array.Clear(p.DiagMet);')
    s=rep(s,'p.NeedMet += met * needW;','p.NeedMet += met * needW; (p.DiagMet ??= new double[256])[gi] += met * needW;')
    return s
rw(root+'/PriceOfBread.SimCore/EconomyStep.cs',es)
def pt(s):
    s=rep(s,"        (double Tax, double Sat, double Mil, double Paid, double MassSav, double[] MilByClass, double[] SizeByClass, double[] DiscByClass) Run(double pollTax, int warmup)",
      "        var diagG = new System.Collections.Generic.Dictionary<(double, int), double[]>();\r\n        (double Tax, double Sat, double Mil, double Paid, double MassSav, double[] MilByClass, double[] SizeByClass, double[] DiscByClass) Run(double pollTax, int warmup)")
    s=rep(s,"                satAvg += sat / System.Math.Max(1e-9, size);",
      "                { var dg = diagG.TryGetValue((pollTax, warmup), out var o) ? o : (diagG[(pollTax, warmup)] = new double[257]); double sz2 = 0; foreach (var p in w.AllPops()) { if (p.Closed || p.IsSoldier) continue; sz2 += p.Size; if (p.DiagMet != null && p.NeedTotal > 1e-9) for (int g = 0; g < 256; g++) dg[g] += p.DiagMet[g] / p.NeedTotal * p.Size; } for (int g = 0; g < 256; g++) dg[g] /= 1; dg[256] += sz2; }\r\n                satAvg += sat / System.Math.Max(1e-9, size);")
    s=rep(s,"        // ★(524) 合流：鎖の中段を",
      "        { var sb = new System.Text.StringBuilder(); foreach (var warm in new[]{20,60,100}) { var L = diagG[(0.0, warm)]; var H = diagG[(0.6, warm)]; for (int g = 0; g < 256; g++) { double l = L[g] / L[256], h = H[g] / H[256]; if (l != 0 || h != 0) sb.Append($\"" + tag + "\\t{warm}\\t{g}\\t{l:G9}\\t{h:G9}\\t{h - l:G9}\\n\"); } } sb.Append($\"" + tag + "\\tTOTAL\\t-\\t-\\t-\\tdSat={dSat:G9} dDisc={dDisc:G9} dMil={dMil:G9} dSav={dSav:G9}\\n\"); System.IO.File.AppendAllText(\"D:/PoB_work/c318tc_work/terms_raw.tsv\", sb.ToString()); }\r\n        // ★(524) 合流：鎖の中段を")
    return s
rw(root+'/PriceOfBread.Tests/PolicyPoliticsTests.cs',pt)
