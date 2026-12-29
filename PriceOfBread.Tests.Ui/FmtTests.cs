using PriceOfBread.App;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.Tests;

/// <summary>★(501) 段0：画面の書式の 1 本（App の Fmt）の番人。旧の小さな書式の関数（GameViewModel の各ファイルに散っていた物）を 1 文字も変えずに寄せた
/// ＝旧の出力を例で固定する。単位の型から決まる書式（Fmt.Of）は負の零を 0 に直し、数でない値は「—」にする。
/// ⚠符号つきの割合の書式 "+0%;-0%" は負の零を "-+0%" にする（.NET 10 で確かめる＝PowerShell で確かめると嘘をつく）。このテストは .NET 10 で回る。</summary>
public class FmtTests
{
    [Fact]
    public void 年表の外交ログは同じ組の戦闘を1行にまとめ_戦勝点は符号つき3桁_賠償は金額の書式()
    {
        var log = new List<string>
        {
            "1800 英がプロイセンに陸戦で快勝（戦勝点+0.104）",
            "1800 英がプロイセンに海戦で辛勝（戦勝点+0.0120）",
            "1800 仏が墺に陸戦で圧勝（戦勝点+0.2）",
            "1800 英が仏に勝利（戦勝点1.00）:賠償50",
            "1800 英×仏 白紙講和（戦勝点-0.20）",
        };
        var t = Tidy(log);
        Assert.Equal(4, t.Count);
        Assert.Equal("英がプロイセンに陸戦と海戦で快勝（戦勝点+0.116）", t[0]);
        Assert.Equal("仏が墺に陸戦で圧勝（戦勝点+0.2）", t[1]);
        Assert.Equal("英が仏に勝利（戦勝点+1.00）：賠償£50", t[2]);
        Assert.Equal("英×仏 白紙講和（戦勝点−0.2）", t[3]);
    }

    private static List<string> Tidy(List<string> log) => Fmt.TidyDiploLog(log, 0);

    [Fact]
    public void 年表の新しい文言でも賠償は金額の書式になり_戦勝点の数字は文に残らない()
    {
        var t = Tidy(new List<string>
        {
            "1800 英が仏に勝利し、植民地2州（A・B）と賠償50（現金と国債）を得た",
            "1800 英が仏に勝利し、賠償1200（現金と国債）を得た",
            "1800 英が仏に条約港を開かせた（賠償50）",
            "1800 英と仏が白紙で講和した",
        });
        Assert.Equal(4, t.Count);
        Assert.Equal("英が仏に勝利し、植民地2州（A・B）と賠償£50（現金と国債）を得た", t[0]);
        Assert.Equal("英が仏に勝利し、賠償" + Fmt.Money(1200) + "（現金と国債）を得た", t[1]);
        Assert.Equal("英が仏に条約港を開かせた（賠償£50）", t[2]);
        Assert.Equal("英と仏が白紙で講和した", t[3]);
    }

    [Fact]
    public void 年表の疫病の死者は人数の書式になる()
    {
        var t = Tidy(new List<string>
        {
            "1800 英のロンドンで疫病が流行し、78412人が亡くなった",
            "1800 英のバースで疫病が流行し、300人が亡くなった",
        });
        Assert.Equal(2, t.Count);
        Assert.Equal("英のロンドンで疫病が流行し、78.4k人が亡くなった", t[0]);
        Assert.Equal("英のバースで疫病が流行し、300人が亡くなった", t[1]);
    }

    [Fact]
    public void 旧の金額の書式は1文字も変わらない_Moneyは小さな負の額に符号を残す旧の挙動のまま()
    {
        Assert.Equal("£0", Fmt.Money(0));
        Assert.Equal("£999", Fmt.Money(999));
        Assert.Equal("£1.5k", Fmt.Money(1500));
        Assert.Equal("£12k", Fmt.Money(12000));
        Assert.Equal("£1.23M", Fmt.Money(1_234_567));
        Assert.Equal("−£2.5k", Fmt.Money(-2500));
        Assert.Equal("£0", Fmt.Money(-0.3));   // 丸めて 0 になる負は符号なし（A7）
        Assert.Equal("£150", Fmt.MoneyPerHead(150));
        Assert.Equal("£50.5", Fmt.MoneyPerHead(50.5));
        Assert.Equal("£5.25", Fmt.MoneyPerHead(5.25));
        Assert.Equal("£0.500", Fmt.MoneyPerHead(0.5));
        Assert.Equal("£0.0500", Fmt.MoneyPerHead(0.05));
    }

    [Fact]
    public void 人数と数量と兵数は1本の書式_k_M_有効数字3桁()
    {
        Assert.Equal("27.0M", Fmt.PopFmt(27000));
        Assert.Equal("50.0k", Fmt.PopFmt(50));
        Assert.Equal("500", Fmt.PopFmt(0.5));
        Assert.Equal("500k", Fmt.PopFmtK(500));
        Assert.Equal("500", Fmt.Men(0.5));
        Assert.Equal("12.0k", Fmt.Men(12));
        Assert.Equal("150k", Fmt.Men(150));
        Assert.Equal("200", Fmt.Qty(200));
        Assert.Equal("12.0k", Fmt.Qty(12_000));
        Assert.Equal("2.50M", Fmt.Qty(2_500_000));
        Assert.Equal("500", Fmt.People(0.5));
        Assert.Equal("50.0", Fmt.MilQty(50));
        Assert.Equal("250", Fmt.MilQty(250));
        Assert.Equal("20.0k", Fmt.MilQty(20000));
    }

    [Fact]
    public void 人数と量の書式_境目_負_零_数でない値()
    {
        // 丸めてから単位を決める
        Assert.Equal("999", DisplayFormat.Amount(999));
        Assert.Equal("999", DisplayFormat.Amount(999.4));
        Assert.Equal("1.00k", DisplayFormat.Amount(999.6));
        Assert.Equal("1.00k", DisplayFormat.Amount(1000));
        Assert.Equal("999k", DisplayFormat.Amount(999_400));
        Assert.Equal("1.00M", DisplayFormat.Amount(999_600));
        Assert.Equal("1.00M", DisplayFormat.Amount(1_000_000));
        // 有効数字 3 桁
        Assert.Equal("789", DisplayFormat.Amount(789));
        Assert.Equal("45.6k", DisplayFormat.Amount(45_600));
        Assert.Equal("6.82M", DisplayFormat.Amount(6_820_000));
        Assert.Equal("12.3", DisplayFormat.Amount(12.34));
        Assert.Equal("1.23", DisplayFormat.Amount(1.234));
        Assert.Equal("0.5", DisplayFormat.Amount(0.5));
        Assert.Equal("123M", DisplayFormat.Amount(123_400_000));
        // 負・零・数でない値
        Assert.Equal("\u2212789", DisplayFormat.Amount(-789));
        Assert.Equal("\u22121.00k", DisplayFormat.Amount(-999.6));
        Assert.Equal("0", DisplayFormat.Amount(0));
        Assert.Equal("0", DisplayFormat.Amount(-0.0));
        Assert.Equal("0", DisplayFormat.Amount(-0.0001));
        Assert.Equal("\u2014", DisplayFormat.Amount(double.NaN));
        Assert.Equal("\u2014", DisplayFormat.Amount(double.PositiveInfinity));
        Assert.Equal("\u2014", DisplayFormat.Amount(double.NegativeInfinity));
        // 人数（千人単位）は実数に直して同じ書式・「人」は付けない
        Assert.Equal("45.6k", DisplayFormat.PopK(45.6));
        Assert.Equal("", DisplayFormat.PersonSuffix);
        // 割合：1% 未満は小数 1 桁・負の零を作らない
        Assert.Equal("0%", DisplayFormat.Share(0));
        Assert.Equal("0%", DisplayFormat.Share(-0.00001));
        Assert.Equal("0.3%", DisplayFormat.Share(0.003));
        Assert.Equal("1%", DisplayFormat.Share(0.0051));
        Assert.Equal("\u22125%", DisplayFormat.Share(-0.05));
        Assert.Equal("\u2014", DisplayFormat.Share(double.NaN));
        // 符号つきの割合：丸めてから符号を決める
        Assert.Equal("0%", DisplayFormat.SignedPercent(-0.001));
        Assert.Equal("+5%", DisplayFormat.SignedPercent(0.05));
        Assert.Equal("\u22125%", DisplayFormat.SignedPercent(-0.05));
        Assert.Equal("0.0%", DisplayFormat.SignedPercent(-0.00001, 1));
    }

    [Fact]
    public void 旧の符号つきの書式は1文字も変わらない()
    {
        Assert.Equal("+5%", Fmt.SignedPct(0.05));
        Assert.Equal("−5%", Fmt.SignedPct(-0.05));
        Assert.Equal("0%", Fmt.SignedPct(-0.001));   // 丸めて 0 になる負は符号なし（"+0%;-0%" の負の零の罠）
        Assert.Equal("0%", Fmt.SignedPct(0));
        Assert.Equal("+1.23%", Fmt.SignedPct2(0.01234));
        Assert.Equal("−1.50", Fmt.Signed2(-1.5));
        Assert.Equal("0.00", Fmt.Signed2(0));
    }

    [Fact]
    public void 単位の型から決まる書式_例()
    {
        Assert.Equal("£5.3k", Fmt.Of(Unit.MoneyStock, 5300));
        Assert.Equal("£1.2k/月", Fmt.Of(Unit.MoneyPerMonth, 1200));
        Assert.Equal("£14k/年", Fmt.Of(Unit.MoneyPerYear, 14000));
        Assert.Equal("£1.2k/月", Fmt.Of(Unit.RealGdpPerMonth, 1200));
        Assert.Equal("45%", Fmt.Of(Unit.Share, 0.45));
        Assert.Equal("3.0%/年", Fmt.Of(Unit.RatePerYear, 0.03));
        Assert.Equal("0.5%/月", Fmt.Of(Unit.RatePerMonth, 0.005));
        Assert.Equal("2.5%/四半期", Fmt.Of(Unit.RatePerQuarter, 0.025));
        Assert.Equal("年GDPの45%", Fmt.Of(Unit.RatioToGdpYear, 0.45));
        Assert.Equal("500k", Fmt.Of(Unit.People, 500));
        Assert.Equal("400", Fmt.Of(Unit.Quantity, 400));
        Assert.Equal("3", Fmt.Of(Unit.Count, 3));
        Assert.Equal("£0.52", Fmt.Of(Unit.PricePerUnit, 0.523));   // 単価は £ と小数 2 桁（生産ページの積み上げ「£0.43」と同じ形）
        Assert.Equal("£31.75", Fmt.Of(Unit.PricePerUnit, 31.7499));
        Assert.Equal("£0.00", Fmt.Of(Unit.PricePerUnit, -0.001));   // 表示の桁で 0 になる負の値は符号なしの 0
        Assert.Equal("−£0.52", Fmt.Of(Unit.PricePerUnit, -0.523));
        Assert.Equal("×0.34", Fmt.Of(Unit.Multiple, 0.3412));   // 倍率は × と小数 2 桁（旧は金額の後ろの「(×0.34)」）
        Assert.Equal("×2.61", Fmt.Of(Unit.Multiple, 2.612));
        Assert.Equal("×0.00", Fmt.Of(Unit.Multiple, -0.001));   // 表示の桁で 0 になる負の値は符号なしの 0
        Assert.Equal("—", Fmt.Of(Unit.Multiple, double.NaN));
    }

    [Fact]
    public void 単位の型から決まる書式_負の零は0に直し_数でない値は印にする_桁が上がる()
    {
        Assert.Equal("0%", Fmt.Of(Unit.Share, -0.0));
        Assert.Equal("−0.1%", Fmt.Of(Unit.Share, -0.001));   // 1% 未満は小数 1 桁（A7）
        Assert.Equal("0%", Fmt.Of(Unit.Share, -0.00001));   // 表示の桁で 0 になる負の値
        Assert.Equal("−1%", Fmt.Of(Unit.Share, -0.01));
        Assert.Equal("0.3%", Fmt.Of(Unit.Share, 0.003));   // 1% 未満の割合は小数 1 桁（A7）
        Assert.Equal("0.0%/年", Fmt.Of(Unit.RatePerYear, -0.00001));
        Assert.Equal("£0", Fmt.Of(Unit.MoneyStock, -0.3));
        Assert.Equal("£0/月", Fmt.Of(Unit.MoneyPerMonth, -0.0));
        Assert.Equal("−£1", Fmt.Of(Unit.MoneyStock, -0.6));
        Assert.Equal("−10.0", Fmt.Of(Unit.Quantity, -10));
        Assert.Equal("0", Fmt.Of(Unit.Count, -0.2));
        Assert.Equal("0", Fmt.Of(Unit.Quantity, 0));   // 0 は「0」（A7）
        foreach (Unit u in Enum.GetValues<Unit>())
        {
            Assert.Equal(Fmt.NoValue, Fmt.Of(u, double.NaN));
            Assert.Equal(Fmt.NoValue, Fmt.Of(u, double.PositiveInfinity));
            Assert.Equal(Fmt.NoValue, Fmt.Of(u, double.NegativeInfinity));
        }
        // 桁の上がり（k → M）
        Assert.Equal("£9.9k", Fmt.Of(Unit.MoneyStock, 9900));
        Assert.Equal("£10k", Fmt.Of(Unit.MoneyStock, 10000));
        Assert.Equal("£1.00M", Fmt.Of(Unit.MoneyStock, 1_000_000));
        Assert.Equal("9.90k", Fmt.Of(Unit.Quantity, 9900));
        Assert.Equal("10.0k", Fmt.Of(Unit.Quantity, 10000));
        Assert.Equal("1.00M", Fmt.Of(Unit.Quantity, 1_000_000));
    }

    [Fact]
    public void 全ての単位に書式があり_数の列は印を返さない()
    {
        foreach (Unit u in Enum.GetValues<Unit>())
            Assert.NotEqual(Fmt.NoValue, Fmt.Of(u, 1.0));
    }

    /// <summary>小数点が「,」・負号が「−」・百分率の前に空きのある地域の書式でも、起動の時に揃えた書式（Fmt.NumberCulture）なら表示は変わらない。
    /// 試験は地域のデータを持たない（InvariantGlobalization）ので、書式は手で作る。</summary>
    [Fact]
    public void 小数点がコンマの地域でも表示と戦闘の行の読み取りは変わらない()
    {
        var region = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
        var nf = region.NumberFormat;
        nf.NumberDecimalSeparator = nf.PercentDecimalSeparator = nf.CurrencyDecimalSeparator = ",";
        nf.NumberGroupSeparator = nf.PercentGroupSeparator = nf.CurrencyGroupSeparator = ".";
        nf.NegativeSign = "\u2212"; nf.PercentPositivePattern = 0; nf.PercentNegativePattern = 0;
        string Show(System.Globalization.CultureInfo c)
        {
            var saved = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = c;
                double x = 1234.5, y = -0.125;
                string line = $"1800 英がプロイセンに陸戦で快勝（戦勝点+{0.104:F3}）";   // 戦闘の行は今の書式で書かれる
                return string.Join("|", $"{x:F1}", $"{y}", $"{y:P1}", $"{0.05:P0}", $"{x:N1}", Fmt.Money(x), Fmt.Money(-12.34), Fmt.Qty(0.1234), Fmt.Share(0.004), Fmt.Of(Unit.PricePerUnit, 1.5), Fmt.Of(Unit.Multiple, 0.34),
                    string.Join("/", Tidy([line, "1800 英がプロイセンに海戦で辛勝（戦勝点+0.0120）"])));
            }
            finally { System.Globalization.CultureInfo.CurrentCulture = saved; }
        }
        string want = Show(Fmt.NumberCulture(System.Globalization.CultureInfo.InvariantCulture));
        Assert.StartsWith("1234.5|-0.125|-12.5%|5%|1234.5|", want);
        Assert.EndsWith("英がプロイセンに陸戦と海戦で快勝（戦勝点+0.116）", want);
        Assert.NotEqual(want, Show(region));   // 対照：揃えない書式では変わる
        Assert.Equal(want, Show(Fmt.NumberCulture(region)));
        Assert.Equal(",", region.NumberFormat.NumberDecimalSeparator);   // 元の書式は書き換えない
    }
}
