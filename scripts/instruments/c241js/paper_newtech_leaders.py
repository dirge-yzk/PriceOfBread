import sys,importlib.util,collections
spec=importlib.util.spec_from_file_location('p','scripts/instruments/c241js/paper_js.py'); p=importlib.util.module_from_spec(spec); spec.loader.exec_module(p)
gt,nr=p.catalog('PriceOfBread.SimCore/Catalog.cs')
print(sorted(nr))
for s in (1,2):
    x=p.shares('D:/PoB_work/keep_1809/base_ins',s,gt,nr)
    for y in (1850,1870,1900):
        top=sorted(((v,n) for (n,yy),v in x.items() if yy==y),reverse=True)[:6]
        print(s,y,' '.join(f'{n}:{v:.2f}' for v,n in top))
    for n in ('イギリス','フランス','プロイセン','アメリカ','清','日本','ロシア'):
        print(s,n,' '.join(f'{y}:{x.get((n,y),float("nan")):.3f}' for y in (1800,1830,1850,1870,1900)))
