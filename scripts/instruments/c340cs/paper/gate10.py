# 紙：種 1〜10・腕 CS（資本家と使用人を半々）。門の比（資本家÷貴族・使用人÷貴族、1825〜99 年）を種ごとに。人数の割合も。
import sys,pickle,statistics as sta
sys.argv=['x','0.035','0.005']
from model3 import run,PO
ys=(68,133,268,368,467,520)
nm={0:'貴',1:'農',2:'労',3:'資',4:'技',6:'聖',7:'教',8:'官',9:'医',10:'商',11:'職',12:'使'}
import os
for n in (os.environ['NAT'],):
    R={a:[] for a in('今','CS')}; SH={a:[] for a in('今','CS')}; X=[]; LO={'今':[], 'CS':[]}
    for sd in range(1,11):
        try: b,fe,D,K=run(sd,n,'base')
        except KeyError: print('種',sd,'は途中で貴族の行が無くなる＝紙から外す'); continue
        r=run(sd,n,'CS',fe,524,K)[0]
        for a,z in(('今',b),('CS',r)):
            R[a].append([sta.mean(z[q][1][c]/z[q][1][0] for q in range(168,468) if z[q][1][0]) for c in(3,12)])
            SH[a].append([[100*z[q][0][c]/sum(z[q][0].values()) for q in ys] for c in(3,12,0)])
        X.append([[r[q][0][c]/b[q][0][c] if b[q][0][c] else 0 for c in nm] for q in(133,268,467,520)])
    print('==',n)
    for a in('今','CS'):
        print(a,'資/貴',' '.join('%.3f'%x[0] for x in R[a]),'｜使/貴',' '.join('%.3f'%x[1] for x in R[a]),flush=True)
        for i,t in enumerate(('資本家%','使用人%','貴族%')): print('  ',a,t,' '.join('%.2f'%sta.median(s[i][k] for s in SH[a]) for k in range(6)))
        print('   雇い手 1900 年 種ごと',' '.join('%.1f'%(s[0][4]+s[2][4]) for s in SH[a]))
    for i,y in enumerate((1816,1850,1900,1913)): print('   人数 CS÷今',y,' '.join('%s%.2f'%(v,sta.median(x[i][j] for x in X)) for j,v in enumerate(nm.values())))
