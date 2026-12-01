import sys; sys.path.insert(0, 'D:/PoB_work/c164cf_work')
from edit_lib import rep
R = 'D:/PoB_work/wt_c164cf_mut/PriceOfBread.SimCore/'
m = sys.argv[1]
if m == 'mu1':
    rep(R + 'Meritocracy.cs', [("Instruments.ClsStage(Instruments.ClsStForced, cls);", "Instruments.ClsStage(Instruments.ClsStFillLower);")])
elif m == 'mu2':
    a = "        if (ins) Instruments.ClsMoveEnd(fromPop, toPop);\n"
    rep(R + 'Meritocracy.cs', [(a, a + a)])
elif m == 'mu3':
    rep(R + 'Instruments/InstrumentsClsflow.cs', [("a.Add(c, ClsBirths, births);", "a.Add((c + 1) % NC, ClsBirths, births);")])
elif m == 'mu4':
    rep(R + 'MultiNationSim.cs', [("        Instruments.ClsMigBegin(sp, dp);", "        //"), ("        Instruments.ClsMigEnd(src, dst, sp, dp);\n", "")])
