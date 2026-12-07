import sys, subprocess, re
M = {
 'mu1': ('PriceOfBread.SimCore/PlayText.cs', 'atWarNow || warExhaustion >= RoundNoteGap', 'atWarNow'),
 'mu2': ('PriceOfBread.SimCore/PlayText.cs', 'if (stage == 0) return $"（★置いた目標 {target:P0} は 3 段の 0 段に丸まる）";', 'if (stage == 0) return $"（★置いた目標 {target:P0} は 3 段の 0 段に丸まる）"; return "";'),
 'mu3': ('PriceOfBread.SimCore/PlayText.cs', 'eff = Government.Q5(PoliticalQuantities.Clamp01(put))', 'eff = PoliticalQuantities.Clamp01(put)'),
 'mu4': ('PriceOfBread.SimCore/PlayText.cs', 'if (GoldRateNote(w).Length > 0) return "";', ''),
}
k = sys.argv[1]; p, old, new = M[k]
b = open(p,'rb').read().decode('utf-8'); assert b.count(old)==1
open(p,'wb').write(b.replace(old,new).encode('utf-8'))
