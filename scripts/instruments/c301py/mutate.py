# 使い捨ての木 D:/PoB_work/wt_c301py_mut で 1 本ずつ突然変異を入れ、対象の試験を回す（出力はファイル）。使い方：python -I -X utf8 mutate.py <名> 
import sys,subprocess
T='D:/PoB_work/wt_c301py_mut/'
F='PriceOfBread.SimCore/Instruments/InstrumentsPopYear.cs'
M={
 'mu1':(F,'if (p.FoodFill < 1.0)','if (p.FoodFill <= 1.0)'),
 'mu2':(F,'if (w.Quarter != 1) continue;','if (w.Quarter != 2) continue;'),
 'mu3':(F,'PopYearMoves.GetValue(src, _ => new double[4])[cross ? 1 : 3] += k;','PopYearMoves.GetValue(src, _ => new double[4])[cross ? 1 : 3] += 0;'),
}
n=sys.argv[1]; f,o,nw=M[n]
b=open(T+f,'rb').read(); assert b.count(o.encode())==1
open(T+f,'wb').write(b.replace(o.encode(),nw.encode()))
r=subprocess.run(['dotnet','test',T+'PriceOfBread.Tests','-c','Release','--nologo','--filter','FullyQualifiedName~PopYearInstrumentTests'],capture_output=True,text=True)
open('D:/PoB_work/c301py_work/'+n+'.log','w',encoding='utf8').write(r.stdout)
open(T+f,'wb').write(b)
