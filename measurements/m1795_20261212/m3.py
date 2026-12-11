p='PriceOfBread.SimCore/Coefficients.p04_trade.cs'; d=open(p,'rb').read()
o='    public double InvadeRationBase '.encode(); assert o in d
open(p,'wb').write(d.replace(o,b'    public const string ZzMut = "InvadeCannedBase";\n'+o,1))
