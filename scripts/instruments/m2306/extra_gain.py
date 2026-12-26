# (2306) el の記録（腕の後に作った読み＝記録だけ・門でない）：屈服した国の無い土地の見込みと、取った後の実の値。python -I -X utf8 extra_gain.py <emptyland.py の cearn つきの出力>
# 実の国の取り＝cearn_s の stateMarketTakePerQuarter÷3（国庫の支出の台帳の負の分の全部＝専売を含む上限）。実の損得＝実の税＋実の国の取り−行政の見込み−船の見込み（行政と船は見込みのまま＝実の側に同じ区分の列が無い）。
import sys,collections,statistics as st
f=lambda x:float(x) if x not in('-','nan') else 0.
R=[l.rstrip('\n').split('\t') for l in open(sys.argv[1],encoding='utf-8')]; R=[c for c in R if len(c)>=18 and c[0]!='種' and c[4]=='1']
print('年','国','行','税 見込み÷実（中央）','専売の見込みの和','実の国の取りの和','比','実の損得が負の行','税だけで行政と船を超える行',sep='\t')
for lab,o in(('5 年後',10),('20 年後',14)):
    q=[c for c in R if c[o]!='-']
    for n in['計']+[k for k,_ in collections.Counter(c[2] for c in q).most_common()]:
        s=[c for c in q if n in('計',c[2])]; a=sum(f(c[6]) for c in s); b=sum(f(c[o+1]) for c in s); t=[f(c[5])/f(c[o]) for c in s if f(c[o])]
        print(lab,n,len(s),f'{st.median(t):.2f}' if t else '-',f'{a:.4g}',f'{b:.4g}',f'{a/b:.2f}' if b else '-',sum(f(c[o])+f(c[o+1])-f(c[7])-f(c[8])<=0 for c in s),sum(f(c[o])-f(c[7])-f(c[8])>0 for c in s),sep='\t')
