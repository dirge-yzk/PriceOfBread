p="PriceOfBread.SimCore/Instruments/InstrumentsSubst.cs"
b=open(p,'rb').read()
o=b"double sraw = size > 0 && need > 0 ? rho * u * t / (need * size) : 0.0;"
assert b.count(o)==1
b=b.replace(o,b"double sraw = size > 0 && need > 0 ? System.Math.Min(1.0, rho * u * t / (need * size)) : 0.0;")
open(p,'wb').write(b)
