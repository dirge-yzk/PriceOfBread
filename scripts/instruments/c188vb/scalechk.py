import sys,collections
f=sys.argv[1]; y0,y1=int(sys.argv[2]),int(sys.argv[3])
st=collections.defaultdict(lambda:[0,0,0,0,0.0,0.0])  # n, scale>0, cap0&scale>0, scale0, sumU_old, sumU_new
with open(f,encoding='utf-8') as fh:
    h=fh.readline().rstrip('\n').split('\t'); ix={k:i for i,k in enumerate(h)}
    for line in fh:
        c=line.rstrip('\n').split('\t'); y=int(c[0])
        if y<y0 or y>y1 or c[ix['isRgo']]!='1': continue
        sc=float(c[ix['scale']]); cap=float(c[ix['capacity']]); out=float(c[ix['output']])
        uo=1.0 if not cap>0 else max(0.0,min(out/cap,1.0))
        un=1.0 if not sc>0 else (max(0.0,min(out/cap,1.0)) if cap>0 else 0.0)
        s=st[c[ix['good']]]; s[0]+=1; s[1]+=sc>0; s[2]+=(sc>0 and not cap>0); s[3]+=not sc>0; s[4]+=uo; s[5]+=un
tot=[0]*6
for g,s in sorted(st.items(),key=lambda kv:-kv[1][0]):
    print(g,s[0],'scale>0',s[1],'cap0&scale>0',s[2],'scale0',s[3],'meanU_old %.3f new %.3f'%(s[4]/s[0],s[5]/s[0]))
    for i in range(6): tot[i]+=s[i]
print('ALL',tot[0],'scale>0',tot[1],'cap0&sc>0',tot[2],'scale0',tot[3],'meanU_old %.3f new %.3f'%(tot[4]/tot[0],tot[5]/tot[0]))
