import json,numpy as np
# 耕地を割る点：本体の座標（landmass.json）が港町へ移った 4 州は、割り付けた時の内陸の都の点で割り続ける（港町の点で割ると、この 4 州と隣の州の耕地が変わる）。〈AI の推奨・確認待ち〉
SPLIT_PT={'中央メキシコ':(19.4,-99.1),'ヌエバ・エスパーニャ銀地帯':(22.8,-102.6),'ヌエバ・グラナダ':(4.7,-74.1),'カナダ':(45.5,-73.6)}
def landmass(path):
    L=json.load(open(path,encoding='utf8'))
    for x in L:
        if x['name'] in SPLIT_PT: x['lat'],x['lon']=SPLIT_PT[x['name']]
    return L
Nx,Ny=3600,1800
def label(path,conn8=True):
    bits=np.unpackbits(np.fromfile(path,dtype=np.uint8),bitorder='little')[:Nx*Ny].reshape(Ny,Nx).astype(bool)
    par={}
    def find(a):
        r=a
        while par[r]!=r:r=par[r]
        while par[a]!=r:par[a],a=r,par[a]
        return r
    runs=[]
    for y in range(Ny):
        r=bits[y].astype(np.int8);d=np.diff(np.concatenate([[0],r,[0]]));runs.append((np.nonzero(d==1)[0],np.nonzero(d==-1)[0]-1))
    rid=[];c=0
    for y in range(Ny):
        ids=list(range(c,c+len(runs[y][0])));c+=len(ids);rid.append(ids)
        for i in ids:par[i]=i
    g=1 if conn8 else 0
    for y in range(Ny):
        s,e=runs[y]
        if len(s)>1 and s[0]==0 and e[-1]==Nx-1:
            a,b=find(rid[y][0]),find(rid[y][-1]);par[a]=b
        if y==0:continue
        s2,e2=runs[y-1];i=j=0
        while i<len(s) and j<len(s2):
            if s[i]<=e2[j]+g and s2[j]<=e[i]+g:
                a,b=find(rid[y][i]),find(rid[y-1][j])
                if a!=b:par[a]=b
            if e[i]<e2[j]:i+=1
            else:j+=1
    comp=np.full((Ny,Nx),-1,np.int32)
    for y in range(Ny):
        s,e=runs[y]
        for k in range(len(s)):comp[y,s[k]:e[k]+1]=find(rid[y][k])
    return comp
def at(comp,lat,lon):
    return comp[min(Ny-1,int((90-lat)/0.1)),int(np.floor((lon+180)/0.1))%Nx]
