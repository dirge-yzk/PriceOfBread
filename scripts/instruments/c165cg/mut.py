# (1502) c165cg 突然変異 μ1〜μ6 の編集（使い捨ての木 D:/PoB_work/wt_c165cg_mut だけを書き換える）。
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from edit_lib import rep
R = 'D:/PoB_work/wt_c165cg_mut/PriceOfBread.SimCore/'
C = R + 'Instruments/InstrumentsClsflow.cs'
m = sys.argv[1]
if m == 'mu1':    # forcedDest の 2 列の札を入れ替える
    rep(C, [("a.Add(fc, ClsForcedFarmer, outK);", "a.Add(fc, ClsForcedXX, outK);"), ("a.Add(fc, ClsForcedWorker, outK);", "a.Add(fc, ClsForcedFarmer, outK);"), ("a.Add(fc, ClsForcedXX, outK);", "a.Add(fc, ClsForcedWorker, outK);")])
elif m == 'mu2':  # riseFrom の商人と職人の札を入れ替える
    rep(C, [("a.Add(tc, ClsRiseFromMerchant, inK);", "a.Add(tc, ClsRiseFromXX, inK);"), ("a.Add(tc, ClsRiseFromArtisan, inK);", "a.Add(tc, ClsRiseFromMerchant, inK);"), ("a.Add(tc, ClsRiseFromXX, inK);", "a.Add(tc, ClsRiseFromArtisan, inK);")])
elif m == 'mu3':  # DemoFamine の口を外す
    rep(R + 'Instruments/InstrumentsPop.cs', [("        ClsFamine(w, p, d);   // (1502) clsflow_s\n", "")])
elif m == 'mu4':  # 徴募の口を外す
    rep(R + 'Military.cs', [("if (insOn) { Instruments.ClsMilEnd(w, a, soldier); Instruments.ClsMilBegin(b, soldier); }", "if (insOn) Instruments.ClsMilBegin(b, soldier);"), ("        if (insOn) Instruments.ClsMilEnd(w, b, soldier);\n", "")])
elif m == 'mu5':  # 中流の転落の段の札（同じ階級↔1 つ下）を入れ替える
    rep(C, [("a.Add(fc, ClsMidPlacedMiddle, outK);", "a.Add(fc, ClsMidPlacedXX, outK);"), ("a.Add(fc, ClsMidPlacedLower, outK);", "a.Add(fc, ClsMidPlacedMiddle, outK);"), ("a.Add(fc, ClsMidPlacedXX, outK);", "a.Add(fc, ClsMidPlacedLower, outK);")])
elif m == 'mu6':  # 配り直しを徴募の列にも足す
    rep(C, [("else if (to.IsSoldier && from.IsSoldier) a.Add(ClsId(from), ClsSoldierRedist, outK);", "else if (to.IsSoldier && from.IsSoldier) { a.Add(ClsId(from), ClsSoldierRedist, outK); a.Add(ClsId(from), ClsDraftIn, outK); }")])
else:
    sys.exit('知らない突然変異 ' + m)
