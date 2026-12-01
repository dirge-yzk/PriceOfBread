# (1506) c166cu 突然変異 μ1〜μ4 の編集（使い捨ての木 D:/PoB_work/wt_c166cu_mut だけを書き換える）。
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from edit_lib import rep
R = 'D:/PoB_work/wt_c166cu_mut/PriceOfBread.SimCore/'
C = R + 'Instruments/InstrumentsClsflow.cs'
A = "if (dU > 0) { a.Add(ClsId(rural), ClsRuralUrbanOut, -dR); a.Add(ClsId(urban), ClsRuralUrbanIn, dU); }"
B = "else { a.Add(ClsId(urban), ClsRuralUrbanOut, -dU); a.Add(ClsId(rural), ClsRuralUrbanIn, dR); }"
m = sys.argv[1]
if m == 'mu1':    # In と Out の札を入れ替える
    rep(C, [(A, A.replace("ClsRuralUrbanOut", "ClsRuralUrbanXX").replace("ClsRuralUrbanIn", "ClsRuralUrbanOut").replace("ClsRuralUrbanXX", "ClsRuralUrbanIn")),
            (B, B.replace("ClsRuralUrbanOut", "ClsRuralUrbanXX").replace("ClsRuralUrbanIn", "ClsRuralUrbanOut").replace("ClsRuralUrbanXX", "ClsRuralUrbanIn"))])
elif m == 'mu2':  # Simulation.cs の ClsUrbEnd の呼びを外す
    rep(R + 'Simulation.cs', [("PopDecision.Run(r, World.Coef, serfFree); if (insPd) Instruments.ClsUrbEnd(World);", "PopDecision.Run(r, World.Coef, serfFree);")])
elif m == 'mu3':  # 負の枝を数えない（出し手が農村の時だけ足す）
    rep(C, [("        " + B + "\n", "")])
elif m == 'mu4':  # ClsUrbEnd の足し込みを空にする（口は呼ばれるが何も足さない）
    rep(C, [("        " + A + "\n", ""), ("        " + B + "\n", "")])
else:
    sys.exit('知らない突然変異 ' + m)
