namespace PriceOfBread.SimCore;

public sealed partial class EventLog
{
    /// <summary>Log.Add($"…") の入口。記録を切った試合（Enabled=false）では文字列を組み立てず、埋め込みの式も評価しない（式は読むだけの物に限る）。切っていない時の文字列は従来の $"…" と同じ（既定の組み立て器で同じ書式・同じ文化）。
    /// 別のファイルに置くのは、Diplomacy.cs の行番号に依る計器の鍵（SetDependency の呼び元の行）を動かさないため。</summary>
    public void Add([System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("")] ref LogLine line) { if (Enabled) _items.Add(line.Take()); }

    [System.Runtime.CompilerServices.InterpolatedStringHandler]
    public ref struct LogLine
    {
        private System.Runtime.CompilerServices.DefaultInterpolatedStringHandler _h;
        public LogLine(int literalLength, int formattedCount, EventLog log, out bool shouldAppend)
        {
            shouldAppend = log.Enabled;
            _h = shouldAppend ? new System.Runtime.CompilerServices.DefaultInterpolatedStringHandler(literalLength, formattedCount) : default;
        }
        public void AppendLiteral(string s) => _h.AppendLiteral(s);
        public void AppendFormatted<T>(T value) => _h.AppendFormatted(value);
        public void AppendFormatted<T>(T value, string? format) => _h.AppendFormatted(value, format);
        public void AppendFormatted<T>(T value, int alignment) => _h.AppendFormatted(value, alignment);
        public void AppendFormatted<T>(T value, int alignment, string? format) => _h.AppendFormatted(value, alignment, format);
        internal string Take() => _h.ToStringAndClear();
    }
}
