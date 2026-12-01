# (1523) 合流：2 回目の木の予言の紙（判定ではない）。1 回目の腕の cearn_s を、写す木だけ替えて ident_check の cearn_same_but_location に通す。
import sys
sys.path.insert(0,'scripts/instruments/ident')
import ident_check as ic
tree=sys.argv[1]
ic.CEARN.update(root='.', base='65ee1d43c', tree=tree)
ok=0
for s in range(1,11):
    f='cearn_s%d.tsv'%s
    r=ic.cearn_same_but_location('D:/PoB_work/keep_1519/base_ins/'+f,'D:/PoB_work/ident_m1523z/out_ib_10/ins/'+f)
    print(f,r[0],r[1]); ok+=r[0]
print('通る',ok,'/10')
