using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1364) `.Value` のラチェット（作者 2026-11-25「全て推奨でよい」）：単位つきの型（Units.cs）と暦（Calendar.cs）の**外**で `.Value` を取り出す所の数が、今の数を超えないこと。
/// 値を型の外へ取り出す所が増えるほど、単位の食い違い（月と四半期・金額と実質）がコンパイラに見えなくなる＝**増やさない**ことだけを止める。
///
/// ── 数え方 ──
/// ・母集合＝SimCore の .cs（Instruments を除く）と PriceOfBread.Display の .cs（obj と bin を除く）。Units.cs と Calendar.cs の中は数えない（型の中の取り出しは正しい置き場）。
///   Runner・App・試験は数えない。
/// ・注釈と文字列の中は数えない。`?.Value` は数える・`.HasValue`・`.ValueOrDefault` は数えない（語の切れ目で数える）。
/// ・例外の枠は作らない（今の数の表だけが猶予）。減らしたら表を下げる（＝宣言）。
/// ⚠指示の出典（D:/PoB_work/review_units/report.md の「Units と Calendar の外 594」）とは範囲が違う（出典の範囲は未確認）＝この表の数はこの定義の 1 つだけ。
/// ⚠ut の線（型の線）が同じ波で .Value を動かす＝合流が合わせた木で数え直す（2 本の基の数の和を超えたら赤）。</summary>
public class ValueCountRatchetTests
{
    private static string RepoRoot([CallerFilePath] string self = "")
        => Path.GetDirectoryName(Path.GetDirectoryName(self))!;

    private static bool IsTypeFile(string f) => Path.GetFileName(f) is "Units.cs" or "Calendar.cs";

    private static string[] SimCoreFiles()
        => ValueScan.EngineFiles(Path.Combine(RepoRoot(), "PriceOfBread.SimCore")).Where(f => !IsTypeFile(f)).ToArray();

    private static string[] DisplayFiles()
        => Directory.EnumerateFiles(Path.Combine(RepoRoot(), "PriceOfBread.Display"), "*.cs", SearchOption.AllDirectories)
            .Where(f =>
            {
                string rel = Path.GetRelativePath(Path.Combine(RepoRoot(), "PriceOfBread.Display"), f).Replace(Path.DirectorySeparatorChar, '/');
                return !rel.StartsWith("obj/", StringComparison.Ordinal) && !rel.StartsWith("bin/", StringComparison.Ordinal) && !IsTypeFile(f);
            })
            .OrderBy(f => f, StringComparer.Ordinal).ToArray();

    private static string[] InstrumentFiles()
        => Directory.EnumerateFiles(Path.Combine(RepoRoot(), "PriceOfBread.SimCore", "Instruments"), "*.cs", SearchOption.AllDirectories)
            .Where(f =>
            {
                string rel = Path.GetRelativePath(Path.Combine(RepoRoot(), "PriceOfBread.SimCore", "Instruments"), f).Replace(Path.DirectorySeparatorChar, '/');
                return !rel.StartsWith("obj/", StringComparison.Ordinal) && !rel.StartsWith("bin/", StringComparison.Ordinal);
            })
            .OrderBy(f => f, StringComparer.Ordinal).ToArray();

    // 2026-11-25 実測（基 11bfbfcd6）：SimCore 755・Display 48。
    // (1373) 計器（SimCore/Instruments）の .Value を足した（母集合の外だった＝(1369) の穴③）。今の数で固定。
    [Theory]
    [InlineData("Instruments", 392)]   // (2453) c394ins：2 か所を寄せた（InstrumentsArms.cs の RationOf 1 本へ・InstrumentsTradeskip.cs の升は組の分解）。前の注：(2451) 合流（波393）：合わせた木の実数へ取り直し（393→394＝宣言・予言の外）。基の木の実数 392＋線 c393fue の 1 か所（InstrumentsArms.cs：届いた燃料の割合 LastRation）＋線 c393sel の 1 か所（InstrumentsTradeskip.cs：升の辞書の値＝単位つきの型ではない）。次の恒等の線で 2 か所を寄せて 392 へ下げる。前の注：線 fx/supplyship：請求の計器から植民地の維持費の取り出し 1 か所を消した（394→393・台本の数え）。前の注：(2383) c376sm 項 8：実数へ（398→394）。線の木の実測 392（予言どおり）＋c376hg の InstrumentsUrx.cs の 2 か所を先に見込んだ（合わせた木の実数 394・合流が取り直す）。前の注：線 fx/merchset：商人の荷の借りと破産の表（InstrumentsMbill.cs＝mbill_s・mbilln_s・mbillc_s）が額を〈食の代金の何か月分〉へ直して書く所と、merch_s の商人の行き来の列（377→398＝宣言・合わせた木の実数）。前の注：(台帳 A179) 死んだ兵の遺産の会計の列が層の貯蓄を読み直す 1 か所（ClsEstRead・376→377＝宣言）
    // （台帳 A179 で注へ）[InlineData("Instruments", 376)]   // (2261) 合流（波350）：線 c350pc が消した InstrumentsCenter.cs の 5 か所（381→376・合わせた木の実数）
    // （合流 (2261) で注へ）[InlineData("Instruments", 381)]   // (2217) 合わせた木で数え直して実数へ下げた（前から緩んでいた分を締めた）。(1483) c161pc0：InstrumentsPricecost.cs の取り出し 1 か所（子の労働の割合）。(1472) c159fin：InstrumentsInvfin.cs の取り出し 5 か所（貯蓄・外資の残高・対外資産・与信残高・貸出の率）＝事前登録の予言どおり。(1414) c151wr 項 8：trrail の国の中の買いの罠の州の貯蓄（investor.Savings.Value）の 1 か所
    [InlineData("SimCore", 638)]   // 線 fx/waterbudget：使えるお金の式（World.SpendableRevenueOf）の歳入の取り出しが 2→1（639→638＝宣言・線の木を同じ数え方の台本で数えた）
    // （上の線で注へ）[InlineData("SimCore", 639)]   // (2379) c375pu 項 4：実数へ下げた（649→639）＝前の波の実数は 638（推測ではなく基の木で CapitalMarket の .Value を数えて 31＋項 1 の信用の純関数への移しで +1＝32）。この線の木の実測 639。lf と合わせた木で数え直す
    // （(2379) で注へ）[InlineData("SimCore", 649)]   // (2307) c360mr：在庫のうち商人の物の割合（Market.MerchantShare）を量へ掛ける所と 0〜1 の見張り（643→649＝宣言・合わせた木の実数）
    // （(2307) で注へ）[InlineData("SimCore", 643)]   // (2278) c354ck：州の付け替えの裏返し 2 か所を型のまま引く形へ（−2）・中核の人の数え Diplomacy.CoreHeads（＋1）＝自分の行の増減を消した実数
    // （(2278) で注へ）[InlineData("SimCore", 644)]   // (2269) c352fi：束 ident の +1（Government の強制の段 MilitaryStage(w.MilitarySpending.Value)・World.RefreshSubsidies の p.SubsidyRate.Value ほか＝SimCore 全体の実数 643→644・予言の外＝結果の後の取り直し）
    // （(2269) で注へ）[InlineData("SimCore", 643)]   // (2262) c351ft：消した AI の輸入の床（SelfPlay・NominalGdpPerMonth の取り出し）の 1 か所（644→643・予言どおり・★(764)）
    // （(2262) で注へ）[InlineData("SimCore", 644)]   // (2261) 合流（波350）：線 c350fm の 1 か所（643→644・合わせた木の実数＝宣言）
    // （合流 (2261) で注へ）[InlineData("SimCore", 643)]   // (2217) 合わせた木で数え直して実数へ下げた（前から緩んでいた分を締めた）。(1484) c161ob：OpeningBake.cs を消した 3 か所（−3＝貯蓄の書き出し 1・埋め込みの表の Lazy の取り出し 2）。(1471) c159ml：SelfPlay の移民制限法の旧の枝 2 つの 3 か所（−3）。(1455) c157hb：Territory.ReceiveScale の旧の枝の 1 か所（−1）。(1408) c150wz 項 5：IndInvestmentFrac を Close へ（−1）
   // (1380) c146rf 束 1：758−6（A2-09 −4・R08 −1・A1-08 −1）＝予言（−7）より 1 多い＝PlayText の 1 か所は補間の文字列の中で元から数えられていなかった。(1369) 合わせた木で数え直した＝wr の基 755＋ut (1363) の +3（PoliticalQuantities.cs の Toward の多重定義 2・Parliament.cs:335 の 1）＝予言どおり（★(764)）
    [InlineData("Display", 39)]   // 線 fx/supplyship：予算の表の〈植民地の維持〉の行の 1 か所を消した（40→39・台本の数え）。前の注：(2261) 合流（波350）：線 c350fm が消した 1 か所（41→40・合わせた木の実数）
    // （合流 (2261) で注へ）[InlineData("Display", 41)]   // (2217) 合わせた木で数え直して実数へ下げた（前から緩んでいた分を締めた）。画面の枝 12-15：ProductionFlow の加工先の辞書の取り出し 2 か所を分解へ（−2）・一番足りない投入の配給率 1 か所（＋1）
    public void Valueの取り出しは型の外で増やさない(string place, int baseline)
    {
        var files = place == "SimCore" ? SimCoreFiles() : place == "Instruments" ? InstrumentFiles() : DisplayFiles();
        Assert.True(files.Length >= 10, $"{place} の .cs が少ない（{files.Length}）＝走査が空");
        int n = files.Sum(f => ValueScan.CountValue(File.ReadAllText(f)));
        Assert.True(n <= baseline,
            $"{place} の .Value が {n} か所（表 {baseline}）＝増えている。単位つきの型の中（Units.cs・Calendar.cs）へ取り出しを寄せるか、型のまま渡すこと。減らしたら表を下げる。");
    }

    /// <summary>自己試験：`?.Value` は数える・`.HasValue`・`.ValueOrDefault`・注釈と文字列の中は数えない。
    /// 突然変異「ValueScan.CountValue の Strip を外す」で赤。期待は手のリテラル。</summary>
    [Fact]
    public void M11_Valueの数え方は注釈と文字列と別の語を数えない()
    {
        Assert.Equal(2, ValueScan.CountValue("var a = w.Tax.Value + b?.Value;"));
        Assert.Equal(0, ValueScan.CountValue("var a = x.HasValue || y.ValueOrDefault > 0; // z.Value"));
        Assert.Equal(0, ValueScan.CountValue("var s = \"w.Tax.Value\"; /* q.Value */"));
        Assert.Equal(1, ValueScan.CountValue("/* a.Value\n b.Value */ c.Value"));
    }
}
