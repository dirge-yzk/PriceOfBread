using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.Runner;

/// <summary>★(607) Runner play の報告に足す〈数と状態だけ〉の節（テストプレイ 日本1 の指摘 J・K）。世界は読むだけ（書かない）＝成績表に効かない別のコマンド（play）の中だけにある。
/// 見出しは名前・値は数。効果の説明・理由づけ・勧めの文は書かない（作者 2026-10-27）。
/// 民営の工場の棟数は <see cref="World.FactoryCounter"/> と同じ述語・同じ数え方（画面の財カードの「10/12」と同じ数）。失業は画面の州の表（<see cref="PopTables.RegionLines"/>）と階級の表（<see cref="PopTables.ClassLines"/>）の失業者。
/// 最後通牒の中身は App の最後通牒のポップアップが読む本体の関数（<see cref="Diplomacy.TensionBreakdown"/>・<see cref="Diplomacy.WarOutlook"/>・係数）をそのまま読む。</summary>
internal static class PlayFacts
{
    /// <summary>州×財の工場の 1 行（数え方は <see cref="World.FactoryCounter"/> と同じ述語）。</summary>
    internal readonly record struct FactoryRow(int GoodId, string Region, string Recipe, int Private, int State, bool Bankrupt, double ProfitRate, double SmoothedMargin, double Mothball);

    /// <summary>自国の工場の行（技術の門が開いた生産者だけ・<see cref="World.FactoryCounter"/> と同じ述語）。利益の率＝直近の月の（収入−費用）÷費用（費用が 0 のときは NaN）。</summary>
    internal static List<FactoryRow> FactoryRows(World w)
    {
        var rows = new List<FactoryRow>();
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
            {
                if (!(Discovery.Gate(r, p) > ProductionDiag.TechGateClosed)) continue;   // 否定形＝NaN は数えない（FactoryCounter と同じ）
                int st = w.StateUnitsOf(p), units = w.PrivateUnitsOf(p), pv = p.Bankrupt ? 0 : units;
                if (st == 0 && units == 0) continue;   // 倒産中でも棟があった個体は 1 件として載せる（棟数の合計には入れない）
                double rate = p.LastCost > 1e-9 ? (p.LastRevenue - p.LastCost) / p.LastCost : double.NaN;
                rows.Add(new FactoryRow(p.GoodId, r.Name, p.RecipeName, pv, st, p.Bankrupt, rate, p.SmoothedMargin, p.MothballFrac.Value));
            }
        return rows;
    }

    /// <summary>(1710) 国営工場の材料費（現在価格）＝建設の資材の束の各財の量×首都州 <c>Regions[0]</c> の今の値段。画面の着工のツールチップ（GameViewModel.Production.cs）と同じ式：
    /// 束＝<see cref="EconomyStep.BundleOf"/>・総建設ユニット＝FactoryMaterialFrac×Cost÷<see cref="EconomyStep.BundleRef"/>。読むだけ。</summary>
    internal static double FactoryMaterialAtCurrent(World w, int goodId)
    {
        var cf = w.Coef;
        var cap0 = w.Regions[0];
        var spec = Catalog.FactorySpec(goodId);
        var bun = EconomyStep.BundleOf(cap0, cf);
        double cpuRef = EconomyStep.BundleRef(cf);
        double units = cpuRef > 1e-9 ? cf.FactoryMaterialFrac.Value * spec.Cost / cpuRef : 0;
        double P(int id) => id >= 0 && id < cap0.Markets.Length ? cap0.Markets[id].Price : 0;
        double sum = bun.Q0 * units * P(bun.G0) + bun.Q1 * units * P(bun.G1);
        if (bun.Slots == 4) sum += bun.Q2 * units * P(bun.G2) + bun.Q3 * units * P(bun.G3);
        return sum;
    }

    /// <summary>(1705) tp14-2・(1710)：国営工場 1 棟の着工の見積り（読むだけ）。合計コスト（現在価格）＝工賃（(1−FactoryMaterialFrac)×建設費）＋材料（首都州の今の値段×建設の束）＝画面の着工の〈合計コスト〉と同じ数。建設費は参照価格の名目で別に並べる。</summary>
    internal static string FactoryEstimate(World w, int goodId)
    {
        var spec = Catalog.FactorySpec(goodId);
        double pay = World.FactoryPayPerDay(goodId, w.Coef, out double days);
        double labor = (1.0 - w.Coef.FactoryMaterialFrac.Value) * spec.Cost;
        double material = FactoryMaterialAtCurrent(w, goodId);
        return $"見積り 合計コスト（現在価格） {labor + material:N0}（工賃 {labor:N0}＋材料 {material:N0}）・建設費（参照価格） {spec.Cost:N0}・工期 {days / SimCore.Calendar.DaysPerQuarter:0.#} 四半期・初日の工賃 {pay:N0}";
    }

    /// <summary>(1705) tp14-2：国営工場の建設中の件数と残りの費用（建設費〈参照価格〉×残りの日数÷工期の日数・読むだけ）。(1710) 基準は参照価格と明記する（今の価格の基準は着工の見積りの側）。</summary>
    internal static string ConstructionNote(World w)
    {
        int n = 0; double left = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
            {
                if (!(p.ConstructionLeft > 0)) continue;
                n++;
                var spec = Catalog.FactorySpec(p.GoodId);
                double days = Math.Max(1, spec.Quarters) * (double)SimCore.Calendar.DaysPerQuarter;
                left += spec.Cost * p.ConstructionLeft / days;
            }
        return $"国営工場の建設中 {n} 件・残りの費用 {left:N0}（建設費〈参照価格〉×残りの日数÷工期の日数）";
    }

    private static string Pct(double v) => double.IsNaN(v) ? "－" : v.ToString("+0%;-0%;0%", CultureInfo.InvariantCulture);

    /// <summary>民営の工場（財ごとに 1 行・州の棟数と利益の率）。棟数の合計は <see cref="World.FactoryCounter"/> の民営・国営と一致する。</summary>
    internal static void AppendFactories(StringBuilder sb, World w)
    {
        var rows = FactoryRows(w);
        sb.AppendLine();
        int totPv = rows.Sum(x => x.Private), totSt = rows.Sum(x => x.State), bankrupt = rows.Count(x => x.Bankrupt);
        sb.AppendLine($"---- 工場（財ごと・州の棟数と直近の月の利益の率）　民営 {totPv} 棟・国営 {totSt} 棟・倒産中 {bankrupt} 件 ----");
        foreach (var grp in rows.GroupBy(x => x.GoodId).OrderBy(g => g.Key))
        {
            string gname = w.Region.GoodOf(grp.Key)?.Name ?? $"財{grp.Key}";
            int pv = grp.Sum(x => x.Private), st = grp.Sum(x => x.State);
            var sites = grp.OrderByDescending(x => x.Private + x.State).ThenBy(x => x.Region, StringComparer.Ordinal).ToList();
            const int Shown = 8;
            string list = string.Join(" ", sites.Take(Shown).Select(x =>
                $"{x.Region}{(x.Recipe.Length > 0 ? "・" + x.Recipe : "")} {(x.Bankrupt ? "倒産" : $"民{x.Private}国{x.State}")} {Pct(x.ProfitRate)}"));
            sb.AppendLine($"  {gname,-8} 民営 {pv,3} 国営 {st,3}　［{list}{(sites.Count > Shown ? $" ほか {sites.Count - Shown} 件" : "")}］");
        }
    }

    /// <summary>国内の失業（画面の州の表・階級の表と同じ失業者の数え方＝兵士を除く）。(2419) 率の分母は分子と同じ〈働きに出る人〉の和（LaborSupply.JobSeekers に率 1・兵士を除く）。以前は兵士を除く全人口と全人口で、前のテストプレイの率とは比べられない。</summary>
    internal static void AppendUnemployment(StringBuilder sb, World w)
    {
        double seekAll = 0; var seekOf = new Dictionary<string, double>();
        foreach (var rg in w.Regions)
        {
            double s = 0;
            foreach (var p in rg.Pops) if (!p.IsSoldier) s += LaborSupply.JobSeekers(rg, p, w.Coef, 1.0);
            seekOf[rg.Name] = s; seekAll += s;
        }
        var regions = PopTables.RegionLines(w);
        double un = regions.Sum(x => x.Unemployed);
        sb.AppendLine();
        sb.AppendLine("---- 失業 ----");
        sb.AppendLine($"失業者 {un:N0}　失業率 {(seekAll > 1e-9 ? un / seekAll : 0):P1}（働きに出る人 {seekAll:N0} に対して）");
        var classes = PopTables.ClassLines(w).Where(c => c.UnempRate > 0.005).OrderByDescending(c => c.Unemployed).Take(8).ToList();
        sb.AppendLine("階級別（失業率 0.5% 超・失業者の多い順）： " + (classes.Count == 0 ? "なし" : string.Join("　", classes.Select(c => $"{c.Name} {c.Unemployed:N0}（{c.UnempRate:P1}）"))));
        var topR = regions.Where(x => x.Unemployed > 0.5 && x.Population > 1e-9).OrderByDescending(x => x.Unemployed).Take(5).ToList();
        sb.AppendLine("州別（失業者の多い順 上位 5・率の分母は州の働きに出る人）： " + (topR.Count == 0 ? "なし" : string.Join("　", topR.Select(x => $"{x.Name} {x.Unemployed:N0}（{(seekOf.GetValueOrDefault(x.Name) > 1e-9 ? x.Unemployed / seekOf[x.Name] : 0):P1}）"))));
    }

    /// <summary>最後通牒の中身（App のポップアップが出す数と同じ関数）：争点（緊張の内訳を表示名で束ねて大きい順）・緊張の今と受諾後・開戦したときの戦力と勝勢。数と名前だけ。</summary>
    internal static string UltimatumFacts(World w, Power sp, Power foe)
    {
        if (w.Diplomacy is not { } dip) return "";
        var issues = new List<(string Name, double V)>();
        foreach (var (reason, value) in dip.TensionBreakdown(sp, foe))
        {
            string nm = Diplomacy.TensionReasonJa(reason);
            if (nm.Length == 0) continue;
            int i = issues.FindIndex(x => x.Name == nm);
            if (i >= 0) issues[i] = (nm, issues[i].V + value); else issues.Add((nm, value));
        }
        issues = issues.Where(x => IssueValue(x.V) != "0").OrderByDescending(x => x.V).ToList();   // (1665) T10：整形後に 0 になる項（-0・0）は並べない
        var o = dip.WarOutlook(sp, foe, w.Coef);
        double tNow = dip.Tension(sp, foe);   // (2174) 受諾の正統性の代価は消した＝名簿 86
        return $"争点 {(issues.Count == 0 ? "なし" : string.Join(" ", issues.Take(4).Select(x => $"{x.Name} {IssueValue(x.V)}")))}／緊張 {tNow:F0}→受諾後 {w.Coef.ConcedeTensionTarget:F0}／"
             + $"戦力の指数 自軍 陸{o.MyLand:F2} 海{o.MyNaval:F2} 空{o.MyAir:F2}・{foe.Name} 陸{o.EnLand:F2} 海{o.EnNaval:F2} 空{o.EnAir:F2}／勝勢 {WinShareText(dip, sp, foe, w.Coef, o.WinShare)}";
    }

    /// <summary>参戦要請の中身：自軍と敵の戦力・断ったときの緊張の上乗せ（App のポップアップと同じ係数）。</summary>
    internal static string CallToArmsFacts(World w, Power sp, Power caller, Power enemy)
    {
        if (w.Diplomacy is not { } dip) return "";
        var o = dip.WarOutlook(sp, enemy, w.Coef);
        return $"戦力の指数 自軍 陸{o.MyLand:F2} 海{o.MyNaval:F2} 空{o.MyAir:F2}・{enemy.Name} 陸{o.EnLand:F2} 海{o.EnNaval:F2} 空{o.EnAir:F2}／勝勢 {WinShareText(dip, sp, enemy, w.Coef, o.WinShare)}／断ると {caller.Name} との緊張 +{w.Coef.AllyRefusalTension:F0}";
    }

    /// <summary>待っている問いの中身の節（最後通牒・参戦要請があるときだけ）。</summary>
    internal static void AppendPendingFacts(StringBuilder sb, World w, Power sp)
    {
        if (sp.PendingWar is null && sp.PendingCallsToArms is null) return;
        sb.AppendLine();
        sb.AppendLine("---- 待っている問いの中身 ----");
        if (sp.PendingWar is { } foe) sb.AppendLine($"  最後通牒 {foe.Name}： {UltimatumFacts(w, sp, foe)}");
        foreach (var ca in sp.PendingCallsToArms ?? []) sb.AppendLine($"  参戦要請 {ca.Caller.Name}→{ca.Enemy.Name}： {CallToArmsFacts(w, sp, ca.Caller, ca.Enemy)}");
    }

    /// <summary>報告に足す節（数と状態だけ）をまとめて書く。</summary>
    internal static void Append(StringBuilder sb, World w, Power sp)
    {
        AppendPendingFacts(sb, w, sp);
        AppendFactories(sb, w);
        AppendUnemployment(sb, w);
    }

    /// <summary>`!callarms 受ける|断る 全て`（または `!answer 参戦要請=受ける:全て` と同じ展開）の形なら答え（受ける＝true）を返す。この呼び出しの間に立つ参戦要請へ同じ答えを置く指定
    /// （state には持ち越さない＝次の呼び出しでは効かない・行そのものは decision.raw.txt に残り、置いた答えは <see cref="PlayHarness.SkipCallToArms"/> が四半期スタンプつきで残す）。★(609) 合流：`!answer` の展開の行も読む（反証役 rpt〔v〕低 #3）。</summary>
    internal static bool? StandingCallArmsOf(string line)
    {
        string[] a = line.TrimStart('!').Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (a.Length == 3 && a[0] == "callarms" && a[2] == "全て" && a[1] is ("受ける" or "断る")) return a[1] == "受ける";
        if (a.Length > 1 && a[0] == "answer" && ExpandAnswer(a).Lines is { } lines)
            foreach (string l in lines)
                if (StandingCallArmsOf(l) is { } s) return s;
        return null;
    }

    /// <summary>`!answer 最後通牒=… 参戦要請=… 総選挙=…` を既存の動詞の行へ展開する（1 行で全ての待ちに答える・重なった参戦要請には同じ答えを当てる）。値の中の `:` は空白に直す
    /// （`最後通牒=開戦:総動員`＝`!ultimatum 開戦 総動員`・`総選挙=2:0.3`＝`!election 2 0.3`）。書かなかった種類には触れない。展開した行を返す（書式不正は null と理由）。</summary>
    internal static (List<string>? Lines, string? Error) ExpandAnswer(string[] a)
    {
        var lines = new List<string>();
        for (int i = 1; i < a.Length; i++)
        {
            int eq = a[i].IndexOf('=');
            if (eq <= 0 || eq == a[i].Length - 1) return (null, $"⚠書式: `!answer 最後通牒=受諾|開戦[:総動員|:総動員なし] 参戦要請=受ける|断る 総選挙=番号|棄権[:割合]`（読めない語: {a[i]}）");
            string key = a[i][..eq], val = a[i][(eq + 1)..].Replace(':', ' ');
            string? verb = key switch { "最後通牒" => "ultimatum", "参戦要請" => "callarms", "総選挙" => "election", _ => null };
            if (verb is null) return (null, $"⚠答えられる待ちの種類が読めない: {key}（最後通牒|参戦要請|総選挙）");
            lines.Add($"!{verb} {val}");
        }
        return lines.Count == 0 ? (null, "⚠書式: `!answer 最後通牒=… 参戦要請=… 総選挙=…`（1 つ以上）") : (lines, null);
    }

    /// <summary>(1665) T10：争点の値の整形。3 節の書式で負のゼロ（-0.3 など）を〈0〉にする（.NET 10 で F0 は〈-0〉）。</summary>
    internal static string IssueValue(double v) => v.ToString("0;-0;0", CultureInfo.InvariantCulture);

    /// <summary>(1691) 整形した字が 0 になる値（-0.3 など）は「0」と出す（N0 は -0 と出す）。</summary>
    internal static string MoneyN0(double v) => Math.Abs(v) < 0.5 ? "0" : v.ToString("N0");

    /// <summary>(1731) 食の行（tp21 N3）：主食の充足と日用品の充足を人口で重みづけて出す（読む量は Pop.FoodFill と NeedMet／NeedTotal・どちらも要らない層は 1.0＝FoodFill と同じ作法）。
    /// 飢えの死者は世界の欄に無い（局所変数と計器だけ）ので〈測れない〉と名乗る。食糧暴動は機構が無いので行を作らない。</summary>
    internal static string FoodLine(World w)
    {
        double size = 0, food = 0, daily = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
            {
                size += p.Size;
                food += p.FoodFill * p.Size;
                daily += (p.NeedTotal > 1e-9 ? Clamp01(p.NeedMet / p.NeedTotal) : 1.0) * p.Size;
            }
        double d = size > 1e-9 ? size : 1.0;
        return $"食： 主食の充足 {food / d:F3}　日用品の充足 {daily / d:F3}（どちらも人口加重）　飢えの死者 測れない（計器の外では読める量が無い）";
    }

    /// <summary>(1731) 兌換に加入 × の理由（tp20 F4）：切り下げの記憶が線を超えているか（本体の判定 Fiscal.CurrencyMemoryBroken を呼ぶ＝式を写さない）。加入中・貨幣の無い世界では空。</summary>
    internal static string GoldReasonNote(World w)
    {
        if (w.OnGoldStandard || !w.MonetaryEnabled) return "";
        bool broken = Fiscal.CurrencyMemoryBroken(w.CumulativeDevaluation, w.NominalGdpPerMonth.Value, w.Coef.CurrencyMemoryLineOfMonthlyGdp);
        return broken ? $"　戻れない理由： 切り下げの記憶 {MoneyN0(w.CumulativeDevaluation)} が線を超えている"
                      : $"　切り下げの記憶 {MoneyN0(w.CumulativeDevaluation)} は線の下（戻れない理由は記憶ではない）";
    }

    /// <summary>(1731) 切り下げの行（tp21 N2）：台帳の切り下げ（Devalue）の直近の 1 四半期の差が正なら 1 行。記憶の差では判定しない（記憶は薄れるので小さな切り下げを見落とす）。差が取れない再生（前の台帳なし）は空。</summary>
    internal static string DevalueNote(World w, double[]? ledBefore)
    {
        if (ledBefore is null) return "";
        double d = w.TreasuryLedger[(int)TreasuryCat.Devalue] - ledBefore[(int)TreasuryCat.Devalue];
        return d > 0 ? $"通貨の切り下げ： 直近の四半期に国庫の不足を切り下げで埋めた {MoneyN0(d)}（収入の区分 Devalue・累計 {MoneyN0(w.TreasuryLedger[(int)TreasuryCat.Devalue])}）" : "";
    }

    /// <summary>(1859) 年代記の切り下げの行を立てるか：国庫の台帳の切り下げ（Devalue・累積）の 1 四半期の差が正。記憶の差では判定しない（記憶は薄れて小さな切り下げを落とす）。</summary>
    internal static bool DevalueStep(double ledgerBefore, double ledgerAfter) => ledgerAfter - ledgerBefore > 0;

    /// <summary>(1731) !target の置いた後の分母が要求より大きい時の理由（本体 SetFactoryTarget は Planned を 目標と 建っている数＋建設予定 の大きい方で返す）。要求どおりなら空。</summary>
    internal static string TargetFloorNote(World w, int gi, int requested, (int State, int Private, int Pending, int Planned) after)
    {
        if (Catalog.Goods[gi].Tier == GoodTier.Service) return "（役務の財は全国の目標を置かない＝本体は黙って何もしない）";
        int built = after.State + after.Private + after.Pending;
        return after.Planned > requested && built > requested ? $"（分母は建っている数と建設予定の和 {built} より下へは下がらない＝国営 {after.State}・民営 {after.Private}・建設予定 {after.Pending}）" : "";
    }

    /// <summary>(1691) 勝勢：陸の押しが両側 0（WarOutlook が 0.5 を返す条件そのもの）なら「接触なし」・そうでなければ百分率（値は WarOutlook のまま）。</summary>
    internal static string WinShareText(Diplomacy dip, Power me, Power foe, Coefficients c, double winShare)
        => dip.FrontPush(me, foe, c) + dip.FrontPush(foe, me, c) > 1e-9 ? winShare.ToString("P0") : "接触なし";

    /// <summary>(1691) 徴兵法の行の理由：戦時で戦前の段（ConscriptionPreWar）が記録され今の段より低い間は、講和の後に戻る（Government.cs の戻しの規則＝AI もプレイヤーも同じ）。</summary>
    internal static string ConscriptRevertNote(World w, string fieldKey)
        => fieldKey == nameof(NationPolicy.ConscriptionLaw) && w.AtWarNow && w.ConscriptionPreWar >= 0 && w.ConscriptionPreWar < (int)w.ConscriptionLaw
            ? $"（講和の後に{(ConscriptionLaw)w.ConscriptionPreWar}へ戻る）" : "";

    /// <summary>(1665) T6a：直近の出来事。自国の名を含む行（開戦・属国化が世界の 40 行に押し流される）を先に、その後に世界の最後の行。</summary>
    internal static List<string> RecentEvents(IReadOnlyList<string> log, int logStart, string name, int worldMax = 40, int ownMax = 15)
    {
        var own = new List<string>();
        var ownIdx = new HashSet<int>();   // (1731) tp21 N6：自国の行は世界の最後の行には二度出さない（同じ添字を外す）
        for (int i = log.Count - 1; i >= Math.Max(0, logStart) && own.Count < ownMax; i--)
            if (name.Length > 0 && log[i].Contains(name, StringComparison.Ordinal)) { own.Add($"  {log[i]}"); ownIdx.Add(i); }
        own.Reverse();
        var lines = new List<string>();
        if (own.Count > 0) { lines.Add($"自国（{name}）を含む行："); lines.AddRange(own); lines.Add("世界の最後の行："); }
        for (int i = Math.Max(logStart, log.Count - worldMax); i < log.Count; i++) if (!ownIdx.Contains(i)) lines.Add($"  {log[i]}");
        return lines;
    }

    /// <summary>(1665) T6b：自国の宗主と属国の名を 1 行で。</summary>
    internal static string KinLine(Diplomacy dip, Power sp)
    {
        string suz = dip.Suzerain(sp)?.Name ?? "なし";
        var deps = dip.DependentsOf(sp).Select(d => d.Name).ToList();
        return $"宗主 {suz}　属国 {(deps.Count == 0 ? "なし" : string.Join(" ", deps))}";
    }

    /// <summary>(2285) 海軍費の軸（<see cref="PolicyAxis.NavyUpkeep"/>）は施行の道（Government.Step の Move・StepLevel・MandateGate）に渡らず、一歩が政治資本も正統性も払わない（Politics.ConcedeNavyUpkeep も払わない）。内戦の講和と蜂起の決着（Politics.SettleRevolt が運動の側の勝ちで、決着した運動が居て、目標の政体が今と同じ時だけ呼ぶ。違う時は政体の交代）で要求をのむ時（Politics.ConcedeToFaction）は、海軍費の一歩も一歩に数えて政治資本を払う（RevoltConcessionSpend × 一歩の数）。一歩の数が 0 でも最低 1 歩の代価は払う（Math.Max(1, steps)）。海軍費は段のある法ではなく連続の割合で、法のようには置けない軸。
    /// 照会（<see cref="Government.StepInfo"/>）は段の法の門のまま代価を返すので、報告の文ではこの軸の時だけ代価を外す＝可能で額 0。賛成不足・前提の理由は残す。陸と海を合わせた軍事費（Coercion）と他の軸は変えない。</summary>
    internal static Government.StepQuote WithoutUnpaidCost(Government.StepQuote q, PolicyAxis ax)
        => ax == PolicyAxis.NavyUpkeep && (q.Ok || q.Reason == Government.ReasonNoCapitalStock || q.Reason == Government.ReasonNoLegitimacy)
            ? new Government.StepQuote(true, 0, 0, "", false) : q;

    /// <summary>(1665) T6c：政治の軸の次の一歩（弱める向き）の門。強める向きの <c>PlayHarness.GateText</c> と同じ文言の形（PlayText.NextStepLine）。</summary>
    internal static string GateTextDown(World w, PolicyAxis ax)
    {
        try
        {
            int next = Government.NextStage(w, ax, false);
            if (next < 0) return "最下段";
            return PlayText.NextStepLine(w, WithoutUnpaidCost(Government.StepInfo(w, ax, false, next), ax));   // (2234)・(2285) 海軍費の軸は代価を払わない
        }
        catch (Exception ex) { return $"⚠照会できず（{ex.GetType().Name}）"; }
    }

    /// <summary>(1665) T9：教育費の警告。置いた目標（Policy.EducationSpendingTarget）で読む。実効 0 の注と、置いた目標が 3 段の 0 段に丸まる注。</summary>
    internal static string EducationNote(World w, double effNation)
    {
        double target = w.Policy.EducationSpendingTarget;
        string s = "";
        if (target > 0.005 && effNation < 0.0005) s += "　★目標を払っているつもりで実効 0";
        if (target > 0.005 && Government.TaxStage(PolicyAxis.EducationSpending, target) == 0) s += $"　★置いた目標 {target:P0} は 3 段の 0 段に丸まる";
        return s;
    }

    /// <summary>(1665) T11：総動員が入っているのに徴兵の法が志願で、総動員が徴募に効かない時の 1 行（Military の徴募は Selective 以上でだけ動く）。</summary>
    /// <summary>(1674) T18 0〜1 に丸める（NaN は呼び手が先に弾く）。</summary>
    internal static double Clamp01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;

    /// <summary>(1679) T18 NationPolicy の double 欄の幅（下の端と上の端）。段の無い欄だけ表に持つ＝CoercionTarget は 0〜CoercionMax（Government が読む）・関税は画面の幅 TariffFloor〜TariffCeil・政策金利は 0〜InterestCeil。他の欄（行政）は 0〜1。税・教育・軍事費・社会保障は段へ寄せる（<see cref="PlayHarness"/> の段の道）。</summary>
    internal static (double Lo, double Hi) LeverRange(World w, string key) => key switch
    {
        nameof(NationPolicy.CoercionTarget) => (0.0, w.Coef.CoercionMax),
        nameof(NationPolicy.TariffTarget) => (w.Coef.TariffFloor, PriceOfBread.SimCore.Display.FiscalTables.TariffCeil),
        nameof(NationPolicy.InterestRateTarget) => (0.0, PriceOfBread.SimCore.Display.FiscalTables.InterestCeil),
        _ => (0.0, 1.0),
    };

    internal static double ClampTo(double v, (double Lo, double Hi) r) => v < r.Lo ? r.Lo : v > r.Hi ? r.Hi : v;

    /// <summary>(1674) T13 小数 3 桁（負のゼロを出さない）。</summary>
    internal static string Fixed3(double v) => (Math.Round(v, 3) + 0.0).ToString("0.000;-0.000;0.000", CultureInfo.InvariantCulture);

    /// <summary>(1674) T13 追い風の内訳＝絶対値の大きい上位 top 項（3 桁・符号つき）と、残りの和を〈他 n 項〉で添える（内訳の和＝合計に合わせる）。</summary>
    internal static string BreakdownText(IEnumerable<(string Who, double Weight)> items, int top = 4)
    {
        var all = items.Where(x => Math.Abs(x.Weight) > 1e-9).OrderByDescending(x => Math.Abs(x.Weight)).ToList();
        var parts = all.Take(top).Select(x => $"{x.Who}{(Math.Round(x.Weight, 3) + 0.0).ToString("+0.000;-0.000;0.000", CultureInfo.InvariantCulture)}").ToList();
        if (all.Count > top) parts.Add($"他 {all.Count - top} 項 {(Math.Round(all.Skip(top).Sum(x => x.Weight), 3) + 0.0).ToString("+0.000;-0.000;0.000", CultureInfo.InvariantCulture)}");
        return string.Join(" / ", parts);
    }


    /// <summary>(1674) T19・(1679) (2234) 兵の数と平時の定員を同じ単位（千人）で並べ、定員がどちらの側で決まるかを添える。平時の定員は 2 つの側（経済の側＝軍事費の器・人口の側＝兵役の上限）の小さい方（<see cref="Military.EstablishmentOf"/> の返り値）。戦時の徴募の目標とは並べて比べない。</summary>
    internal static string WarSeatNote(World w)
    {
        double est = Military.EstablishmentOf(w, w.Coef, out double natMan, null, out double econ);
        return WarSeatLine(w.SoldierSizeK(), est, w.Coef.MaxSoldierFraction.Value * natMan, econ);
    }

    internal static string WarSeatLine(double soldiersK, double establishmentK, double manK, double econK)
        => $"兵士 {soldiersK:N0} 千人　平時の定員 {establishmentK:N0} 千人（人口の側 {manK:N0}・軍事費の側 {econK:N0}）";

    /// <summary>(2234) 軍事費の額の行（月）：枠・給与（兵 千人あたり）・装備。給与と装備の請求に払える率を掛けた額（幹部の給与は給与の側）。</summary>
    internal static string MilitaryAmountLine(double envelope, double soldierClaim, double payRate, double soldiersK, double equipClaim)
    {
        double pay = soldierClaim * payRate, equip = equipClaim * payRate;
        string per = soldiersK > 1e-9 ? (pay / soldiersK).ToString("F2", CultureInfo.InvariantCulture) : "—";
        return $"軍事費の額（月）： 枠 {envelope:N0}　給与 {pay:N0}（兵 千人あたり {per}）　装備 {equip:N0}";
    }

    /// <summary>(2234) 議会の行（画面の議会の節と同じ World の値）：選挙のある政体で議席がある時だけ。与党・議席と得票（保守・自由・社会）・前の総選挙からの四半期と次までの四半期・公約。</summary>
    internal static string ParliamentLine(World w)
    {
        if (!w.ParliamentEnabled || !(w.Polity == Polity.ConstitutionalMonarchy || w.Polity == Polity.Republic)) return "";
        if (!(w.PartySeats[0] + w.PartySeats[1] + w.PartySeats[2] > 0.005)) return "";
        string[] fam = ["保守", "自由", "社会"];
        string Shares(double[] v) => string.Join(" ", Enumerable.Range(0, 3).Select(i => $"{fam[i]} {v[i] * 100:F0} %"));
        string gov = w.GoverningPartyName.Length > 0 ? w.GoverningPartyName : fam[Math.Clamp(w.GoverningParty, 0, 2)] + "党";
        int left = Math.Max(0, w.Coef.ElectionIntervalQuarters - w.QuartersSinceElection);
        string manifesto = w.ManifestoIdeology < 0 ? "" : $"　公約 {FactionSnapshot.DemandJa(w.ManifestoAxis, w.ManifestoIncrease)} {(w.ManifestoDone ? "達成" : "未達成")}";
        return $"議会： 与党 {gov}　議席 {Shares(w.PartySeats)}　得票 {Shares(w.VoteShares)}　前の総選挙から {w.QuartersSinceElection} 四半期・次まで {left} 四半期{manifesto}";
    }

    internal static string MobilizeNote(World w)
        => w.Mobilized && w.ConscriptionLaw < ConscriptionLaw.Selective ? "★総動員は入っているが徴兵の法が志願＝徴募に効かない" : "";
}
