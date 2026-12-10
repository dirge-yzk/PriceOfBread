import sys,importlib.util
spec=importlib.util.spec_from_file_location('a','scripts/instruments/m167/an_steam.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
sim={}
import re
txt=open('measurements/ng1767_20261210/gate_m1767.txt',encoding='utf-8').read()
sec=txt.split('② 工場の蒸気動力の割合')[1].split('③')[0]
for ln in sec.splitlines()[1:]:
    g=re.match(r'\s+(\S+): (.*)',ln)
    if g: sim[g.group(1)]=[float(x) for x in g.group(2).split()]
uk=m.H['イギリス']
n_old=n_new=0;chg=[];diffh=0
for c,hist in m.H.items():
    for i,(y,h0) in enumerate(zip(m.USE,hist)):
        s=sim[c][m.YEARS.index(y)]
        o=m.convert(h0,y)
        T=m.M[y]/uk[i]
        nw=0.0 if h0<=0 else h0*T/(1+T)
        to=m.judge(s,o)[0];tn=m.judge(s,nw)[0]
        n_old+=to=='NG';n_new+=tn=='NG'
        if abs(o-nw)>1e-12: diffh+=1
        if to!=tn: chg.append((c,y,to,tn,round(s,2),round(o,3),round(nw,3)))
print('NGold',n_old,'NGnew',n_new,'Hdiff cells',diffh);[print(x) for x in chg]
