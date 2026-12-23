using System;

namespace PriceOfBread.App;

/// <summary>ファイルを一時の名へ書き終えてから置き換える（(2219) M4）。書く途中で例外が出ても、元のファイルは残る（File.Create は元のファイルを書く前に長さ 0 にするので、途中で落ちるとスロットが黙って読めなくなった）。
/// 手本：SimFactory の助走の控え・PlayHarness の状態ファイル。</summary>
public static class AtomicFile
{
    public static string TempPath(string path) => path + ".tmp";

    /// <summary><paramref name="write"/> に一時のファイルの流れを渡す。戻ったら流れを閉じてから <paramref name="path"/> へ置き換える（上書き）。例外が出たら一時のファイルを消して投げ直す。</summary>
    public static void Write(string path, Action<System.IO.FileStream> write)
    {
        string tmp = TempPath(path);
        try
        {
            using (var fs = System.IO.File.Create(tmp)) write(fs);
            System.IO.File.Move(tmp, path, overwrite: true);
        }
        catch
        {
            try { System.IO.File.Delete(tmp); } catch (System.IO.IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }
}
