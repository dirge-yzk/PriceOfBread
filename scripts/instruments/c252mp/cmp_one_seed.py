import os,sys,re,subprocess
A='D:/PoB_work/keep_1848/base_ins'; B='D:/PoB_work/c252mp_work/out_mp1_1/ins'
rows_script='D:/PoB_work/wt_c252mp/scripts/instruments/c252mp/rows_minus_mp.py'
bs=sorted(f for f in os.listdir(A) if re.search(r'_s1\.tsv$',f))
bf=set(os.listdir(B))
same=diff=missing=0; dl=[]
for f in bs:
    if f not in bf: missing+=1; dl.append(('MISSING',f)); continue
    x=open(os.path.join(A,f),'rb').read().replace(b'\r\n',b'\n'); y=open(os.path.join(B,f),'rb').read().replace(b'\r\n',b'\n')
    if x==y: same+=1; continue
    diff+=1; dl.append(('DIFF',f))
extra=sorted(f for f in bf if f not in set(bs) and re.search(r'_s1\.tsv$',f))
print('tables base',len(bs),'same',same,'diff',diff,'missing',missing,'extra',extra)
for k,f in dl:
    rc=''
    if k=='DIFF':
        r=subprocess.run([sys.executable,'-I','-X','utf8',rows_script,os.path.join(A,f),os.path.join(B,f)],capture_output=True,text=True)
        rc=f'rows_minus_mp rc={r.returncode} {r.stdout.strip()[:100]}'
    print(k,f,rc)
