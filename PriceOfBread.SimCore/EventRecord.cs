namespace PriceOfBread.SimCore;

// (1635) A055：出来事の記録の型。文は下の 1 つの表（EventForms）の印つきの文から作り、国と州は参照〈役・種類・id〉の可変の並びで持つ。
// 文の字は試験 EventRecordTests が型ごとに文のリテラルと突き合わせる。年表の文言は作者 2026-11-23「一度すべて推奨で修正してください」「同盟の締結・遷都・疫病は残しましょう」の直し（uifix3 の 009db71fc・76ff6e9b6 を表へ移した）。

/// <summary>出来事の種類＝画面が分類の絵を選ぶ鍵（少ない固定の一覧・年表の行の絵と 1 対 1 でなくてよい）。</summary>
public enum EventKind : byte { War, Peace, Alliance, Territory, Dependency, Independence, Unrest, Regime, Parliament, Finance, Economy, Discovery, Disaster, Other }

/// <summary>参照の役。Actor・Target・Third・Place・Place2 は文の印（{Actor} など）に差し込む。Scope は文に印の無い〈その出来事が起きた国〉（絞り込みのため）。</summary>
public enum EventRole : byte { Actor, Target, Third, Place, Place2, Scope }

/// <summary>参照の種類。国は Power.Id、州は Region.Id（国の中の番号＝分離で振り直る。地図の座標は名で引く＝places.json の鍵）。</summary>
public enum EventRefKind : byte { Power, Region }

/// <summary>出来事の記録の参照。名は出来事の時点の写し（後の改名・併合で変わらない）。Name が null＝参照なし（国の無い世界の {SelfPower?.Name} と同じく文に何も入れない）。</summary>
public readonly struct EventRef(EventRole role, EventRefKind kind, int id, string? name)
{
    public readonly EventRole Role = role;
    public readonly EventRefKind Kind = kind;
    public readonly int Id = id;
    public readonly string? Name = name;
    public bool IsNone => Name is null;
    /// <summary>旗の鍵＝画面が旗を引く名（App の FlagIcons.Of は国の表示名で引く）。出来事の時点の名の写し。州は空。</summary>
    public string FlagKey => Kind == EventRefKind.Power ? Name ?? "" : "";

    public static EventRef Of(EventRole role, Power? p) => p is null ? new(role, EventRefKind.Power, -1, null) : new(role, EventRefKind.Power, p.Id, p.Name);
    /// <summary>文に出す名がその時の Power.Name でない国（改名の前の名・呼び手が先に取った名）。</summary>
    public static EventRef Of(EventRole role, Power? p, string name) => new(role, EventRefKind.Power, p?.Id ?? -1, name);
    public static EventRef Of(EventRole role, Region r) => new(role, EventRefKind.Region, r.Id, r.Name);
    public static EventRef Actor(Power? p) => Of(EventRole.Actor, p);
    public static EventRef Target(Power? p) => Of(EventRole.Target, p);
    public static EventRef Third(Power? p) => Of(EventRole.Third, p);
    public static EventRef Scope(Power? p) => Of(EventRole.Scope, p);
    public static EventRef Place(Region r) => Of(EventRole.Place, r);
    public static EventRef Place2(Region r) => Of(EventRole.Place2, r);
    /// <summary>国の主＝その国の Power（無ければ首都の州）＝旧の {w.SelfPower?.Name ?? w.Region.Name}。</summary>
    public static EventRef ActorOf(World w) => w.SelfPower is { } p ? Of(EventRole.Actor, p) : Of(EventRole.Actor, w.Region);
}

/// <summary>出来事の記録 1 行。Text は型と参照と値から作った文（EventLog の this[i]）。</summary>
public sealed class EventRecord(EventForm form, EventKind kind, int year, EventRef[] refs, object?[] args, string text)
{
    public readonly EventForm Form = form;
    public readonly EventKind Kind = kind;
    /// <summary>年（Plain の行は 0＝文の中にだけある）。</summary>
    public readonly int Year = year;
    public readonly EventRef[] Refs = refs;
    /// <summary>値の引数（文の {0}・{1:F2} など。書式は型の表の印が持つ）。</summary>
    public readonly object?[] Args = args;
    public readonly string Text = text;

    /// <summary>型を持たない行（App が書く行・補間の入口）＝種類はその他・参照なし。</summary>
    public static EventRecord Plain(string text) => new(EventForm.Plain, EventKind.Other, 0, [], [text], text);

    public static EventRecord Make(EventForm form, int year, EventRef[] refs, object?[] args)
    {
        // 製法の名が財の名で始まる（キニーネの単離など）時は財の名を省く＝「キニーネのキニーネの単離」と 2 度出さない（テストプレイ T16）
        var spec = form == EventForm.RecipeOvertook && args is [string good, string recipe, ..] && good.Length > 0 && recipe.StartsWith(good, StringComparison.Ordinal)
            ? EventForms.RecipeOvertookSelfNamed : EventForms.Spec(form);
        var h = new System.Runtime.CompilerServices.DefaultInterpolatedStringHandler(spec.LiteralLength, spec.HoleCount);
        foreach (var s in spec.Segments)
        {
            switch (s.Type)
            {
                case EventForms.SegType.Literal: h.AppendLiteral(s.Literal!); break;
                case EventForms.SegType.Year: h.AppendFormatted(year); break;
                case EventForms.SegType.Ref: h.AppendFormatted(NameOf(refs, s.Role)); break;
                default: h.AppendFormatted(args[s.Index], s.Format); break;
            }
        }
        string text = h.ToStringAndClear();
        int none = 0;
        foreach (var r in refs) if (r.IsNone) none++;
        var kept = refs;
        if (none > 0)
        {
            kept = new EventRef[refs.Length - none];
            int k = 0;
            foreach (var r in refs) if (!r.IsNone) kept[k++] = r;
        }
        return new EventRecord(form, spec.Kind, year, kept, args, text);
    }

    private static string? NameOf(EventRef[] refs, EventRole role)
    {
        foreach (var r in refs) if (r.Role == role) return r.Name;
        return null;
    }
}

/// <summary>文の型の鍵（表 EventForms の行と 1 対 1）。</summary>
public enum EventForm : short
{
    Plain,
    // 外交・戦争（Diplomacy.cs）
    Renamed, DependencyDefected, AllianceBroken, Submitted, WarDeclared, SuzerainJoined, SecessionWar, CivilWarBegan,
    CallDeclinedHopeless, CallDeclinedCrisis, AllyJoined, AllyJoinedChain, CallRefused, UnificationWar, AllianceFormed,
    InvadedAnnexed, InvadedSubmitted, InvasionResisted, ColonyAbsorbed, Mediated, MediationRefused, Battle,
    IndependenceMediated, CivilWarPartition, WhitePeace, IndependenceWon, RevolutionWon, CivilWarCrushed,
    Victory, VictoryColonies, TreatyPortOpened, TreatyPortShare, Vassalized, Protectorate, RegimeImposed, SuzeraintyTaken, RegionCeded,
    // 世界の締め（MultiNationSim.cs・Formations.cs）
    GovernmentFled, RumpReturned, Reabsorbed, ReabsorbedAfterWar, ReunifiedUnderRegime, ReunifiedByDemand, CanalOpenedHeld, CanalOpenedNeutral, CapitalMoved,
    // 国の中（World.LogAdd）
    Epidemic, Famine, Discovered, Bonanza, Plantation, RecipeOvertook, ArtisansRuined, UnregisteredLandmass,
    CurrencyReform, GoldSuspendedCover, GoldSuspendedFiscal, PrivilegeStripped, FactionsMerged,
    NoConfidence, PartyFounded, ManifestoKept, CrownAbolished, ShogunateToParliament, ShogunateToDirectRule, GovernanceChanged,
    CapitalRising, FactionRose, RevoltWon, RevoltCrushed, DemandsRaised, DemandsLegislated, ConcededOtherAxis, DemandsAccepted,
    RevoltSuppressed, RevoltConceded, SecessionRose,
}

/// <summary>文の型の表（1 か所）。印：{Year}＝年・{Actor}{Target}{Third}{Place}{Place2}＝参照の名・{n} と {n:書式}＝値の引数（書式は旧の $"…" と同じ字）。</summary>
public static class EventForms
{
    public static readonly (EventForm Form, EventKind Kind, string Template)[] Table =
    [
        (EventForm.Plain, EventKind.Other, "{0}"),
        (EventForm.Renamed, EventKind.Regime, "{Year} {Actor}が{Target}の成立を宣言した"),
        (EventForm.DependencyDefected, EventKind.Dependency, "{Year} {Actor}が{Target}への従属から離反した"),
        (EventForm.AllianceBroken, EventKind.Alliance, "{Year} {Actor}と{Target}の同盟が破棄（緊張{0:F0}）"),
        (EventForm.Submitted, EventKind.Dependency, "{Year} {Actor}が{Target}に屈服した"),
        (EventForm.WarDeclared, EventKind.War, "{Year} {Actor}と{Target}が開戦した"),
        (EventForm.SuzerainJoined, EventKind.War, "{Year} {Actor}が{Third}を守るため、{Target}との戦争に加わった"),
        (EventForm.SecessionWar, EventKind.Independence, "{Year} {Actor}が{Target}からの独立を宣言した（分離独立戦争）"),
        (EventForm.CivilWarBegan, EventKind.War, "{Year} {Target}で内戦が起き、{Actor}が立った"),
        (EventForm.CallDeclinedHopeless, EventKind.Alliance, "{Year} {Actor}が{Target}の参戦要請を見送り（勝ち目がない）"),
        (EventForm.CallDeclinedCrisis, EventKind.Alliance, "{Year} {Actor}が{Target}の参戦要請を見送り（国難）"),
        (EventForm.AllyJoined, EventKind.War, "{Year} {Actor}が同盟に従い、{Target}との戦争に加わった"),
        (EventForm.AllyJoinedChain, EventKind.War, "{Year} {Actor}が同盟に従い、{Target}との戦争に加わった"),
        (EventForm.CallRefused, EventKind.Alliance, "{Year} {Actor}が{Target}の参戦要請を拒否（同盟の信義に傷）"),
        (EventForm.UnificationWar, EventKind.War, "{Year} {Actor}が{0}への統一を掲げ、{Target}に宣戦した"),
        (EventForm.AllianceFormed, EventKind.Alliance, "{Year} {Actor}と{Target}が防衛同盟を結んだ"),
        (EventForm.InvadedAnnexed, EventKind.Territory, "{Year} {Actor}が{Target}を侵略し、{0}州を植民地にした"),
        (EventForm.InvadedSubmitted, EventKind.Dependency, "{Year} {Actor}が{Target}に屈服し、属国になった"),
        (EventForm.InvasionResisted, EventKind.War, "{Year} {Actor}が{Target}の侵略に抗して開戦"),
        (EventForm.ColonyAbsorbed, EventKind.Territory, "{Year} {0}は{Actor}が既に州として保有＝住民は州へ"),
        (EventForm.Mediated, EventKind.Peace, "{Year} {Third}の調停で{Actor}と{Target}が矛を収めた"),
        (EventForm.MediationRefused, EventKind.War, "{Year} {Actor}が{Target}の調停を拒んだ"),
        (EventForm.Battle, EventKind.War, "{Year} {Actor}が{Target}に{0}で{1}（戦勝点+{2:0.000}）"),
        (EventForm.IndependenceMediated, EventKind.Independence, "{Year} {Actor}の独立が確定（列強の調停・{Target}からの分離）"),
        (EventForm.CivilWarPartition, EventKind.Independence, "{Year} {Target}の内戦は膠着のまま終わり、{Actor}が残った（分断）"),
        (EventForm.WhitePeace, EventKind.Peace, "{Year} {Actor}と{Target}が白紙で講和した"),
        (EventForm.IndependenceWon, EventKind.Independence, "{Year} {Actor}の独立が確定（{Target}が分離戦に敗北）"),
        (EventForm.RevolutionWon, EventKind.Regime, "{Year} {Target}の内戦は{Actor}の勝利に終わった（革命の成就・政体の交代）"),
        (EventForm.CivilWarCrushed, EventKind.Peace, "{Year} {Target}が内戦を鎮め、{Actor}を再併合した"),
        (EventForm.Victory, EventKind.Peace, "{Year} {Actor}が{Target}に勝利し、賠償{1:F0}を得た"),
        (EventForm.VictoryColonies, EventKind.Peace, "{Year} {Actor}が{Target}に勝利し、植民地{2}州（{3}）と賠償{1:F0}を得た"),
        (EventForm.TreatyPortOpened, EventKind.Peace, "{Year} {Actor}が{Target}に条約港を開かせた（賠償{0:F0}）"),
        (EventForm.TreatyPortShare, EventKind.Territory, "{Year} {Place}に{Actor}の持分+{0:P0}（外国区分）"),
        (EventForm.Vassalized, EventKind.Dependency, "{Year} {Actor}が{Target}を属国にした"),
        (EventForm.Protectorate, EventKind.Dependency, "{Year} {Actor}が{Target}を保護国にした"),
        (EventForm.RegimeImposed, EventKind.Regime, "{Year} {Actor}が講和で{Target}の政体を改めさせた"),
        (EventForm.SuzeraintyTaken, EventKind.Dependency, "{Year} {Actor}が{Target}から{Third}の宗主権を引き継ぐ（圧勝の講和）"),
        (EventForm.RegionCeded, EventKind.Territory, "{Year} {Actor}が{Target}から{Place}を割譲させた"),
        (EventForm.GovernmentFled, EventKind.War, "{Year} {Actor}の政府は{Place}へ移った（首都{Place2}は{Target}の手に）"),
        (EventForm.RumpReturned, EventKind.Territory, "{Year} {Actor}は立ち行かず{Target}へ平和的に復帰した"),
        (EventForm.Reabsorbed, EventKind.Territory, "{Year} {Actor}は{Target}へ再併合された（以後は{Target}として続ける）"),
        (EventForm.ReabsorbedAfterWar, EventKind.Territory, "{Year} {Target}が{Actor}を再併合し、内戦の傷跡だけが残った{0}"),
        (EventForm.ReunifiedUnderRegime, EventKind.Regime, "{Year} {Actor}が{Target}を制し、{1}の下で再統一した"),
        (EventForm.ReunifiedByDemand, EventKind.Territory, "{Year} {Actor}の要求が通り、{Target}は再統一された"),
        (EventForm.CanalOpenedHeld, EventKind.Economy, "{Year} {0}が開通（{Actor}が扼す）"),
        (EventForm.CanalOpenedNeutral, EventKind.Economy, "{Year} {0}が開通（中立）"),
        (EventForm.CapitalMoved, EventKind.Regime, "{Year} {Actor}が{Place}へ都を移した"),
        (EventForm.Epidemic, EventKind.Disaster, "{Year} {Actor}の{Place}で疫病が流行し、{0:F0}人が亡くなった"),
        (EventForm.Famine, EventKind.Disaster, "{Year} {Actor}が凶作に見舞われた（収穫{0:P0}）"),
        (EventForm.Discovered, EventKind.Discovery, "{Year} {Actor}が{0}を発見"),
        (EventForm.Bonanza, EventKind.Discovery, "{Year} {Place}で{0}の大鉱脈が見つかった（{Actor}）"),
        (EventForm.Plantation, EventKind.Discovery, "{Year} {Place}で{0}の植林が始まった（{Actor}）"),
        (EventForm.RecipeOvertook, EventKind.Economy, "{Year} {Place}：{0}の{1}が{2}を上回った（旧設備の座礁）"),
        (EventForm.ArtisansRuined, EventKind.Economy, "{Year} {Place}：{0}の職人が没落（工場化）"),
        (EventForm.UnregisteredLandmass, EventKind.Other, "{Year} {Place}州はlandmass.json未登録＝IsPort=falseへ倒した（沈黙回避）"),
        (EventForm.CurrencyReform, EventKind.Finance, "{Year} {Actor}が通貨改革（新平価{0:F2}・焼却{1:F0}）"),
        (EventForm.GoldSuspendedCover, EventKind.Finance, "{Year} {Actor}が兌換停止（金本位から強制離脱・正貨準備カバー率{0:P0}<{1:P0}）"),
        (EventForm.GoldSuspendedFiscal, EventKind.Finance, "{Year} {Actor}が兌換停止（金本位から強制離脱・財政不足）"),
        (EventForm.PrivilegeStripped, EventKind.Regime, "{Year} {0}の剥離＝受益層の怒り+{1:F2}"),
        (EventForm.FactionsMerged, EventKind.Unrest, "{Year} {0}が{1}に合流した"),
        (EventForm.NoConfidence, EventKind.Parliament, "{Year} {Actor}で内閣が不信任され、繰り上げ総選挙になった"),
        (EventForm.PartyFounded, EventKind.Parliament, "{Year} {Actor}で{0}が結党した"),
        (EventForm.ManifestoKept, EventKind.Parliament, "{Year} {Actor}の与党が公約を果たした（{0}）"),
        (EventForm.CrownAbolished, EventKind.Regime, "{Year} {Actor}の議会が王冠を廃した"),
        (EventForm.ShogunateToParliament, EventKind.Regime, "{Year} {Actor}の幕府が倒れ議会が開かれた"),
        (EventForm.ShogunateToDirectRule, EventKind.Regime, "{Year} {Actor}の幕府が倒れ親政に復した"),
        (EventForm.GovernanceChanged, EventKind.Regime, "{Year} {Actor}の統治が変わった（{0}）"),
        (EventForm.CapitalRising, EventKind.Unrest, "{Year} {Actor}の首都{Place}で蜂起が起き、内戦になった"),
        (EventForm.FactionRose, EventKind.Unrest, "{Year} {Actor}で{0}が蜂起し、{Place}に拠って内戦を始めた"),
        (EventForm.RevoltWon, EventKind.Regime, "{Year} {Actor}で{0}が蜂起し政府が屈した"),
        (EventForm.RevoltCrushed, EventKind.Unrest, "{Year} {Actor}で{0}の蜂起が鎮圧された"),
        (EventForm.DemandsRaised, EventKind.Unrest, "{Year} {Actor}で{0}が要求を掲げた（{1}）"),
        (EventForm.DemandsLegislated, EventKind.Regime, "{Year} {Actor}が{0}の要求を法で受け入れた"),
        (EventForm.ConcededOtherAxis, EventKind.Regime, "{Year} {Actor}が{0}へ別の軸で譲歩した（本丸の要求は通っていない）"),
        (EventForm.DemandsAccepted, EventKind.Regime, "{Year} {Actor}が{0}の要求をのんだ"),
        (EventForm.RevoltSuppressed, EventKind.Unrest, "{Year} {Actor}が{Place}の一揆を鎮圧（死者{0:F0}）"),
        (EventForm.RevoltConceded, EventKind.Unrest, "{Year} {Actor}が{Place}の一揆に譲歩"),
        (EventForm.SecessionRose, EventKind.Independence, "{Year} {Place}が{Actor}からの独立を求めて立った（分離独立戦争）"),
    ];

    internal enum SegType : byte { Literal, Year, Ref, Arg }
    internal readonly record struct Seg(SegType Type, string? Literal, EventRole Role, int Index, string? Format);
    internal sealed record FormSpec(EventKind Kind, Seg[] Segments, int LiteralLength, int HoleCount);

    private static readonly FormSpec[] Specs = Build();

    /// <summary>RecipeOvertook の、製法の名が財の名で始まる時の文（財の名 {0} を省く。印・参照・値は表の行と同じ）。</summary>
    internal static readonly FormSpec RecipeOvertookSelfNamed = Parse(EventKind.Economy, "{Year} {Place}：{1}が{2}を上回った（旧設備の座礁）");

    internal static FormSpec Spec(EventForm form) => Specs[(int)form];

    public static EventKind KindOf(EventForm form) => Specs[(int)form].Kind;

    /// <summary>型の印に出る参照の役（Scope は印を持たない）。</summary>
    public static IEnumerable<EventRole> RolesOf(EventForm form)
    {
        foreach (var s in Specs[(int)form].Segments) if (s.Type == SegType.Ref) yield return s.Role;
    }

    /// <summary>型の印に出る値の引数の数（最大の番号＋1）。</summary>
    public static int ArgCountOf(EventForm form)
    {
        int n = 0;
        foreach (var s in Specs[(int)form].Segments) if (s.Type == SegType.Arg) n = Math.Max(n, s.Index + 1);
        return n;
    }

    private static FormSpec[] Build()
    {
        int count = Enum.GetValues<EventForm>().Length;
        if (Table.Length != count) throw new InvalidOperationException($"文の型の表の行の数 {Table.Length} が型の鍵の数 {count} と違う");
        var specs = new FormSpec[count];
        for (int i = 0; i < count; i++)
        {
            var (form, kind, tpl) = Table[i];
            if ((int)form != i) throw new InvalidOperationException($"文の型の表の {i} 行目が {form}（鍵の順と違う）");
            specs[i] = Parse(kind, tpl);
        }
        return specs;
    }

    private static FormSpec Parse(EventKind kind, string tpl)
    {
        var segs = new List<Seg>();
        int lit = 0, holes = 0, pos = 0;
        while (pos < tpl.Length)
        {
            int open = tpl.IndexOf('{', pos);
            if (open < 0) { segs.Add(new Seg(SegType.Literal, tpl[pos..], 0, 0, null)); lit += tpl.Length - pos; break; }
            if (open > pos) { segs.Add(new Seg(SegType.Literal, tpl[pos..open], 0, 0, null)); lit += open - pos; }
            int close = tpl.IndexOf('}', open);
            if (close < 0) throw new InvalidOperationException($"文の型の印が閉じていない：{tpl}");
            string mark = tpl[(open + 1)..close];
            holes++;
            if (mark == "Year") segs.Add(new Seg(SegType.Year, null, 0, 0, null));
            else if (mark.Length > 0 && char.IsAsciiDigit(mark[0]))
            {
                int colon = mark.IndexOf(':');
                int idx = int.Parse(colon < 0 ? mark : mark[..colon], System.Globalization.CultureInfo.InvariantCulture);
                segs.Add(new Seg(SegType.Arg, null, 0, idx, colon < 0 ? null : mark[(colon + 1)..]));
            }
            else if (Enum.TryParse<EventRole>(mark, out var role) && role != EventRole.Scope) segs.Add(new Seg(SegType.Ref, null, role, 0, null));
            else throw new InvalidOperationException($"文の型の印 {{{mark}}} を知らない：{tpl}");
            pos = close + 1;
        }
        return new FormSpec(kind, [.. segs], lit, holes);
    }
}
