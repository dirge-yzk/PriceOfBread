using System;
using System.Collections.Generic;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace PriceOfBread.App.Controls;

/// <summary>日本語の長い文を、こちらで行に組んで出す添付の値（作者指摘 2026-11-23「国家選択で変なところで改行」）。
/// Avalonia の折り返しは、かなと漢字の続きを途中で折れない 1 語として扱って早く折ったり、印（幅ゼロの空白・単語結合子）を無視して
/// 数字の途中や「。」の前で折ったりする。そこで、実際の字体で幅を測りながら行を詰め、改行を自分で入れる（TextBlock は折り返さない）。
/// 折る単位＝1 字。ただし英数字の連なりは 1 単位（数を割らない）・行頭禁止の字（句読点・閉じかっこ・小さいかな・長音）は前の単位に付ける・
/// 開きかっこは次の単位に付ける。使い方＝TextBlock の <c>Text</c> の代わりに <c>ctl:JaWrap.Text="{Binding …}"</c>。</summary>
public static class JaWrap
{
    public static readonly AttachedProperty<string?> TextProperty = AvaloniaProperty.RegisterAttached<TextBlock, string?>("Text", typeof(JaWrap));
    public static string? GetText(TextBlock t) => t.GetValue(TextProperty);
    public static void SetText(TextBlock t, string? v) => t.SetValue(TextProperty, v);

    static JaWrap()
    {
        TextProperty.Changed.AddClassHandler<TextBlock>((tb, _) => { Hook(tb); Rewrap(tb); });
    }

    private static readonly HashSet<TextBlock> Hooked = new();

    private static void Hook(TextBlock tb)
    {
        if (!Hooked.Add(tb)) return;
        tb.TextWrapping = TextWrapping.NoWrap;
        tb.SizeChanged += (_, e) => { if (Math.Abs(e.NewSize.Width - e.PreviousSize.Width) > 0.5) Rewrap(tb); };
        tb.DetachedFromVisualTree += (_, _) => Hooked.Remove(tb);
    }

    private const string NoBreakBefore = "、。，．・：；？！）」』】〕〉》’”ー〜ぁぃぅぇぉっゃゅょゎァィゥェォッャュョヮヵヶ％)]}.,:;!?";
    private const string NoBreakAfter = "（「『【〔〈《‘“([{";

    /// <summary>折る単位へ割る（番人から直接見る）。英数字の連なりは 1 単位・行頭禁止の字は前へ・開きかっこは次へ付ける。</summary>
    public static List<string> Units(string s)
    {
        var units = new List<string>();
        var cur = new StringBuilder();
        bool glueNext = false;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            bool latin = c < 0x80 && c != ' ';
            bool prevLatin = i > 0 && s[i - 1] < 0x80 && s[i - 1] != ' ';
            bool attach = cur.Length > 0 && (glueNext || NoBreakBefore.IndexOf(c) >= 0 || (latin && prevLatin) || char.IsLowSurrogate(c));
            if (!attach && cur.Length > 0) { units.Add(cur.ToString()); cur.Clear(); }
            cur.Append(c);
            glueNext = NoBreakAfter.IndexOf(c) >= 0;
        }
        if (cur.Length > 0) units.Add(cur.ToString());
        return units;
    }

    /// <summary>行に組む（番人から直接見る）。<paramref name="width"/>＝行の幅・<paramref name="measure"/>＝文の幅を測る関数。</summary>
    public static string Lay(string s, double width, Func<string, double> measure)
    {
        if (!(width > 0)) return s;
        var sb = new StringBuilder(s.Length + 16);
        foreach (var para in s.Split('\n'))
        {
            if (sb.Length > 0) sb.Append('\n');
            var line = new StringBuilder();
            foreach (var u in Units(para))
            {
                if (line.Length > 0 && measure(line + u) > width) { sb.Append(line).Append('\n'); line.Clear(); }
                line.Append(u);
            }
            sb.Append(line);
        }
        return sb.ToString();
    }

    private static void Rewrap(TextBlock tb)
    {
        string? text = GetText(tb);
        if (string.IsNullOrEmpty(text)) { tb.Text = text; return; }
        double w = tb.Bounds.Width - tb.Padding.Left - tb.Padding.Right;
        if (!(w > 0)) { tb.Text = text; return; }   // まだ幅が無い＝並べた後の SizeChanged で組み直す
        var face = new Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight);
        double size = tb.FontSize;
        tb.Text = Lay(text, w - 1, t => { using var lay = new TextLayout(t, face, size, null); return lay.WidthIncludingTrailingWhitespace; });
    }
}
