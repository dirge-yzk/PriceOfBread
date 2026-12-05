import sys,glob
R='D:/PoB_work/wt_c173zn/'
m=sys.argv[1]
def rw(p,f):
    b=open(R+p,'rb').read().decode('utf-8'); n=f(b); assert n!=b,m; open(R+p,'wb').write(n.encode('utf-8'))
if m=='M1': rw('PriceOfBread.SimCore/Agents.cs',lambda s:s.rstrip('\n')+'\ninternal static class MutZ1 { internal const int MilWar = 1; }\n')
if m=='M2':
    f=sorted(glob.glob(R+'PriceOfBread.App/*.cs'))[0].replace(R,'').replace(chr(92),'/')
    rw(f,lambda s:s.rstrip('\n')+'\ninternal static class MutZ2 { internal const int MilWar = 1; }\n')
if m=='M3': rw('PriceOfBread.Tests/RetiredNameRosterTests.cs',lambda s:s.replace('        ("TechLevel", "SimCore", "Discovery.cs", 2),\n',''))
if m=='M4': rw('PriceOfBread.Tests/RetiredNameRosterTests.cs',lambda s:s.replace('project is "SimCore" or "Runner"','project is "App" or "Display"'))
if m=='M5': rw('PriceOfBread.Tests/RetiredNameRosterTests.cs',lambda s:s.replace('("TechLevel", "SimCore", "Discovery.cs", 2)','("TechLevel", "SimCore", "Discovery.cs", 3)'))
