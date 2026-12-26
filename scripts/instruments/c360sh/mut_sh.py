# (2308) 線 c360sh の突然変異。python -I -X utf8 mut_sh.py <使い捨ての木> <番 m1〜m4|back>　Politics.cs だけを書き換える（元は隣の .orig から戻す）
import sys,os,shutil
p=sys.argv[1]+'/PriceOfBread.SimCore/Politics.cs'; o=sys.argv[1]+'/../c360sh_work/Politics.orig'
if not os.path.exists(o): shutil.copyfile(p,o)
t=open(o,'rb').read(); nl=b'\r\n' if b'\r\n' in t else b'\n'
E=lambda s:s.encode('utf-8').replace(b'\n',nl)
H='    internal static void StepRuleShares(World w, Coefficients c)\n    {\n'; S='        StepRuleShares(w, c);\n'; G='        if (w.Regions.Count < 2) return;\n'
M={'m1':('元の形＝州が 2 つ未満なら戻る（何もしない実装）',H,H+G),'m2':('呼び忘れ',S,''),'m3':('2 度呼ぶ',S,S+S),'m4':('分離の判定の中でも呼ぶ',G,S+G)}
k=sys.argv[2]
if k=='back': open(p,'wb').write(t); print('対照＝変えない'); sys.exit(0)
n,a,b=M[k]; assert t.count(E(a))==1,(k,t.count(E(a)))
open(p,'wb').write(t.replace(E(a),E(b))); print(k,n)
