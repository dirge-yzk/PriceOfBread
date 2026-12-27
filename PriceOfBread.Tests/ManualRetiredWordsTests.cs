using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2280) c354pm B96 マニュアルに消えた規則の語が無い。語は今の機構と違う物だけ：①緊張の押しの 18 ヶ月の待ち（Diplomacy.RaiseTension に待ちは無い）②所得税の行政力 0.75 の解禁（所得税に前提は無い）
/// ③恐慌の引き金の平均満足度 65%（Credit は国債の評価損と過熱だけ）④上限のまま 8 四半期でデフォルト（Fiscal は未払いの月数）⑤維持費の 6 本（軍事費は 1 本）⑥緊縮の時の人頭税の下限（税の法を止めるのは政治の門だけ）。
/// 突然変異＝マニュアルへ消えた語を 1 つ戻す→赤。</summary>
public class ManualRetiredWordsTests
{
    private static readonly string[] Retired =
    [
        "18ヶ月", "行政力が0.75", "平均満足度が65%", "65%を割ると", "8四半期でデフォルト", "デフォルトまでn四半期", "陸軍維持費", "海軍維持費", "6本（0〜100%", "月2%", "月20%", "下限が付き",
    ];

    [Fact]
    public void マニュアルに消えた規則の語が無い()
    {
        string path = Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.App", "マニュアル.html");
        string text = File.ReadAllText(path);
        Assert.True(text.Length > 10000, "マニュアルを読めていない");
        foreach (var w in Retired) Assert.DoesNotContain(w, text);
        Assert.Contains("軍事費・行政費・教育費・社会保障・技師の招聘", text);   // 対照：書き直した行が在る（語の消し忘れでなく、文が今の形になっている）
    }
}
