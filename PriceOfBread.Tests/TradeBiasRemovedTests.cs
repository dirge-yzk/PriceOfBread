using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1839) c249tb2 財ごとの売買方針〈高く買う〉〈安く売る〉の残りを消した線の番人（台帳 A076・作者 12-12「廃止でよい」）。
/// 事前登録 measurements/m1839_20261213_prereg_tb2.txt。(1823) c245tb が SimCore の効きを消し、この線が World の口・保存の欄・画面の釦と命令・Runner の動詞を消した。
/// 期待値は〈名が無い〉こと＝エンジンの式を呼ばない。旧の盤面の試験（口に値を置いても清算・請求・AI が変わらない G1〜G3）は、口が無いので成り立たず消した＝性質は口が無いことの反射と走査へ移った。
/// 突然変異（measurements/m1839_20261213/）：M1 World に口を戻す→G1 赤・M2 App に BuyDearOn を戻す→G2 赤。</summary>
public class TradeBiasRemovedTests
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    [Fact]
    public void G1_Worldに売買方針の口も欄も無い()
    {
        Assert.Null(typeof(World).GetField("GoodTradeBias", All));
        Assert.Null(typeof(World).GetMethod("TradeBiasOf", All));
        Assert.Null(typeof(World).GetMethod("SetTradeBias", All));
        Assert.Null(typeof(Coefficients).GetField("TradeBiasStrength", All));
        Assert.Null(typeof(Coefficients).GetField("TradeCheapSellSubsidy", All));
        Assert.Null(typeof(Coefficients).GetProperty("TradeBiasStrength", All));
        Assert.Null(typeof(Coefficients).GetProperty("TradeCheapSellSubsidy", All));
        Assert.Null(typeof(UtilityAgent).GetMethod("TryTradeBias", All));
        Assert.True(typeof(World).GetFields(All).Length > 100, "World の欄の反射が空に近い");
    }

    [Fact]
    public void G2_SimCoreとAppとRunnerのソースに売買方針の名が無い()
    {
        string root = GoodIdGuardTests.RepoRoot();
        var re = new Regex(@"\b(TradeBiasOf|GoodTradeBias|SetTradeBias|BuyDearOn|SellCheapOn|ToggleBuyDear|ToggleSellCheap|OnTradeBiasChanged|_onSetBias)\b");
        var hits = new List<string>();
        var scanned = new Dictionary<string, int>();
        foreach (var proj in new[] { "PriceOfBread.SimCore", "PriceOfBread.App", "PriceOfBread.Runner" })
        {
            int n = 0;
            foreach (var f in Directory.EnumerateFiles(Path.Combine(root, proj), "*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(f);
                if (ext is not (".cs" or ".axaml")) continue;
                if (f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) || f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)) continue;
                n++;
                if (re.IsMatch(File.ReadAllText(f))) hits.Add(Path.GetFileName(f));
            }
            scanned[proj] = n;
        }
        Assert.True(scanned["PriceOfBread.SimCore"] > 100, $"走査した SimCore のファイルが {scanned["PriceOfBread.SimCore"]} 本しかない");
        Assert.True(scanned["PriceOfBread.App"] > 20, $"走査した App のファイルが {scanned["PriceOfBread.App"]} 本しかない");
        Assert.True(scanned["PriceOfBread.Runner"] >= 2, $"走査した Runner のファイルが {scanned["PriceOfBread.Runner"]} 本しかない");
        Assert.True(hits.Count == 0, "売買方針の名が戻っている：" + string.Join(",", hits));
    }
}
