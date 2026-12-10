import sys,csv
# v2 の低の記録：オーストラリアとカリフォルニアの金銀の品位（mintreg_s の grade・各年の最後の四半期）を基線と腕で種ごとに並べる
base,arm=sys.argv[1],sys.argv[2]; YS=('1850','1880','1913','1950')
def rd(ins,s):
    out={}
    try: f=open(f'{ins}/mintreg_s{s}.tsv',encoding='utf-8')
    except OSError: return out
    for x in csv.DictReader(f,delimiter='\t'):
        if x['region'] in ('オーストラリア','カリフォルニア') and x['year'] in YS:  # 年の最後の四半期の行が残る
            out[(x['region'],x['year'])]=(float(x['grade']),float(x['prodAu']))
    return out
print('州\t種\t'+'\t'.join(f'{y}基/腕' for y in YS)+'\t(1913 の金の産出 基/腕)')
for reg in ('オーストラリア','カリフォルニア'):
    for s in range(1,11):
        b,a=rd(base,s),rd(arm,s)
        cells=[]
        for y in YS:
            gb=b.get((reg,y)); ga=a.get((reg,y))
            cells.append(f"{gb[0]:.2f}/{ga[0]:.2f}" if gb and ga else f"{gb[0] if gb else '-'}/{ga[0] if ga else '-'}" if (gb or ga) else '-')
        pb=b.get((reg,'1913')); pa=a.get((reg,'1913'))
        print(f"{reg}\t{s}\t"+'\t'.join(cells)+f"\t{pb[1] if pb else '-'}/{pa[1] if pa else '-'}")
