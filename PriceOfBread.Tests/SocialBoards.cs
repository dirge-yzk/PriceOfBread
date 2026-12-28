using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>社会移動の試験の盤の部品。</summary>
internal static class SocialBoards
{
    /// <summary>専門職（技師・教師・官僚・医者）の入りを閉じる：条件は読み書きだけなので、工場労働者を字の読めない人にする。率は中流の出・商人・職人と同じ 1 本＝率では専門職の入りだけを止められない。</summary>
    internal static void NoReaders(World w)
    {
        foreach (var r in w.Regions) if (r.MeritFromIndex >= 0) r.Pops[r.MeritFromIndex].Literacy = 0;
    }

    /// <summary>専門職の空いている席（千人）を置く＝先月の足りなかった量÷1 人の作る量（高度労働力 4・教育 5・行政 3・医療 4 を手で書く）。</summary>
    internal static void Open(Region r, int job, double seats)
    {
        var (good, each) = job == r.MeritToIndex ? (Catalog.AdvLaborId, 4.0) : job == r.TeacherPopIndex ? (Catalog.EducationId, 5.0) : job == r.BureaucratPopIndex ? (Catalog.AdminId, 3.0) : (Catalog.HealthcareId, 4.0);
        r.Markets[good].LastShortage = seats * each;
    }

    /// <summary>職の移しの 1 本（<see cref="Meritocracy.RouteViaPool"/>）を、専門職の空いている席 0 で直に呼ぶ。返り値＝兵の席の残り。</summary>
    internal static double Route(Region r, World w, Pop src, int srcClass, double flow, double soldierVac = 0, bool forced = false)
    {
        System.Span<double> open = stackalloc double[4];
        Meritocracy.RouteViaPool(r, w, src, srcClass, flow, open, w.Coef, ref soldierVac, forced);
        return soldierVac;
    }

    /// <summary>先月の作り手の頭数を今の人数に置く（盤の人数を手で置いた後に呼ぶ＝1 人の稼ぎと席は先月の頭数で数える）。</summary>
    internal static void HeadsNow(Region r)
    {
        foreach (int i in Pros(r)) if (i >= 0) foreach (var s in r.Producers) if (s.LaborPopIndex == i && Catalog.Goods[s.GoodId].Tier == GoodTier.Service) s.HeadsLastMonth = r.Pops[i].Size;
    }

    /// <summary>四半期の末の月の専門職の移りと社会移動を、本番と同じ順で：<see cref="MonthEnd"/>→四半期末。専門職を見る試験はこの口だけを通る（本体に、作業欄が無い時の別の道は無い）。</summary>
    internal static void Quarter(World w, double bought = 1.0) { MonthEnd(w, bought); Meritocracy.Step(w, w.Coef); }

    /// <summary>月の頭の数え→学費を買えた割合（<paramref name="bought"/>）→月の終わりの移り。</summary>
    internal static void MonthEnd(World w, double bought = 1.0)
    {
        foreach (var r in w.Regions) { HeadsNow(r); Meritocracy.OpenEntryDesk(r, w); System.Array.Fill(r.EntryDesk!.Bought, bought); }
        w.IsQuarterEndMonth = true;
        foreach (var r in w.Regions) Meritocracy.EnterProfessions(r, w);
    }

    internal static int[] Pros(Region r) => [r.MeritToIndex, r.TeacherPopIndex, r.BureaucratPopIndex, r.DoctorPopIndex];
}
