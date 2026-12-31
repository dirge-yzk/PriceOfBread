namespace PriceOfBread.SimCore.Display;

/// <summary>階級の表の 1 行（全国の同じ階級の POP を集約した物）。割合は 0〜1・人数は千人。吹き出しの文は本体の目録の側で組む（書式は <see cref="DisplayFormat"/>）。</summary>
public sealed record ClassLine(int ClassId, string Name, int Layer, double Size, double Share, double Unemployed, double UnempRate,
    double Militancy, double Literacy, double LeanNone, double LeanConservative, double LeanLiberal, double LeanSocialist,
    string Tip, string? MilitancyTip, string Privileges, string? PrivilegeTip, string? LayerTip, double Discontent = 0, string? DiscontentTip = null,
    LaborSupply.TimeUse? Time = null);   // (2414) c384led Time＝時間の帳（労働の財を売らない階級は null＝帯を出さない）

/// <summary>州の表の 1 行。割合は 0〜1・人数は千人。<see cref="Rule"/>＝支配度の 4 区分（国家・在地・外国・無統治）。</summary>
public sealed record RegionLine(string Name, double Population, double Unemployed, double FoodFill, double HousingFill, bool HousingShown, IReadOnlyList<(string Name, double Share)> Rule, bool IsPort, double PortCapacity, double RailTrack);

/// <summary>文化・宗教の構成の 1 行（州のラベルを州人口で加重した合計）。</summary>
public sealed record CompositionLine(string Name, double Population, double Share);

/// <summary>年齢の層の人数（千人・下の層から上の層の順）。<see cref="Labels"/>＝層の名前（0／1〜5／…／71以上）。</summary>
public sealed record AgePyramid(IReadOnlyList<string> Labels, IReadOnlyList<double> Male, IReadOnlyList<double> Female)
{
    public static AgePyramid Empty { get; } = new([], [], []);
}

/// <summary>出生と死の標本（累積の出生と死亡・人口・出産可能な女性）。年に 1 回の差分から粗出生率・粗死亡率・合計出生率の代理を出す。</summary>
public sealed record DemographyStock(double BirthsCum, double DeathsCum, double Population, double FertileWomen);

/// <summary>人口ページの表（設計 §3-3）。階級（特権つき）・州・宗教・文化・年齢の層。
/// 値は旧 App の POP タブ（<c>Refresh</c> の階級の行・<c>BuildComposition</c>・地図の州ホバー・特権の語）を本体の目録へ移した物＝式は同じ。
/// 盤面は読むだけ・状態を持たない。</summary>
public static class PopTables
{
    private static readonly string[] PartyNames = ["保守党", "自由党", "社会党"];

    /// <summary>議会（議席）が法に効く政体か（議席が無い段階では支持政党を出さない＝法の効きと同じ判定）。</summary>
    private static bool HasParliament(World w)
        => w.ParliamentEnabled && w.Polity is Polity.ConstitutionalMonarchy or Polity.Republic && (w.PartySeats[0] + w.PartySeats[1] + w.PartySeats[2]) > 0.005;

    /// <summary>POP の人数を保守・自由・社会の 3 族へ配る（単位＝千人）。政治意識のある人数 Size×Consciousness を族比で割る＝残りが「なし」。
    /// 族への写像と、族が全く無いときの退避（＝保守）は議会の得票の計算と同じ。</summary>
    private static (double Cons, double Lib, double Soc) IdeologyHeads(Pop p)
    {
        double pc = 0, pl = 0, ps = 0;
        for (int i = 0; i < Ideologies.Count; i++)
        {
            int fam = PoliticalQuantities.FamilyOf(i);
            if (fam == 0) pc += p.IdeologyShares[i]; else if (fam == 1) pl += p.IdeologyShares[i]; else ps += p.IdeologyShares[i];
        }
        double sm = pc + pl + ps; if (sm < 1e-9) { pc = 1; sm = 1; }
        double aware = p.Size * Math.Clamp(p.Consciousness, 0, 1);
        return (aware * pc / sm, aware * pl / sm, aware * ps / sm);
    }

    // ===== 特権の語（階級の表の特権の列）=====

    /// <summary>特権 k の残高を決めている根拠の 1 行「題名:現在の段」＝<see cref="Privileges.Degree"/> の分岐をそのまま映す。段の名前は法の表と同じ。
    /// null＝根拠が法でも政体でもない腕＝行そのものを出さない（嘘の根拠を書かない）。</summary>
    private static string? PrivilegeSourceLine(World w, int kind)
    {
        var c = w.Coef;
        if (kind == Privileges.TaxExemption)   // 身分制免税だけは法の表に行が無い＝政体が決める
            return "政体：" + PlayText.PolityRegimeJa(w.Polity);
        string? title = kind switch
        {
            Privileges.Tithe => "国教",
            Privileges.VestedOffice => "官僚制度",
            Privileges.Seigneurial => "農奴解放",
            Privileges.Monopoly => "独占禁止",
            _ => null,
        };
        if (title is null) return null;
        var def = LawCatalog.All.FirstOrDefault(l => l.Name == title);
        return def is null ? title : title + ":" + def.StageName(def.Current(w));
    }

    /// <summary>特権 k を実際に受ける階級の名前（POP の階級名と同じ文字列）。</summary>
    private static string PrivilegeBeneficiaries(World w, int kind)
    {
        string s = "";
        for (int cls = 0; cls < PopClass.Count; cls++)
        {
            if (!Privileges.HeldBy(kind, cls)) continue;
            foreach (var p in w.AllPops())
                if (p.ClassId == cls && p.ClassName.Length > 0) { s += (s.Length == 0 ? "" : "・") + p.ClassName; break; }
        }
        return s;
    }

    /// <summary>その階級が持ちうる特権（保有の語の並びと、全ての特権の吹き出しの文）。機構が休眠の特権は並べない。</summary>
    private static (string Held, string? Tip) PrivilegeCells(World w, int classId)
    {
        var held = new List<string>(); var tips = new List<string>();
        for (int k = 0; k < Privileges.Count; k++)
        {
            if (!Privileges.HeldBy(k, classId) || !Privileges.Enabled(w.Coef, k)) continue;
            double deg = Privileges.Degree(w, w.Coef, k);
            if (deg > 0) held.Add(Privileges.Names[k]);   // NaN は保有でない側へ落ちる
            string tip = Privileges.Names[k];
            if (PrivilegeSourceLine(w, k) is { } src) tip += "\n" + src;
            tip += "\n残高：" + (!(deg >= 0) ? "—" : DisplayFormat.Share(deg));   // 否定形＝NaN は「—」
            string ben = PrivilegeBeneficiaries(w, k);
            if (ben.Length > 0) tip += "\n受益：" + ben;
            tips.Add(tip);
        }
        return (held.Count == 0 ? "なし" : string.Join("　", held), tips.Count == 0 ? null : string.Join("\n\n", tips));
    }

    // ===== 階級の表 =====

    /// <summary>POP の失業の率（兵士の〈失業〉＝給与の未払いの割合は失業に数えない＝0）。階級の表・州の表・吹き出しが読む唯一の取り出し口。</summary>
    private static double UnempRateOf(Pop p) => p.IsSoldier ? 0.0 : p.UnemploymentRate.Value;

    /// <summary>(2414) c384led 階級の時間の帳＝同じ階級の POP の時間を、層の人数×その人の割合で重みを付けて平均した物。1 つも労働を売る POP が無ければ null。</summary>
    private static LaborSupply.TimeUse? ClassTime(World w, List<(Region Rg, Pop P)> members)
    {
        var sum = new LaborSupply.WeekTime[5]; var wt = new double[5]; double size = 0; bool any = false;
        foreach (var (rg, p) in members)
        {
            var t = LaborSupply.TimeUseOf(w, rg, p);
            if (t is null) continue;
            any = true; size += p.Size;
            var ts = new[] { t.ManWork, t.ManOld, t.WomanWork, t.WomanOld, t.Child };
            var sh = new[] { t.ManWorkShare, t.ManOldShare, t.WomanWorkShare, t.WomanOldShare, t.ChildShare };
            for (int k = 0; k < 5; k++) { double h = p.Size * sh[k]; sum[k] += ts[k] * h; wt[k] += h; }
        }
        if (!any || !(size > 1e-9)) return null;
        var m = new LaborSupply.WeekTime[5];
        for (int k = 0; k < 5; k++) m[k] = wt[k] > 1e-12 ? sum[k] * (1.0 / wt[k]) : default;
        return new LaborSupply.TimeUse(m[0], m[1], m[2], m[3], m[4], wt[0] / size, wt[1] / size, wt[2] / size, wt[3] / size, wt[4] / size);
    }

    /// <summary>(2414) c384led 時間の棒（満ちる長さ＝起きている 112 時間）＝雇われ（青）・自営（赤）・家事と自給（黒系）・学校（緑）・仕事なし（灰）。休みは塗らずに残す。帯の無い階級は空の棒。</summary>
    public static BarCell TimeBar(LaborSupply.WeekTime? t)
        => t is not { } x ? new BarCell([], 0.0)
            : new BarCell([(x.Employed, BarInk.Good), (x.SelfEmployed, BarInk.Bad), (x.Unpaid, BarInk.Disorder), (x.School, BarInk.Done), (x.Idle, BarInk.Empty)], LaborSupply.AwakeWeekHours);

    private static string Hours(double h) => h.ToString("0", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>階級の行の詳細（吹き出し）の男・女・子の 3 行。見出しは 雇われ・自営・家事と自給・学校・仕事なし・休み だけ（数は週の時間）。</summary>
    private static string TimeTip(LaborSupply.TimeUse t)
    {
        string s = "";
        foreach (var (who, x) in new[] { ("男", t.Men), ("女", t.Women), ("子", t.Child) })
            s += $"\n{who}　雇われ {Hours(x.Employed)}　自営 {Hours(x.SelfEmployed)}　家事と自給 {Hours(x.Unpaid)}　学校 {Hours(x.School)}　仕事なし {Hours(x.Idle)}　休み {Hours(x.Rest)}";
        return s;
    }

    /// <summary>全国の同じ階級の POP を集約した行（階級は最初に現れた順・層ごとにまとめる）。</summary>
    public static IReadOnlyList<ClassLine> ClassLines(World w)
    {
        var order = new List<int>();
        var agg = new Dictionary<int, List<(Region Rg, Pop P)>>();
        foreach (var rg in w.Regions)
        {
            foreach (var p in rg.Pops)
            {
                if (!agg.TryGetValue(p.ClassId, out var l)) { agg[p.ClassId] = l = new(); order.Add(p.ClassId); }
                l.Add((rg, p));
            }
        }
        double popTotal = 0;
        foreach (var rp in w.AllPops()) popTotal += rp.Size;
        bool parliamentActive = HasParliament(w);
        var lit = PlayText.ClassLayerMeans(w, p => p.Literacy); var mil = PlayText.ClassLayerMeans(w, p => p.Militancy);
        string? LayerTip(int layer)
        {
            string name = PlayText.ClassLayerNames[layer], s = "";
            foreach (var (label, rows) in new (string Label, List<(string Layer, double Mean)> Rows)[] { ("識字率", lit), ("闘争度", mil) })
                foreach (var (ly, mean) in rows)
                    if (ly == name) s += (s.Length == 0 ? "" : "\n") + $"{label}　{DisplayFormat.Share(mean)}";
            return s.Length == 0 ? null : s;
        }

        // 不満度（階級ごと）＝ヘッダーの不満度と同じ式（Politics.Discontent）を階級の POP の人口加重で平均する
        var lines = new List<ClassLine>();
        bool milWar = Politics.ConscriptWarNow(w);
        var milArgs = w.Regions.ToDictionary(r => r, r => Politics.MilitancyRegionArgs(w, r, milWar));   // (2427) 闘争度の目標の州ごとの引数
        foreach (int cid in order)
        {
            var members = agg[cid];
            var first = members[0].P;
            if (!(members.Sum(m => m.P.Size) > 1e-9)) continue;   // 人数 0 の階級は行にしない（不満度などが 0% に見える）
            double size = 0, sav = 0, earned = 0, milW = 0, disW = 0, litW = 0, femW = 0, childW = 0, oldW = 0, unempW = 0, seekW = 0;
            double leanC = 0, leanL = 0, leanS = 0;
            double mLoss = 0, mFamine = 0;
            double milTgtW = 0, livRefW = 0, livNowW = 0;   // 闘争度の向かう先・不満度の元（慣れた暮らしと今の暮らし）＝人口加重
            double debt = 0;
            foreach (var (rg, p) in members)
            {
                size += p.Size; sav += p.Savings.Value; earned += p.EarnedPerMonth.Value; debt += p.Debt.Value;
                milW += p.Militancy * p.Size;
                disW += Politics.Discontent(w, w.Coef, p) * p.Size; litW += p.Literacy * p.Size;
                double a20 = p.AgeShare(20, double.PositiveInfinity);   // 女性比＝20歳以上のうちの女性・子供比＝15歳未満・老年比＝60歳以上
                femW += (a20 > 1e-300 ? p.AgeShare(20, double.PositiveInfinity, 1) / a20 : 0) * p.Size; childW += p.AgeShare(0, 15) * p.Size; oldW += p.AgeShare(60, double.PositiveInfinity) * p.Size;
                unempW += UnempRateOf(p) * p.Size;   // 兵士の〈失業〉＝給与の未払いの割合＝失業者に数えない
                if (!p.IsSoldier) seekW += LaborSupply.JobSeekers(rg, p, w.Coef, UnempRateOf(p));   // (2414) c384led 失業者＝働きに出る人×率（失業保険と同じ数え方）
                var (rIncl, rForeign, rConscript) = milArgs[rg];
                var (loss, famine) = Politics.MilitancyTargetTerms(w, w.Coef, p, rIncl, rForeign, rConscript);   // (2427) 内訳は今の盤面で Politics.Step と同じ関数を呼ぶ
                mLoss += loss * p.Size; mFamine += famine * p.Size;
                milTgtW += PoliticalQuantities.Clamp01(loss + famine) * p.Size;   // POP ごとの目標＝Politics.Step と同じ和と同じ切り詰め（平均してから切ると和が目標を超える）
                livRefW += (p.LivingRef < 0 ? p.NeedFill : p.LivingRef) * p.Size; livNowW += p.NeedFill * p.Size;   // Politics.LivingWant の 2 項
                var (headC, headL, headS) = IdeologyHeads(p);
                leanC += headC; leanL += headL; leanS += headS;
            }
            double inv = size > 1e-9 ? 1.0 / size : 0;
            double milAvg = milW * inv, litAvg = litW * inv, fem = femW * inv, child = childW * inv, old = oldW * inv, unemp = unempW * inv;
            string party = first.Closed ? "保守党" : first.IsModernElite ? "自由党" : "社会党";   // 支持政党＝利益ブロック
            string tip = first.ClassName
                       + $"\n所得：{DisplayFormat.Money(earned)}　貯蓄：{DisplayFormat.Money(sav)}　借金：{DisplayFormat.Money(debt)}";
            foreach (var (rg, p) in members.Where(m => m.P.Size > 0.5).OrderByDescending(m => m.P.Size))
            {
                double un = p.IsSoldier ? 0 : LaborSupply.JobSeekers(rg, p, w.Coef, UnempRateOf(p));
                tip += $"\n{rg.Name}：{DisplayFormat.PopK(p.Size)}" + (un > 0.5 ? $"（失業{DisplayFormat.PopK(un)}）" : "");
            }
            tip += $"\n女性：{DisplayFormat.Share(fem)}　子供：{DisplayFormat.Share(child)}　老年：{DisplayFormat.Share(old)}"
                 + $"\n失業率：{DisplayFormat.Share(unemp)}" + (parliamentActive ? $"　支持政党：{party}" : "");
            var timeUse = ClassTime(w, members);   // (2414) c384led
            if (timeUse is not null) tip += TimeTip(timeUse);
            // 闘争度の要因内訳（全国 size 加重の各寄与・多い順・0.5% 未満は省略）。頭の 1 行＝今の値と向かう先（2026-12-06 作者「向かう先がパーセントで見える」）
            var milb = new List<(string Label, double V)>
            {
                (PlayText.MilitancyPartNames[0], mLoss * inv), (PlayText.MilitancyPartNames[1], mFamine * inv),
            };
            string? milTip = $"闘争度 {DisplayFormat.Share(milAvg)}（向かう先 {DisplayFormat.Share(milTgtW * inv)}）";
            foreach (var (label, v) in milb.Where(x => x.V > 0.005).OrderByDescending(x => x.V))
            {
                milTip = (milTip is null ? "" : milTip + "\n") + $"・{label}:+{DisplayFormat.Share(v)}";
            }
            double leanNone = Math.Max(0, size - (leanC + leanL + leanS));   // 差で取る＝4 列の合計は常に規模と一致する
            var (held, privTip) = PrivilegeCells(w, cid);
            int layer = PlayText.ClassLayerOf(first);
            lines.Add(new ClassLine(cid, first.ClassName, layer, size, popTotal > 1e-9 ? size / popTotal : 0, seekW, unemp,
                milAvg, litAvg, leanNone * inv, leanC * inv, leanL * inv, leanS * inv, tip, milTip, held, privTip, LayerTip(layer), disW * inv,
                $"不満度 {DisplayFormat.Share(disW * inv)}\n慣れた暮らし {DisplayFormat.Share(livRefW * inv)}\n今の暮らし {DisplayFormat.Share(livNowW * inv)}", timeUse));   // 不満度＝慣れた暮らしから今の暮らしへの落ち（Politics.Discontent・2026-12-06 作者「不満度は以前出ていた」）
        }
        return lines.Select((l, i) => (l, i)).OrderBy(t => t.l.Layer).ThenBy(t => t.i).Select(t => t.l).ToList();   // 層ごとにまとめる（層の中は最初に現れた順）
    }

    /// <summary>階級の表の既定の形（増減の矢印を添えない）。目録の一覧と問題の一覧・ピン留めが読む。画面は <see cref="Classes"/> に矢印の関数を渡して使う（行の鍵と列は同じ）。</summary>
    public static Table<ClassLine> ClassesPlain { get; } = Classes();

    /// <summary>階級の表（2026-11-11 作者指示）：規模（人数(構成比)）・失業者（人数(失業率)＋増減の矢印）・不満度・闘争度（増減の矢印）・識字率・特権。
    /// 支持政党の列は政治の側にある＝ここには置かない。<paramref name="arrow"/>＝列の鍵（unemployed・discontent・militancy）ごとの増減の矢印（無ければ添えない）。</summary>
    public static Table<ClassLine> Classes(Func<ClassLine, string, string>? arrow = null)
        => new("pop.classes", "階級", Page.Population, (_, w) => ClassLines(w), l => "class." + l.ClassId, l => l.Name,
        [
            Col.Text<ClassLine>("name", "階級", l => l.Name, l => l.Tip),
            Col.Text<ClassLine>("size", "規模", l => $"{DisplayFormat.PopK(l.Size)}（{DisplayFormat.Share(l.Share)}）"),
            Col.Text<ClassLine>("unemployed", "失業者", l => { string a = arrow?.Invoke(l, "unemployed") ?? ""; return l.UnempRate > 0.005 ? $"{DisplayFormat.PopK(l.Unemployed)}（{DisplayFormat.Share(l.UnempRate)}）{a}" : "—"; }),   // 丸めて 0% の階級は「—」。矢印の差分は表示の有無に依らず全階級で採る
            Col.Bar<ClassLine>("time", "時間", l => TimeBar(l.Time?.Mean)),   // (2414) c384led 時間の帳（10 歳以上の平均）
            Col.Text<ClassLine>("discontent", "不満度", l => $"{DisplayFormat.Share(l.Discontent)}{arrow?.Invoke(l, "discontent")}", l => l.DiscontentTip),
            Col.Text<ClassLine>("militancy", "闘争度", l => $"{DisplayFormat.Share(l.Militancy)}{arrow?.Invoke(l, "militancy")}", l => l.MilitancyTip),
            Col.Number<ClassLine>("literacy", "識字率", Unit.Share, l => l.Literacy),
            Col.Text<ClassLine>("privileges", "特権", l => l.Privileges, l => l.PrivilegeTip),
        ], l => PlayText.ClassLayerNames[l.Layer], l => l.LayerTip);

    // ===== 州の表 =====

    /// <summary>支配度の 4 区分の名と色の組の名（唯一の定義）。POP の州の表・州の窓・部品の見本が全てここを読む（色の組は App.axaml の RuleStateBrush ほか）。</summary>
    public const string RuleStateName = "国家", RuleLocalName = "在地勢力", RuleForeignName = "外国勢力", RuleUngovernedName = "無統治", RulePalette = "rule";

    /// <summary>支配度の 4 区分（国家・在地・外国・無統治）。区分は州ごとに毎四半期 Politics.StepRuleShares が目標へ寄せる live な量＝そのまま出す（0% は 0% と出す）。
    /// 4 要素でない州だけ、国家＝支配度・残りは無統治。</summary>
    public static IReadOnlyList<(string Name, double Share)> RuleParts(Region rg)
    {
        double dom, loc = 0, foreign = 0, ungov = 0;
        if (rg.Rule.Length == 4)
        {
            double s0 = rg.Rule[0], s1 = rg.Rule[1], s2 = rg.Rule[2], s3 = rg.Rule[3];
            if (!(s0 > 0)) s0 = 0;   // ⚠Math.Clamp は NaN を落とさない＝否定形で書く
            if (!(s1 > 0)) s1 = 0;
            if (!(s2 > 0)) s2 = 0;
            if (!(s3 > 0)) s3 = 0;
            double sAll = s0 + s1 + s2 + s3;
            if (sAll > 1e-9) { dom = s0 / sAll; loc = s1 / sAll; foreign = s2 / sAll; ungov = s3 / sAll; }
            else { dom = 0; ungov = 1.0; }
        }
        else
        {
            dom = rg.Dominance;
            if (!(dom > 0)) dom = 0; else if (!(dom < 1)) dom = 1;
            ungov = 1.0 - dom;
        }
        return [(RuleStateName, dom), (RuleLocalName, loc), (RuleForeignName, foreign), (RuleUngovernedName, ungov)];
    }

    /// <summary>自国の稼働中の州（人口の降順）。</summary>
    public static IReadOnlyList<RegionLine> RegionLines(World w)
    {
        var lines = new List<RegionLine>();
        foreach (var rg in w.Regions)
        {
            double un = 0;
            foreach (var p in rg.Pops) if (!p.IsSoldier) un += LaborSupply.JobSeekers(rg, p, w.Coef, UnempRateOf(p));   // 兵士の〈失業〉＝給与の未払いの割合＝失業者に数えない・(2414) c384led 働きに出る人×率
            lines.Add(new RegionLine(rg.Name, rg.SumPopulation(), un, rg.FoodFill, rg.HousingFill, w.Coef.HousingNeedPerUrban > 0, RuleParts(rg), rg.IsPort, rg.PortCapacity, rg.RailTrack));
        }
        return lines.Select((l, i) => (l, i)).OrderByDescending(t => t.l.Population).ThenBy(t => t.i).Select(t => t.l).ToList();
    }

    /// <summary>州の表（人口・失業者・主食と住居の充足・支配度の 4 区分・港の容量）。</summary>
    public static Table<RegionLine> Regions { get; } = new("pop.regions", "州詳細", Page.ProvinceList, (_, w) => RegionLines(w), l => l.Name, l => l.Name,
    [
        Col.Text<RegionLine>("name", "州名", l => l.Name),
        Col.Number<RegionLine>("population", "人口", Unit.People, l => l.Population),
        Col.Number<RegionLine>("unemployed", "失業者", Unit.People, l => l.Unemployed),
        Col.Number<RegionLine>("food", "食料", Unit.Share, l => l.FoodFill),
        Col.Number<RegionLine>("housing", "住宅", Unit.Share, l => l.HousingFill, hide: l => !l.HousingShown),
        Col.Number<RegionLine>("port", "港湾", Unit.Count, l => l.PortCapacity, hide: l => !l.IsPort),
        Col.Number<RegionLine>("rail", "路線", Unit.Count, l => l.RailTrack),
        Col.Share<RegionLine>("rule", "支配度", l => new ShareCell(l.Rule, RulePalette)),
    ]);

    // ===== 宗教と文化の構成 =====

    private static IReadOnlyList<CompositionLine> Composition(World w, bool religion)
    {
        var src = new Dictionary<string, double>();
        double total = 0;
        foreach (var r in w.Regions)
        {
            double p = r.SumPopulation();
            if (p <= 0) continue;
            total += p;
            string label = religion ? r.Religion : r.Culture;
            if (!string.IsNullOrEmpty(label)) src[label] = src.GetValueOrDefault(label) + p;
        }
        var list = new List<CompositionLine>();
        if (total <= 1e-9) return list;
        foreach (var kv in src.OrderByDescending(kv => kv.Value)) list.Add(new CompositionLine(kv.Key, kv.Value, kv.Value / total));
        return list;
    }

    private static Table<CompositionLine> CompositionTable(string key, string name, bool religion)
        => new(key, name, Page.Population, (_, w) => Composition(w, religion), l => l.Name, l => l.Name,
        [
            Col.Text<CompositionLine>("name", "名前", l => religion ? ReligionNames.Display(l.Name) : l.Name),
            Col.Number<CompositionLine>("population", "人口", Unit.People, l => l.Population),
            Col.Number<CompositionLine>("share", "割合", Unit.Share, l => l.Share),
        ]);

    /// <summary>宗教の構成（州の宗教のラベルを州人口で加重・割合の降順）。</summary>
    public static Table<CompositionLine> Religion { get; } = CompositionTable("pop.religion", "宗教", true);

    /// <summary>文化の構成（州の文化のラベルを州人口で加重・割合の降順）。</summary>
    public static Table<CompositionLine> Culture { get; } = CompositionTable("pop.culture", "文化", false);

    // ===== 年齢の層・出生と死・児童の就業率 =====

    /// <summary>年齢の層ごとの人数（男女別・千人）。**表示のときだけ 10 年ごとに足し合わせる**（作者の指示 2026-11-11「データ的にはスケールを分けているが、他と同じく
    /// 10 年単位で表示〔足し合わせ〕でよい」）＝POP の層は幅がそろっていない（11層は 0 歳＝1 年・1〜20 歳＝5 年・21 歳以上＝10 年）ので、そのまま並べると棒の高さの尺度がそろわず形が崩れて見える。
    /// 足し合わせは前から、群の幅が 10 年に届くまで（11層なら 0〜10 歳の 3 層・11〜20 歳の 2 層・以降は 1 層ずつ）。名札は実際の年齢（0〜10・11〜20…・71以上）。
    /// 10 歳刻みの旧の 8 層は足し合わせない（今のまま）。シミュの層・人数の和は変えない＝表示の写しだけ。</summary>
    public static AgePyramid Pyramid(World w)
    {
        AgeLayout? lay = null; double[] male = [], female = [];
        foreach (var p in w.AllPops())
        {
            var l = AgeLayout.OfLength(p.Ages.Length);
            if (lay is null) { lay = l; male = new double[l.Bands]; female = new double[l.Bands]; }
            if (!ReferenceEquals(lay, l)) continue;
            for (int b = 0; b < l.Bands; b++) { male[b] += p.Size * p.Ages[2 * b]; female[b] += p.Size * p.Ages[2 * b + 1]; }
        }
        if (lay is null) return AgePyramid.Empty;
        var labels = new List<string>(); var m = new List<double>(); var f = new List<double>();
        int start = 0;
        while (start < lay.Bands)
        {
            int end = start;   // 群の最後の層
            while (end < lay.Bands - 1 && lay.Upper[end] - lay.Lower[start] < 10.0 - 1e-9) end++;
            double sm = 0, sf = 0;
            for (int b = start; b <= end; b++) { sm += male[b]; sf += female[b]; }
            int lo = (int)Math.Round(lay.Lower[start]);
            if (end == lay.Bands - 1) labels.Add($"{lo}以上");
            else labels.Add($"{lo}〜{(int)Math.Round(lay.Upper[end]) - 1}");
            m.Add(sm); f.Add(sf);
            start = end + 1;
        }
        return new AgePyramid(labels.ToArray(), m.ToArray(), f.ToArray());
    }

    /// <summary>出生と死の標本。出生と死亡は計器の累積（World.DiagBirths/DiagDeaths）。出産可能な女性は 15〜49 歳。</summary>
    public static DemographyStock Demography(World w)
    {
        double pop = 0, fertile = 0;
        foreach (var p in w.AllPops()) { pop += p.Size; fertile += p.Size * p.AgeShare(15, 50, 1); }
        return new DemographyStock(w.DiagBirths, w.DiagDeaths, pop, fertile);
    }

    /// <summary>児童の就業率（働きうる子供 10〜14 歳のいる POP の加重平均）。働きうる子供がいなければ null。</summary>
    public static double? ChildLaborRate(World w)
    {
        double sum = 0, size = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
                if (!p.IsSoldier && p.AgeShare(10, 15) > 1e-9) { sum += p.ChildLaborRate.Value * p.Size; size += p.Size; }
        return size > 1e-9 ? sum / size : null;
    }
}

/// <summary>宗教の表示名（作者指摘 2026-11-23「イスラムはイスラム（スンニ）とイスラム（シーア）表記に」）。
/// シムの中の名（州の宗教・成立の条件・画像の名）はそのまま＝画面に出す時だけ読み替える。ザイド派もシーアの一派なので同じ形に揃える。</summary>
public static class ReligionNames
{
    public static string Display(string? religion) => religion switch
    {
        null => "",
        "イスラム" => "イスラム（スンニ）",
        "シーア派" => "イスラム（シーア）",
        "ザイド派" => "イスラム（ザイド）",
        _ => religion,
    };
}

/// <summary>州の地形の表示名（作者 2026-12-09「州の情報に地形情報を追加」）。大河・川は places.json の water_major・water_minor（水運が陸運より安い州）。</summary>
public static class TerrainNames
{
    public static string Of(Terrain t) => t switch
    {
        Terrain.Plain => "平野",
        Terrain.WaterMajor => "大河沿い",
        Terrain.WaterMinor => "川沿い",
        Terrain.Hill => "丘陵",
        Terrain.Forest => "森林",
        Terrain.Mountain => "山地",
        Terrain.Barren => "荒れ地",
        _ => "",
    };
}
