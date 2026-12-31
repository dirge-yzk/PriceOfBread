using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2280) c354pm B96 マニュアルに消えた規則の語が無い。語は今の機構と違う物だけ：①緊張の押しの 18 ヶ月の待ち（Diplomacy.RaiseTension に待ちは無い）②所得税の行政力 0.75 の解禁（Government.LawPrereq は払えない請求が前提）
/// ③恐慌の引き金の平均満足度 65%（Credit は国債の評価損だけ）④上限のまま 8 四半期でデフォルト（Fiscal は未払いの月数）⑤維持費の 6 本（軍事費は 1 本）⑥与信使用率 100% の脆さ（(2426) で消した）⑦取り付けで準備が半分（退蔵の増えは準備の 0.9→0.8 まで＝約 1 割）。
/// 突然変異＝マニュアルへ消えた語を 1 つ戻す→赤。</summary>
public class ManualRetiredWordsTests
{
    private static readonly string[] Retired =
    [
        "18ヶ月", "行政力が0.75", "平均満足度が65%", "65%を割ると", "8四半期でデフォルト", "デフォルトまでn四半期", "陸軍維持費", "海軍維持費", "6本（0〜100%", "月2%", "月20%", "与信使用率", "最大で半分まで",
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
