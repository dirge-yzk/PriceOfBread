import sys,re
src,dst,mu=sys.argv[1:4]
L=open(src,'rb').read().decode('utf-8').split('\n')
if mu=='1':   # 印の 1 本の SHA を、名を消していない実在のコミットへ
    i=next(i for i,l in enumerate(L) if 'RuptureWindowQuartersOnCrush は消した＝(1387) c147rk・28ea73082）' in l)
    L[i]=L[i].replace('・28ea73082）','・96f392c3d）',1)
elif mu=='2':  # §2e の S23 の行を 1 本複製
    i=next(i for i,l in enumerate(L) if l.startswith('| S23-H005 |')); L.insert(i,L[i])
elif mu=='3':  # 門 9 の 1 行から足した読み手の数を消す
    i=next(i for i,l in enumerate(L) if l.startswith('| S22-H014 |'))
    n=L[i]; L[i]=re.sub(r'〔\(1522\) 96f392c3d で数えた[^〕]*〕','',n); assert L[i]!=n
open(dst,'wb').write('\n'.join(L).encode('utf-8'))
