import re,sys
A='D:/PoB_work/m2025M_work/out_m2025M_10/ins'; B='D:/PoB_work/keep_2021/base_ins'
pat=re.compile(rb'(\.cs):\d+')
out=open(sys.argv[1],'w',encoding='utf-8',newline='\n')
for t in ['cearn','flow']:
    tot=0; bad=0
    for s in range(1,11):
        a=open(f'{A}/{t}_s{s}.tsv','rb').read().split(b'\n'); b=open(f'{B}/{t}_s{s}.tsv','rb').read().split(b'\n')
        if t=='flow':
            h=a[0].split(b'\t'); i=h.index(b'sourceLine')
            f=lambda l:b'\t'.join(x for k,x in enumerate(l.split(b'\t')) if k!=i)
        else:
            f=lambda l:pat.sub(rb'\1:#',l)
        n=sum(1 for x,y in zip(a,b) if x!=y); m=sum(1 for x,y in zip(a,b) if f(x)!=f(y))+abs(len(a)-len(b))
        tot+=n; bad+=m
        out.write(f'{t}_s{s} rows={len(a)}/{len(b)} diffrows={n} diff_after_masking_line={m}\n')
    out.write(f'{t} total diffrows={tot} after_mask={bad}\n')
out.close()
