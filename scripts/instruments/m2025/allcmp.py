import os,sys,filecmp
a,b,out=sys.argv[1],sys.argv[2],sys.argv[3]
fa=set(os.listdir(a)); fb=set(os.listdir(b))
same=[];diff=[]
for f in sorted(fa&fb):
    (same if filecmp.cmp(os.path.join(a,f),os.path.join(b,f),shallow=False) else diff).append(f)
with open(out,'w',encoding='utf-8',newline='\n') as o:
    o.write(f'M {a} files={len(fa)} / base {b} files={len(fb)} / common={len(fa&fb)} same={len(same)} diff={len(diff)}\n')
    o.write('only_M: '+','.join(sorted(fa-fb))+'\n')
    o.write('only_base: '+','.join(sorted(fb-fa))+'\n')
    pre={}
    for f in diff: pre.setdefault(f.split('_s')[0] if '_s' in f else f,[]).append(f)
    o.write('diff by table: '+'; '.join(f'{k}:{len(v)}' for k,v in sorted(pre.items()))+'\n')
    for f in diff: o.write('diff '+f+'\n')
