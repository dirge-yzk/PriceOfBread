import sys,collections,csv
b='D:/PoB_work/keep_1519/base_ins/'; a='D:/PoB_work/ident_m1523z/out_ib_10/ins/'
pairs=collections.Counter(); other=0; nrows=0
for s in range(1,11):
    f='cearn_s%d.tsv'%s
    A=open(a+f,'rb').read().decode().split('\n'); B=open(b+f,'rb').read().decode().split('\n')
    assert len(A)==len(B),(f,len(A),len(B))
    h=B[0].split('\t'); ix=[h.index(c) for c in ('inTop1Route','outTop1Route','outTop2Route')]
    for la,lb in zip(A[1:],B[1:]):
        if la==lb: continue
        ca=la.split('\t'); cb=lb.split('\t'); nrows+=1
        for i,(x,y) in enumerate(zip(ca,cb)):
            if x!=y:
                if i in ix: pairs[(y,x)]+=1
                else: other+=1
print('rows',nrows,'non-route cell diffs',other)
for (y,x),n in pairs.most_common(20): print(n,'|',y,'->',x)
print('distinct pairs',len(pairs))
