import sys
# (1627) c188ca の突然変異の台本（(1623) の M1〜M3 を写し直した物）。使い方：python -I -X utf8 mut.py M1|M2|M3  （使い捨ての木の根で）
m=sys.argv[1]
def sub(p,a,b,cnt=1):
    d=open(p,'rb').read().decode('utf-8'); assert d.count(a)==cnt,(p,a,d.count(a)); open(p,'wb').write(d.replace(a,b).encode('utf-8'))
P='PriceOfBread.SimCore/PathGraph.cs'
if m=='M1': sub(P,'double km2 = dist[i * n + j];','double km2 = dist[j * n + i];',2)
if m=='M2': sub(P,'int ix = i * n + j;','int ix = j * n + i;')
if m=='M3': sub(P,'blockPath[ix] = bl ? 0 : pk;','blockPath[ix] = 0;')
