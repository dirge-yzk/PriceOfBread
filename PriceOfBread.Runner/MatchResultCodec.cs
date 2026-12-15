using System.Collections;
using System.Reflection;
using System.Text.Json;
using PriceOfBread.SimCore;

/// <summary>★試合の結果（<see cref="MatchResult"/>）の書き出しと読み戻し（2026-12-15 tool/seed-split）。
/// selfplay-seed が種1つの結果を書き、selfplay-combine が読み戻して <see cref="SelfPlayMatch.Summarize"/> へ渡す＝別々の機械で回した種を束ねる口。
/// ・形は JSON（UTF-8・字下げあり）。<b>double は IEEE 754 のビットを16桁の16進で書く</b>（"R" の10進は機械で桁数が違うことがある＝ビットで戻る形にする）。
/// ・欄は記録型の主コンストラクタの引数から反射で拾う＝<see cref="MatchResult"/>・<see cref="NationStanding"/> に欄を足しても書き漏れない。
///   知らない型の欄・コンストラクタに無い公開の欄があれば書き出しで例外にする（黙って落とさない）。読み戻しは欄の過不足を例外にする。
/// ・<c>Anomalies</c>（<see cref="SelfPlayMatch.BoundedList"/>）は件数と持っている行が違う＝両方を書いて同じ型で戻す（報告の「異常総数」が件数を読む）。
/// ・走りの条件（四半期数・金利の上書き・係数の上書き・年齢の層の数）も書く＝束ねる時に食い違いを止める。</summary>
internal static class MatchResultCodec
{
    public const string Format = "pob-matchresult/1";

    /// <summary>書き出した1つのファイル：試合の結果と、それを回した条件。</summary>
    public sealed record SeedFile(MatchResult Match, double? InterestRate, string CoefOverride, int AgeBands);

    public static void Write(Stream s, SeedFile f)
    {
        using var w = new Utf8JsonWriter(s, new JsonWriterOptions
        {
            Indented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // 日本語をそのまま読める形で書く（\uXXXX にしない）
        });
        w.WriteStartObject();
        w.WriteString("format", Format);
        w.WritePropertyName("interestRate"); WriteValue(w, typeof(double?), f.InterestRate);
        w.WriteString("coefOverride", f.CoefOverride);
        w.WriteNumber("ageBands", f.AgeBands);
        w.WritePropertyName("match"); WriteValue(w, typeof(MatchResult), f.Match);
        w.WriteEndObject();
        w.Flush();
    }

    public static SeedFile Read(Stream s)
    {
        using var doc = JsonDocument.Parse(s, new JsonDocumentOptions { MaxDepth = 64 });
        var root = doc.RootElement;
        string fmt = root.GetProperty("format").GetString() ?? "";
        if (fmt != Format) throw new InvalidDataException($"形が違う：{fmt}（読めるのは {Format}）");
        return new SeedFile(
            (MatchResult)ReadValue(root.GetProperty("match"), typeof(MatchResult))!,
            (double?)ReadValue(root.GetProperty("interestRate"), typeof(double?)),
            root.GetProperty("coefOverride").GetString() ?? "",
            root.GetProperty("ageBands").GetInt32());
    }

    public static void WriteFile(string path, SeedFile f)
    {
        using var fs = File.Create(path);
        Write(fs, f);
    }

    public static SeedFile ReadFile(string path)
    {
        using var fs = File.OpenRead(path);
        return Read(fs);
    }

    static string Hex(double d) => BitConverter.DoubleToInt64Bits(d).ToString("X16", System.Globalization.CultureInfo.InvariantCulture);

    static double FromHex(string? s)
    {
        if (s is not { Length: 16 } || !ulong.TryParse(s, System.Globalization.NumberStyles.AllowHexSpecifier, System.Globalization.CultureInfo.InvariantCulture, out ulong bits))
            throw new InvalidDataException($"double のビット（16桁の16進）でない：{s}");
        return BitConverter.Int64BitsToDouble(unchecked((long)bits));
    }

    static void WriteValue(Utf8JsonWriter w, Type declared, object? v)
    {
        if (v is null) { w.WriteNullValue(); return; }
        switch (v)
        {
            case double d: w.WriteStringValue(Hex(d)); return;
            case int i: w.WriteNumberValue(i); return;
            case long l: w.WriteNumberValue(l); return;
            case ulong ul: w.WriteNumberValue(ul); return;
            case bool b: w.WriteBooleanValue(b); return;
            case string s: w.WriteStringValue(s); return;
            case SelfPlayMatch.BoundedList bl:
                w.WriteStartObject();
                w.WriteNumber("count", bl.Count);
                w.WritePropertyName("kept");
                w.WriteStartArray();
                foreach (var x in bl) w.WriteStringValue(x);
                w.WriteEndArray();
                w.WriteEndObject();
                return;
        }
        var t = Nullable.GetUnderlyingType(declared) ?? declared;
        if (t.IsEnum) { w.WriteNumberValue(Convert.ToInt64(v, System.Globalization.CultureInfo.InvariantCulture)); return; }
        if (ElementType(t) is { } et)
        {
            w.WriteStartArray();
            foreach (var x in (IEnumerable)v) WriteValue(w, et, x);
            w.WriteEndArray();
            return;
        }
        var ctor = RecordCtor(t);
        w.WriteStartObject();
        foreach (var p in ctor.GetParameters())
        {
            w.WritePropertyName(p.Name!);
            WriteValue(w, p.ParameterType, t.GetProperty(p.Name!)!.GetValue(v));
        }
        w.WriteEndObject();
    }

    static object? ReadValue(JsonElement e, Type declared)
    {
        if (e.ValueKind == JsonValueKind.Null)
        {
            if (declared.IsValueType && Nullable.GetUnderlyingType(declared) is null) throw new InvalidDataException($"{declared.Name} に null");
            return null;
        }
        var t = Nullable.GetUnderlyingType(declared) ?? declared;
        if (t == typeof(double)) return FromHex(e.GetString());
        if (t == typeof(int)) return e.GetInt32();
        if (t == typeof(long)) return e.GetInt64();
        if (t == typeof(ulong)) return e.GetUInt64();
        if (t == typeof(bool)) return e.GetBoolean();
        if (t == typeof(string)) return e.GetString();
        if (t.IsEnum) return Enum.ToObject(t, e.GetInt64());
        if (e.ValueKind == JsonValueKind.Object && t.IsAssignableFrom(typeof(SelfPlayMatch.BoundedList)) && ElementType(t) == typeof(string))
        {
            var kept = e.GetProperty("kept").EnumerateArray().Select(x => x.GetString() ?? "").ToList();
            return SelfPlayMatch.BoundedList.Restore(kept, e.GetProperty("count").GetInt32());
        }
        if (ElementType(t) is { } et)
        {
            var items = e.EnumerateArray().Select(x => ReadValue(x, et)).ToList();
            if (t.IsArray)
            {
                var arr = Array.CreateInstance(et, items.Count);
                for (int i = 0; i < items.Count; i++) arr.SetValue(items[i], i);
                return arr;
            }
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(et))!;
            foreach (var x in items) list.Add(x);
            return list;
        }
        var ctor = RecordCtor(t);
        var ps = ctor.GetParameters();
        var names = new HashSet<string>(ps.Select(p => p.Name!));
        foreach (var prop in e.EnumerateObject())
            if (!names.Contains(prop.Name)) throw new InvalidDataException($"{t.Name} に無い欄：{prop.Name}");
        var args = new object?[ps.Length];
        for (int i = 0; i < ps.Length; i++)
        {
            if (!e.TryGetProperty(ps[i].Name!, out var pe)) throw new InvalidDataException($"{t.Name} の欄が無い：{ps[i].Name}");
            args[i] = ReadValue(pe, ps[i].ParameterType);
        }
        return ctor.Invoke(args);
    }

    /// <summary>配列と IReadOnlyList&lt;T&gt;／IList&lt;T&gt;／List&lt;T&gt; の要素の型（それ以外は null）。</summary>
    static Type? ElementType(Type t)
    {
        if (t.IsArray) return t.GetElementType();
        if (t.IsGenericType)
        {
            var g = t.GetGenericTypeDefinition();
            if (g == typeof(IReadOnlyList<>) || g == typeof(IList<>) || g == typeof(List<>)) return t.GetGenericArguments()[0];
        }
        return null;
    }

    /// <summary>記録型の主コンストラクタ（引数の最も多い公開のコンストラクタ）。公開の欄が全てその引数にあることを確かめる＝書き漏れを例外にする。</summary>
    internal static ConstructorInfo RecordCtor(Type t)
    {
        if (t.Namespace != typeof(MatchResult).Namespace || !t.IsClass)
            throw new NotSupportedException($"書き出せない型：{t.FullName}");
        var ctor = t.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
        var ps = new HashSet<string>(ctor.GetParameters().Select(p => p.Name!));
        foreach (var prop in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            if (!ps.Contains(prop.Name))
                throw new NotSupportedException($"{t.Name}.{prop.Name} がコンストラクタの引数に無い＝書き出せない（MatchResultCodec を直す）");
        return ctor;
    }
}
