import sys
p=sys.argv[1]; b=open(p,'rb').read(); crlf=b'\r\n' in b; s=b.decode('utf-8')
nl='\r\n' if crlf else '\n'
def rep(a,c):
    global s
    a=a.replace('\n',nl); c=c.replace('\n',nl)
    assert s.count(a)==1, a
    s=s.replace(a,c)
rep('fillZeroNow\\twake";','fillZeroNow\\twake\\twkNeed0\\twkLt01\\twkLt1\\twkGe1";')
rep('public long ZdPos, ZdZero, FillDiff, FillZeroNow, Wake; }','public long ZdPos, ZdZero, FillDiff, FillZeroNow, Wake, WkNeed0, WkLt01, WkLt1, WkGe1; }')
rep('public bool Cand; }','public bool Cand; public double StockOut; }')
rep('a.FillZeroNow = a.Wake = 0; }\n        return a;','a.FillZeroNow = a.Wake = a.WkNeed0 = a.WkLt01 = a.WkLt1 = a.WkGe1 = 0; }\n        return a;')
rep('''            double oldF = 1.0, newF = 1.0;
''','''            double oldF = 1.0, newF = 1.0, so = double.PositiveInfinity;
''')
rep('''                else { o = 0; n = m.Stock > 1e-12 ? 1.0 : 0; }
''','''                else { o = 0; n = m.Stock > 1e-12 ? 1.0 : 0; if (m.Stock > 1e-12 && inp.QtyPerOutput > 0) so = System.Math.Min(so, m.Stock / inp.QtyPerOutput); }
''')
rep('''            if (pv.Cand && s.Output > 0 && Discovery.Gate(r, s) > 0) a.Wake++;
''','''            if (pv.Cand && s.Output > 0 && Discovery.Gate(r, s) > 0)
            {
                a.Wake++;
                double nd = s.DesiredOutput;   // 起きた月のその作り手の必要（能力×採算・投入の量で割った在庫と同じ単位）
                if (!(nd > 1e-12)) a.WkNeed0++; else { double rr = pv.StockOut / nd; if (rr < 0.1) { a.WkLt01++; a.WkLt1++; } else if (rr < 1) a.WkLt1++; else a.WkGe1++; }
            }
''')
rep('''            pv.Cand = diff && !(s.Output > 0);
''','''            pv.Cand = diff && !(s.Output > 0);
            pv.StockOut = so;
''')
rep('''I(a.FillDiff) + "\\t" + I(a.FillZeroNow) + "\\t" + I(a.Wake));
            a.Months = 0; a.ZdPos = a.ZdZero = a.FillDiff = a.FillZeroNow = a.Wake = 0;''','''I(a.FillDiff) + "\\t" + I(a.FillZeroNow) + "\\t" + I(a.Wake) + "\\t" + I(a.WkNeed0) + "\\t" + I(a.WkLt01) + "\\t" + I(a.WkLt1) + "\\t" + I(a.WkGe1));
            a.Months = 0; a.ZdPos = a.ZdZero = a.FillDiff = a.FillZeroNow = a.Wake = a.WkNeed0 = a.WkLt01 = a.WkLt1 = a.WkGe1 = 0;''')
open(p,'wb').write(s.encode())
