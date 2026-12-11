# (1803) c239sw 名簿の番人（RetiredNameRosterTests.Scan）の数え方を写す：// より前のコードの行で、名の正規表現に当たる行を数える。
# 呼び方：python -I -X utf8 ind_lines.py <木の根> → 自分の持つ 4 ファイルの工業化度の行の数と、消す 6 名の行の数
import re,sys,os
root=sys.argv[1]
src=open(os.path.join(root,'PriceOfBread.Tests/RetiredNameRosterTests.cs'),encoding='utf-8').read()
m=re.search(r'\("Industrialization", new Regex\(\s*@"(.*?)",',src,re.S)
ind=re.compile(m.group(1).replace('""','"'))
six=re.compile(r'\b(InfraMaintRate|MaintAdvLaborRate|MaintLaborRate|RailCoalRate|DepressionScrapRate|DepressionScrapThreshold)\b')
for f in ['EconomyStep.cs','Simulation.cs','Diplomacy.cs','Discovery.cs']:
    n=0;k=0;hits=[]
    for i,line in enumerate(open(os.path.join(root,'PriceOfBread.SimCore',f),encoding='utf-8-sig')):
        c=line.find('//'); code=line if c<0 else line[:c]
        if ind.search(code): n+=1; hits.append(i+1)
        if six.search(code): k+=1
    print(f,'工業化度の行',n,hits,'消す6名の行',k)
