# (2017) c291wk2 線の頭の読みの 2 本目（使い捨て）：zdfill_act.py の後に当てる。全ての作り手の〈その月の配り率で賄えない分〉を、
# 縛った投入（市場の LastRation が最小の投入）の種類で分ける：allExLabV＝労働（Catalog.IsLaborGood＝労働力・高度労働力・農業労働力・腕の前の反証役の中 1 で直した＝前は LaborId だけで、農業労働力と高度労働力が役務の側に入っていた）・allExSvcV＝労働でない役務・allExMatV＝それ以外の財。
#   python -I -X utf8 zdfill_act2.py <InstrumentsZdFill.cs の道>
import sys
p=sys.argv[1]; b=open(p,'rb').read(); crlf=b'\r\n' in b; s=b.decode('utf-8')
nl='\r\n' if crlf else '\n'
def rep(a,c):
    global s
    a=a.replace('\n',nl); c=c.replace('\n',nl)
    assert s.count(a)==1, a
    s=s.replace(a,c)
rep('\\tallOutV\\tallExFillV";','\\tallOutV\\tallExFillV\\tallExLabV\\tallExSvcV\\tallExMatV";')
rep('public double WkOutV, WkExStkV, WkExFillV, AllOutV, AllExFillV; }','public double WkOutV, WkExStkV, WkExFillV, AllOutV, AllExFillV, AllExLabV, AllExSvcV, AllExMatV; }')
rep('a.WkOutV = a.WkExStkV = a.WkExFillV = a.AllOutV = a.AllExFillV = 0; }\n        return a;','a.WkOutV = a.WkExStkV = a.WkExFillV = a.AllOutV = a.AllExFillV = a.AllExLabV = a.AllExSvcV = a.AllExMatV = 0; }\n        return a;')
rep('if (s.Inputs.Count > 0) a.AllExFillV += s.Output * (1.0 - s.LastInputFill) * pz; }',
    '''if (s.Inputs.Count > 0) { double ex = s.Output * (1.0 - s.LastInputFill) * pz; a.AllExFillV += ex;
                if (ex > 0) { int bg = -1; double br = double.PositiveInfinity; foreach (var ip in s.Inputs) { double rv = r.Markets[ip.GoodId].LastRation.Value; if (rv < br) { br = rv; bg = ip.GoodId; } }
                    if (Catalog.IsLaborGood(bg)) a.AllExLabV += ex; else if (bg >= 0 && Catalog.Goods[bg].Tier == GoodTier.Service) a.AllExSvcV += ex; else a.AllExMatV += ex; } } }''')
rep('+ "\\t" + D(a.AllOutV) + "\\t" + D(a.AllExFillV));','+ "\\t" + D(a.AllOutV) + "\\t" + D(a.AllExFillV) + "\\t" + D(a.AllExLabV) + "\\t" + D(a.AllExSvcV) + "\\t" + D(a.AllExMatV));')
rep('a.AllOutV = a.AllExFillV = 0;''','a.AllOutV = a.AllExFillV = a.AllExLabV = a.AllExSvcV = a.AllExMatV = 0;')
open(p,'wb').write(s.encode())
