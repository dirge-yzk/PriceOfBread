# (2165) 突然変異：python -I -X utf8 mutants.py <M1|M2|M3|M4>  作業木へ 1 つ適用（戻すのは git checkout）
import sys
MAXLINE='        if (atWar && w.Mobilized) conscriptFrac = Math.Max(conscriptFrac, c.MobilizationConscriptFrac.Value);\n        return'
M={
 'M1':('PriceOfBread.SimCore/Military.cs',MAXLINE,MAXLINE.replace('\n        return','\n        if (atWar) conscriptFrac += 0.1 * w.SelfPower!.WarExhaustion;\n        return')),
 'M3':('PriceOfBread.SimCore/Military.cs',MAXLINE,'        return'),
 'M2':('PriceOfBread.App/ViewModels/GameViewModel.Politics.cs','Military.ConscriptFracOf(_player, c, atWar);','Military.ConscriptFracOf(_player, c, atWar) + 0.1 * me.WarExhaustion;'),
 'M4':('PriceOfBread.App/ViewModels/GameViewModel.Politics.cs','$"利払いの歳入比 {Fmt.Share(interestShare)}"','$"債務緊縮の強度　発火の下限 50%"'),
}
p,a,b=M[sys.argv[1]]
s=open(p,'rb').read().decode('utf-8')
if '\r\n' in s: a=a.replace('\n','\r\n'); b=b.replace('\n','\r\n')
assert a in s; open(p,'wb').write(s.replace(a,b,1).encode('utf-8'))
