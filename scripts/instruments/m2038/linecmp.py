import re,sys
# (2038) m2025/linecmp.py の写し：cearn_s と flow_s を、行の番号（.cs:N・sourceLine）を伏せて比べる。
# 呼び方：python -I -X utf8 linecmp.py <出力> <腕の ins> <基準の ins> <種の始め> <種の終わり>
O,A,B,S0,S1=sys.argv[1],sys.argv[2],sys.argv[3],int(sys.argv[4]),int(sys.argv[5])
pat=re.compile(rb'(\.cs):\d+')
out=open(O,'w',encoding='utf-8',newline='\n')
for t in ['cearn','flow']:
    tot=0; bad=0
    for s in range(S0,S1+1):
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
