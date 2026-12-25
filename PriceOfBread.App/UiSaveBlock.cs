using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PriceOfBread.App;

/// <summary>セーブの末尾に追記する画面の状態のブロック（(2219) M5・L3・L4・印 POBUI4）＝戦争の追跡（開戦の日 StartDay つき）・終わった戦争・終局の年代記・届いた報せ・届く前の報せ・年次系列の起点の年・答えを待つ陣営選択の反乱国の Id と、窓に出す前の法の鍵。
/// 画面の型（色の筆・ページの欄挙）を持たない整数と文字だけの形＝書き読みを画面なしで確かめられる。1 つ前の POBUI3（末尾の 2 つの待ちが無いだけ）も読む。それより旧い印は null＝新規の追跡で再開。
/// 色は ARGB の整数・ページは SimCore.Display.Page の整数（無しは −1）。国旗は本文から作り直すので載せない。</summary>
public sealed class UiSaveBlock
{
    public const string Magic = "POBUI4";
    private const string MagicWithoutWaits = "POBUI3";

    public readonly record struct Track(long Id, int Won0, int Lost0, double StartDay, double LastScore, int LastMonths, double DeadSelf, double DeadEnemy, double CivSelf, double CivEnemy, double Cost);
    public readonly record struct Past(string Key, double EndDay, string Title, string Detail);
    public readonly record struct Annal(string Date, int Page, string Text);
    public readonly record struct Alert(int Page, string Text, uint Color, bool Mine, bool Great);
    public readonly record struct Pending(double DeliveryDay, double EventDay, int Page, string Body, uint Color, bool Mine);

    public int CostStamp = -1;
    public int HistStartYear;
    public List<Track> Tracks = new();
    public List<Past> Pasts = new();
    public List<Annal> Annals = new();
    public List<Alert> Alerts = new();
    public List<Pending> PendingNews = new();
    public long SideChoiceRebelId = -1;
    public List<string> LawOpenKeys = new();

    public void Write(BinaryWriter bw)
    {
        bw.Write(Magic);
        bw.Write(CostStamp); bw.Write(HistStartYear);
        bw.Write(Tracks.Count);
        foreach (var t in Tracks)
        {
            bw.Write(t.Id); bw.Write(t.Won0); bw.Write(t.Lost0); bw.Write(t.StartDay); bw.Write(t.LastScore);
            bw.Write(t.LastMonths); bw.Write(t.DeadSelf); bw.Write(t.DeadEnemy); bw.Write(t.CivSelf); bw.Write(t.CivEnemy); bw.Write(t.Cost);
        }
        bw.Write(Pasts.Count);
        foreach (var p in Pasts) { bw.Write(p.Key); bw.Write(p.EndDay); bw.Write(p.Title); bw.Write(p.Detail); }
        bw.Write(Annals.Count);
        foreach (var a in Annals) { bw.Write(a.Date); bw.Write(a.Page); bw.Write(a.Text); }
        bw.Write(Alerts.Count);
        foreach (var a in Alerts) { bw.Write(a.Page); bw.Write(a.Text); bw.Write(a.Color); bw.Write(a.Mine); bw.Write(a.Great); }
        bw.Write(PendingNews.Count);
        foreach (var n in PendingNews) { bw.Write(n.DeliveryDay); bw.Write(n.EventDay); bw.Write(n.Page); bw.Write(n.Body); bw.Write(n.Color); bw.Write(n.Mine); }
        bw.Write(SideChoiceRebelId);
        bw.Write(LawOpenKeys.Count);
        foreach (var k in LawOpenKeys) bw.Write(k);
    }

    /// <summary>読む。印が違う（旧い形・追記が無い）か途中で切れていれば null。</summary>
    public static UiSaveBlock? Read(BinaryReader br)
    {
        try
        {
            string magic = br.ReadString();
            if (magic is not (Magic or MagicWithoutWaits)) return null;
            var b = new UiSaveBlock { CostStamp = br.ReadInt32(), HistStartYear = br.ReadInt32() };
            int n = br.ReadInt32();
            for (int i = 0; i < n; i++)
                b.Tracks.Add(new Track(br.ReadInt64(), br.ReadInt32(), br.ReadInt32(), br.ReadDouble(), br.ReadDouble(), br.ReadInt32(), br.ReadDouble(), br.ReadDouble(), br.ReadDouble(), br.ReadDouble(), br.ReadDouble()));
            n = br.ReadInt32();
            for (int i = 0; i < n; i++) b.Pasts.Add(new Past(br.ReadString(), br.ReadDouble(), br.ReadString(), br.ReadString()));
            n = br.ReadInt32();
            for (int i = 0; i < n; i++) b.Annals.Add(new Annal(br.ReadString(), br.ReadInt32(), br.ReadString()));
            n = br.ReadInt32();
            for (int i = 0; i < n; i++) b.Alerts.Add(new Alert(br.ReadInt32(), br.ReadString(), br.ReadUInt32(), br.ReadBoolean(), br.ReadBoolean()));
            n = br.ReadInt32();
            for (int i = 0; i < n; i++) b.PendingNews.Add(new Pending(br.ReadDouble(), br.ReadDouble(), br.ReadInt32(), br.ReadString(), br.ReadUInt32(), br.ReadBoolean()));
            if (magic == MagicWithoutWaits) return b;
            b.SideChoiceRebelId = br.ReadInt64();
            n = br.ReadInt32();
            for (int i = 0; i < n; i++) b.LawOpenKeys.Add(br.ReadString());
            return b;
        }
        catch (EndOfStreamException) { return null; }
        catch (IOException) { return null; }
        catch (ArgumentException) { return null; }
        catch (FormatException) { return null; }
    }

    /// <summary>中身が同じか（試験用）。</summary>
    public bool SameAs(UiSaveBlock o)
        => CostStamp == o.CostStamp && HistStartYear == o.HistStartYear
           && Tracks.SequenceEqual(o.Tracks) && Pasts.SequenceEqual(o.Pasts) && Annals.SequenceEqual(o.Annals)
           && Alerts.SequenceEqual(o.Alerts) && PendingNews.SequenceEqual(o.PendingNews)
           && SideChoiceRebelId == o.SideChoiceRebelId && LawOpenKeys.SequenceEqual(o.LawOpenKeys);
}
