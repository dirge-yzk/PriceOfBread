import sys
k=sys.argv[1]
if k=='1':
    p='PriceOfBread.SimCore/Coefficients.p04_trade.cs'; d=open(p,'rb').read()
    d=d.replace('糧食の名へ改めた（値は同じ）'.encode(),'旧名 InvadeCannedPerMilitary（値は同じ）'.encode(),1); open(p,'wb').write(d)
else:
    p='PriceOfBread.Tests/RetiredNameRosterTests.cs'; d=open(p,'rb').read()
    o=b'("DeletedFc1791", new Regex(@"\\bFleetContactPerGdp\\b"'
    assert o in d
    d=d.replace(o,b'("DeletedFc1791", new Regex(@"\x08FleetContactPerGdp\x08"',1); open(p,'wb').write(d)
