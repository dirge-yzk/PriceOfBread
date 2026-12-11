import math,sys
def amp(l):
    nd=min(1,abs(l)/2.9957); return 0.7+7.3*(1 if nd==1 else nd**3)
def run(form):
    D=100;cap=200;rp=1.0;mc=0.27;P=1.0;prod=100;S=100;rs=[]
    for mo in range(240):
        T=D
        gap=(T-S)/(T+math.sqrt(T*max(S,0))+1e-9) if form=='new' else (T-S)/(T+S+1e-9)
        sup=max(prod,min(prod+S,D))
        for d in range(30):
            x=P/rp; eD=D*x**-0.5; eS=sup*x**0.5; fl=(eD-eS)/(eD+eS)
            y=(0.13*gap+0.48*fl)/30*amp(math.log(x)); P=max(P*(1+y),1e-9)
        tgt=cap*min(1,max(0,(P-mc)/(0.5*mc))); prod+=0.15*(tgt-prod)
        sold=min(D,S+prod); S=S+prod-sold; S-=0.005*S; rs.append(S/T)
    return rs
for f in ('new','old'):
    r=run(f); print(f, 'r180=%.3f r210=%.3f r240=%.3f max181-240=%.3f min=%.3f'%(r[179],r[209],r[239],max(r[180:]),min(r[180:])))
q=0.27; print('rstar', (1+0.48/0.13*(1-q)/(1+q))**2)
