# (2017) c291wk2 線の頭の読み（使い捨て・コミットの木には当てない）：計器 zdfill_s（410c7c7a5 の InstrumentsZdFill.cs）に列を足す写し。
#   python -I -X utf8 zdfill_act.py <InstrumentsZdFill.cs の道>
# 足す列（起きた作り手＝wake の件・その月）：
#   wkA01・wkA1・wkAge1＝前の月の〈需要 0・在庫が正の投入〉の在庫÷投入の量の最小（産出の単位）を、起きた月の実際の産出 s.Output（＝その月の投入の引き出しの元）で割った比の分け（0.1 未満・1 未満・1 以上）
#   wkF1＝起きた月にエンジンが書いたその月の充足 LastInputFill が 1（1e-12 の内）の件
#   wkOutV＝起きた月の産出の値（s.Output×その財の値段）の和・wkExStkV＝max(0, s.Output−在庫の比の分子)×値段の和（在庫で賄えない分）
#   wkExFillV＝s.Output×(1−その月の LastInputFill)×値段の和（その月の配り率で賄えなかった分＝形 (i) の効きの上界の量）
# 足す列（州の全ての作り手・その月）：allOutV＝s.Output×値段の和・allExFillV＝投入を持つ作り手の s.Output×(1−その月の LastInputFill)×値段の和（形 (ii) の一次の効きの量）
# 計器は市場と作り手を自分で選んで読む（エンジンの局所の配列を受け取らない）。値段は州の市場の Price。
import sys
p=sys.argv[1]; b=open(p,'rb').read(); crlf=b'\r\n' in b; s=b.decode('utf-8')
nl='\r\n' if crlf else '\n'
def rep(a,c):
    global s
    a=a.replace('\n',nl); c=c.replace('\n',nl)
    assert s.count(a)==1, a
    s=s.replace(a,c)
rep('fillZeroNow\\twake";','fillZeroNow\\twake\\twkA01\\twkA1\\twkAge1\\twkF1\\twkOutV\\twkExStkV\\twkExFillV\\tallOutV\\tallExFillV";')
rep('public long ZdPos, ZdZero, FillDiff, FillZeroNow, Wake; }','public long ZdPos, ZdZero, FillDiff, FillZeroNow, Wake, WkA01, WkA1, WkAge1, WkF1; public double WkOutV, WkExStkV, WkExFillV, AllOutV, AllExFillV; }')
rep('public bool Cand; }','public bool Cand; public double StockOut; }')
rep('a.FillZeroNow = a.Wake = 0; }\n        return a;','a.FillZeroNow = a.Wake = a.WkA01 = a.WkA1 = a.WkAge1 = a.WkF1 = 0; a.WkOutV = a.WkExStkV = a.WkExFillV = a.AllOutV = a.AllExFillV = 0; }\n        return a;')
rep('''        foreach (var s in r.Producers)
        {
            if (s.Inputs.Count == 0) continue;
''','''        foreach (var s in r.Producers)
        {
            if (s.Output > 0) { double pz = r.Markets[s.GoodId].Price; a.AllOutV += s.Output * pz; if (s.Inputs.Count > 0) a.AllExFillV += s.Output * (1.0 - s.LastInputFill) * pz; }
            if (s.Inputs.Count == 0) continue;
''')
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
                double pz = r.Markets[s.GoodId].Price;
                double rr = pv.StockOut / s.Output;   // 起きた月の実際の引き出し（産出）で割る
                if (rr < 0.1) { a.WkA01++; a.WkA1++; } else if (rr < 1) a.WkA1++; else a.WkAge1++;
                if (s.LastInputFill >= 1.0 - 1e-12) a.WkF1++;
                a.WkOutV += s.Output * pz;
                if (pv.StockOut < s.Output) a.WkExStkV += (s.Output - pv.StockOut) * pz;
                a.WkExFillV += s.Output * (1.0 - s.LastInputFill) * pz;
            }
''')
rep('''            pv.Cand = diff && !(s.Output > 0);
''','''            pv.Cand = diff && !(s.Output > 0);
            pv.StockOut = so;
''')
rep('''I(a.FillDiff) + "\\t" + I(a.FillZeroNow) + "\\t" + I(a.Wake));
            a.Months = 0; a.ZdPos = a.ZdZero = a.FillDiff = a.FillZeroNow = a.Wake = 0;''','''I(a.FillDiff) + "\\t" + I(a.FillZeroNow) + "\\t" + I(a.Wake) + "\\t" + I(a.WkA01) + "\\t" + I(a.WkA1) + "\\t" + I(a.WkAge1) + "\\t" + I(a.WkF1)
                + "\\t" + D(a.WkOutV) + "\\t" + D(a.WkExStkV) + "\\t" + D(a.WkExFillV) + "\\t" + D(a.AllOutV) + "\\t" + D(a.AllExFillV));
            a.Months = 0; a.ZdPos = a.ZdZero = a.FillDiff = a.FillZeroNow = a.Wake = a.WkA01 = a.WkA1 = a.WkAge1 = a.WkF1 = 0; a.WkOutV = a.WkExStkV = a.WkExFillV = a.AllOutV = a.AllExFillV = 0;''')
rep('''        string I(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
''','''        string I(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string D(double v) => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
''')
open(p,'wb').write(s.encode())
