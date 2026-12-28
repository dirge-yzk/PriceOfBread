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

    internal static int[] Pros(Region r) => [r.MeritToIndex, r.TeacherPopIndex, r.BureaucratPopIndex, r.DoctorPopIndex];
}
