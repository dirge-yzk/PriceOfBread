import sys
mut={
'm1':('PriceOfBread.SimCore/Simulation.cs',"World.Mobilized = false; /* (1674)","World.Mobilized = World.Mobilized; /* (1674)"),
'm2':('PriceOfBread.Runner/PlayHarness.cs',"double cl = PlayFacts.Clamp01(nd); nv = cl;","double cl = nd; nv = cl;"),
'm2b':('PriceOfBread.Runner/PlayHarness.cs',"double cl = PlayFacts.Clamp01(dv);","double cl = dv;"),
'm2c':('PriceOfBread.Runner/PlayHarness.cs',"if (!double.IsFinite(dv)) return","if (false) return"),
'm3':('PriceOfBread.Runner/PlayHarness.cs',": gained > 0 ? $",": gained > 1000000 ? $"),
'm4':('PriceOfBread.Runner/PlayFacts.cs',"if (all.Count > top) parts.Add","if (false) parts.Add"),
'm5':('PriceOfBread.SimCore/Military.cs',"return econLimit; }","return econLimit * 0.5; }"),
}
k=sys.argv[1]; p,o,n=mut[k]
b=open(p,'rb').read().decode('utf-8'); assert b.count(o)==1,k
open(p,'wb').write(b.replace(o,n).encode('utf-8'))
