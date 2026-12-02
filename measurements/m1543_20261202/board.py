import os
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'paper.py')).read().split('amt=11848717')[0])
amt=11848717.834859006
def board(m, k):
    return [float((i*m) % 97 + 1) * k for i in range(83)] + [6.39e-14]
hits=[]
for m in (7919, 31, 53, 61, 89, 101, 7907):
  for k in (24.3, 23.7, 25.1, 12.9, 31.7, 19.3):
    ws=board(m,k); o=old(ws,amt); n=new(ws,amt); f=flat(ws,amt)
    tot=0.0
    for x in ws: tot+=x
    c=(min(n)>=0, ssum(n)==amt, o[-1]<0, ssum(f)!=amt, min(new(ws,-amt))<=0 and max(new(ws,-amt))<=0, old(ws,-amt)[-1]>0)
    # T2 board: zero weight last
    ws2=ws[:-1]+[0.0]; o2=old(ws2,amt); n2=new(ws2,amt)
    c2=(n2[-1]==0.0, o2[-1]!=0.0, ssum(n2)==amt)
    print(m,k,round(tot,2),c,c2, o[-1], o2[-1])
