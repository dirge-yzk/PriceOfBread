using System.Collections.Generic;
namespace PriceOfBread.SimCore;

internal static class EmptyPopEstate
{
    internal static void Step(World w) { Core(w); if (Instruments.On) Instruments.EstateAfter(w); } private static void Core(World w)
    {
        if (Instruments.On) Instruments.EstateDue(w);
        // 人の居ない POP の在庫は常に相続へ回す（旗は焼き込み）
        foreach (var r in w.Regions)
        {
            List<Pop>? payers = null; List<double>? held = null;
            double sum = 0, live = 0;
            foreach (var p in r.Pops)
            {
                if (p.Size > 1e-12) { live += p.Size; continue; }
                double due = p.BillDue, s = p.Savings.Value - due; if (p.Savings.Value - s < due) s = System.Math.BitDecrement(s);   // 今月返す荷の代金は口座に残し、次の清算の頭が返す。引き算の端数は借りの側に残さない（借りが 1 目盛りでも残ると、返し切った口座の次の荷の枠が今返した額に縮む）
                if (s > 0) { (payers ??= new List<Pop>()).Add(p); (held ??= new List<double>()).Add(s); sum += s; }
            }
            if (payers is null || !(live > 1e-9)) continue;
            var heirs = new List<Pop>();
            foreach (var p in r.Pops) if (p.Size > 1e-12) heirs.Add(p);
            int big = 0;
            for (int i = 1; i < heirs.Count; i++) if (heirs[i].Size > heirs[big].Size) big = i;
            (heirs[big], heirs[^1]) = (heirs[^1], heirs[big]);
            World.Transfer((w, payers), (w, heirs, null), sum, fromWeights: held);
        }
    }
}
