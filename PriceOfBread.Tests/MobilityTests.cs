using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// POPの転職（昇格・転落）：蓄財した中層→資本家／困窮した上層→中層（最も実入りの良い職へ）／
/// 食えない中層→労働者。転落は闘争度を上げる。聖職者の収入は十分の一税と土地で、教育の法では変わらない。
/// 閾値は国民平均の1人あたり貯蓄に対する倍率＝経済規模で自動スケール。
/// </summary>
public class MobilityTests
{
    [Fact]
    public void 転職があっても人口と貨幣は保存される()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        double p0 = sim.World.TotalPopulation;
        var ex = Record.Exception(() => sim.Run(200));   // §11.6 が全ティックで保持（規模・貯蓄の比例移動＝保存）
        Assert.Null(ex);
        Assert.True(System.Math.Abs(sim.World.TotalPopulation - (p0 + sim.World.PopulationDelta)) < 1e-6 * p0, "転職で人口保存が破れた");
    }

    [Fact]
    public void 蓄財した中層が資本家に昇格する()   // ③中流→資本家（設計仕様）。昇格機構を直接・決定論的に検証＝人口動態(衛生/疫病等)のノイズに頑健（旧・240年の人口比テストは均衡近傍で脆弱だった）
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(43), new NullAgent());
        sim.Run(20);   // 経済を落ち着かせる
        var r = sim.World.Region;
        Assert.True(r.InvestorPopIndex >= 0 && r.MeritToIndex >= 0, "英に階級移動の階級が無い");
        var mid = r.Pops[r.MeritToIndex];          // 中流（専門職・技師）
        var cap = r.Pops[r.InvestorPopIndex];      // 資本家
        double totalSav = 0, total = 0;
        foreach (var p in r.Pops) { totalSav += System.Math.Max(0, p.Savings.Value); total += p.Size; }
        double avgPerCap = totalSav / total;
        // 好況で中層が資金を貯めた状態を再現：中層の1人あたり貯蓄を平均の20倍へ（(1806) c240cr 昇格は持ち金の比で連続＝持ち金が正なら昇る・20 倍は比を大きくするだけ）。
        // 財源は最富裕の資本家から移す（pop間移転＝貨幣保存＝保存則を破らない）。
        double want = 20.0 * avgPerCap * mid.Size;
        double take = System.Math.Min(System.Math.Max(0, want - System.Math.Max(0, mid.Savings.Value)), System.Math.Max(0, cap.Savings.Value));
        cap.SetSavings(cap.Savings.Value - (take)); mid.SetSavings(mid.Savings.Value + (take));
        Assert.True(mid.Savings.Value / mid.Size > 0 && take > 0, "セットアップ不足：中層の持ち金が正でない");   // (1806) c240cr 旧＝閾値 8×平均を超えたか（閾値は消した）
        // ★盤面の直し（2026-10-01 (143)）：旧＝資本家の規模が8回の後に増えたか（cap1 > cap0）で見た。だが財源を資本家から移すので資本家の1人あたりの資産が転落の線
        //   （上流の転落 UpperFallThreshold 0.8×平均）を割り、④の転落が同じ8回の中で起きる（1人あたり 4,217→417）＝昇格（③）と盤面が起こした転落の差を見ていた（(144) 反証の読み＝差の大半は昇格が運ぶ貯蓄で転落を避けた分）
        //   ＝(143) で最初の20四半期の軌道が少し動いた（資本家 459→475・1人あたり 4,386→4,217）だけで転落が1回から2回へ増えて赤になった。
        //   直し＝**同じ移転の双子で昇格の閾値だけ無限大**（③だけを止める）と比べる＝盤面の転落は両方に同じだけ起きる＝差が③の昇格。主張（蓄財した中層は資本家へ昇格する）は同じ。
        var ctl = new Simulation(NationConfig.Britain().ToScenario(43), new NullAgent());
        ctl.Run(20);
        var rc = ctl.World.Region;
        var midC = rc.Pops[rc.MeritToIndex]; var capC = rc.Pops[rc.InvestorPopIndex];
        capC.SetSavings(capC.Savings.Value - (take)); midC.SetSavings(midC.Savings.Value + (take));   // 同じ種・同じ20四半期＝同じ盤面へ同じ移転（盤面の書き込みは Board.SetSavings＝(139) の init・(144) 合流）
        ctl.World.Coef.CapitalRiseRatePerQuarter = new RatePerQuarter(0);   // ③（中流→資本家）を止める（(1806) c240cr 閾値を消したので率 0 で止める・率は rank1 の商人・職人→資本家と共有＝下で両方の腕の rank1 を止める）
        foreach (var wd in new[] { sim.World, ctl.World }) foreach (int mi in new[] { wd.Region.MerchantPopIndex, wd.Region.ArtisanPopIndex, wd.Region.TeacherPopIndex, wd.Region.BureaucratPopIndex, wd.Region.DoctorPopIndex, wd.Region.ResearcherPopIndex }) if (mi >= 0 && mi != wd.Region.MeritToIndex) wd.Region.Pops[mi].SetSavings(0);   // (1806) c240cr 持ち金が正なら他の専門職も昇る＝MeritTo 以外の専門職の蓄財も両方の腕で 0（腕の前の反証 所見 2）   // ★c132kx：旗 MerchantArtisanCapitalRise（rank1 を止める）を焼いた＝商人・職人の蓄財を両方の腕で 0 にして rank1 の昇格の条件を満たさせない＝差が③だけになる
        double cap0 = cap.Size;
        Assert.Equal(cap0, capC.Size);   // 前提：双子は同じ盤面（同じ種・同じ20四半期＝移転の前の資本家の規模が一致）
        for (int i = 0; i < 8; i++) { Meritocracy.Step(sim.World, sim.World.Coef); Meritocracy.Step(ctl.World, ctl.World.Coef); }   // 昇格機構のみを回す（人口動態を挟まない＝衛生等の人口ノイズと隔離）
        double cap1 = r.Pops[r.InvestorPopIndex].Size, capCtl = rc.Pops[rc.InvestorPopIndex].Size;
        Assert.True(cap1 > capCtl, $"蓄財した中層が資本家に昇格しない（資本家 {cap0:F1}→{cap1:F1}・昇格を止めた双子 {capCtl:F1}）");
    }

    [Fact]
    public void 蓄財した商人が資本家に昇格する()   // rank1 商人・職人→資本家（旗 MerchantArtisanCapitalRise を 1 に焼いて消した＝(1281)）。同じ移転の双子で昇格の閾値だけ無限大＝差が rank1 の昇格
    {
        static (Simulation Sim, double Take) Build()
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(43), new NullAgent());
            sim.Run(20);
            var r = sim.World.Region;
            Assert.True(r.InvestorPopIndex >= 0 && r.MerchantPopIndex >= 0, "英に資本家か商人が無い");
            var mer = r.Pops[r.MerchantPopIndex]; var cap = r.Pops[r.InvestorPopIndex];
            double totalSav = 0, total = 0;
            foreach (var p in r.Pops) { totalSav += System.Math.Max(0, p.Savings.Value); total += p.Size; }
            double want = 20.0 * (totalSav / total) * mer.Size;
            double take = System.Math.Min(System.Math.Max(0, want - System.Math.Max(0, mer.Savings.Value)), System.Math.Max(0, cap.Savings.Value));
            cap.SetSavings(cap.Savings.Value - take); mer.SetSavings(mer.Savings.Value + take);   // 財源は資本家から（貨幣保存）
            return (sim, take);
        }
        var (sim, take) = Build(); var (ctl, take2) = Build();
        Assert.True(take > 0 && take == take2, "セットアップ不足：商人へ移せていない");
        ctl.World.Coef.CapitalRiseRatePerQuarter = new RatePerQuarter(0);   // 昇格（専門職・商人・職人→資本家）を止める双子（(1806) c240cr 閾値を消したので率 0）
        var r = sim.World.Region; var rc = ctl.World.Region;
        double cap0 = r.Pops[r.InvestorPopIndex].Size;
        for (int i = 0; i < 8; i++) { Meritocracy.Step(sim.World, sim.World.Coef); Meritocracy.Step(ctl.World, ctl.World.Coef); }
        double cap1 = r.Pops[r.InvestorPopIndex].Size, capCtl = rc.Pops[rc.InvestorPopIndex].Size;
        Assert.True(cap1 > capCtl, $"蓄財した商人が資本家に昇格しない（資本家 {cap0:F1}→{cap1:F1}・昇格を止めた双子 {capCtl:F1}）");
    }

    [Fact]
    public void 食えない中層は労働者に転落し不満を持ち込む()   // 宗教国の失業教師＝収入ゼロの中層は消える（受け皿＝下層）
    {
        // (2114) c317hj 盤面の前提（㊴・軌道に依る前提）：旧の形は 120 四半期の世界の走りの量（教師の入りと持ち金の減り）で転落を読んでいた。
        // 職探しの所得を〈現金＋自給の値〉で読む変更で、転落の効き（転落を止めた双子との比 旧 0.672・新 0.679）は同じまま、走りの量だけで 0.7 の線を越えた
        // （診断 measurements/m2114_20261220_mob_diag.txt）。盤面の中で教師を収入ゼロ・持ち金 0 の中層に置き、社会移動を 20 回呼ぶ（Assert の文と閾値は同じ）。
        // (2189) c336dr 規則の置き換え：転落は〈持ち金が平均の 4 割の下〉でなく〈稼ぎが点＝労働者の稼ぎ×1.5 の下〉。労働者の稼ぎを毎回 1 人 1.0 に置く（世界を回さない盤なので、置かないと行き先の稼ぎも 0＝出ない）。
        // 期待は 0.97 の 20 乗＝0.544（線 0.7 の下）。
        var sim = new Simulation(NationConfig.Russia().ToScenario(47), new NullAgent());   // 宗教法＝教師に職がない
        var c = sim.World.Coef; var r = sim.World.Region;
        // 転落だけを残す（昇格・職探し・小商い・聖職の出入り・資本家への昇りは 0）
        c.CapitalRiseRatePerQuarter = new RatePerQuarter(0); c.JobSearchRatePerQuarter = new RatePerQuarter(0);
        c.PettyEntryRatePerQuarter = new RatePerQuarter(0);
        c.ClergyJoinRatePerQuarter = new RatePerQuarter(0); c.ClergyExitRatePerQuarter = new RatePerQuarter(0);
        c.PromotionSpeedPerQuarter = new RatePerQuarter(0);
        Assert.True(r.TeacherPopIndex >= 0, "盤面に教師の席が無い");
        var teacher = r.Pops[r.TeacherPopIndex];
        var worker = r.Pops[r.MeritFromIndex];
        double teacher0 = teacher.Size;
        const int steps = 20;
        int below = 0;
        for (int i = 0; i < steps; i++)
        {
            teacher.EarnedPerMonth = new MoneyPerMonth(0); teacher.LastEarnedPerMonth = new MoneyPerMonth(0); teacher.SetSavings(0);
            worker.EarnedPerMonth = new MoneyPerMonth(1.0 * worker.Size); worker.LastEarnedPerMonth = new MoneyPerMonth(1.0 * worker.Size);
            if (worker.Size > 1e-3 && teacher.EarnedPerMonth.Value / teacher.Size < worker.EarnedPerMonth.Value / worker.Size * 1.5) below++;   // 教師の稼ぎが点の下にある
            Meritocracy.Step(sim.World, c);
        }
        Assert.True(below == steps, $"対照：転落の前提（教師の稼ぎ＜点）が成り立った回 {below}／{steps}");
        Assert.True(r.Pops[r.TeacherPopIndex].Size < teacher0 * 0.7,
            $"職のない教師が転落していない（{teacher0:F0}→{r.Pops[r.TeacherPopIndex].Size:F0}）");
    }

    [Fact]
    public void 教育市場は子供の就学需要で維持され教師が枯渇しない()   // 教師崩壊の回帰（2件の真因を監視）：
    {
        // ①人口動態：純増だけを子供に加えると成熟社会で子供が払底（0.3→0.04を観測）→学校需要が消える。
        // ②昇格：給与差駆動で、教育が売れる限り教師の給与が立ち志望者が補充される（枠の凍結事故は構造ごと廃止）。
        var sim = new Simulation(NationConfig.Britain().ToScenario(59), new NullAgent());   // イギリス＝最初から公教育
        var r = sim.World.Region;
        r.Markets[Catalog.PaperId].Stock = 1e6;   // ★2026-08-23：閉じた英国の盤では紙（教育の投入）の供給を検証の外に置く＝多国世界の交易の代替として紙を外生供給（(2068) で紙の材料は麻だけになり綿花には頼らない）（検証対象は就学需要→教師の補充）
        r.Markets[Catalog.Goods.First(g => g.Name == "書籍").Id].Stock = 1e6;   // 教育の投入は技術で紙→書籍へ切り替わる＝書籍も外生供給
        // (1602) 盤面の前提（㊴・助走なし）：ゲームは旧の割り当ての助走（StartWarmupQuarters）の終わりの頭数で席を置く＝この盤面も最初の StartWarmupQuarters 四半期を旧の割り当て（旗 0）で回し、その後は旗 1 で置いて回す（合計の四半期は同じ）
        int warm = sim.World.Coef.StartWarmupQuarters;
        sim.Run(warm);
        Assert.True(warm > 0 && warm < 240);
        // (1793) c236sq 盤面の前提（㊴・軌道に依る前提）：外生供給の紙と書籍は 1e6 を 1 度置くだけだと、在庫の差 1−√(在庫÷目標) の木では値段が床の近くへ下がり
        // 消費が増えて 240 四半期の途中で尽きる（紙は 60 四半期・書籍は 225 四半期前後・診断 D:/PoB_work/c236sq_work/diag）＝外生供給の前提が崩れる。四半期ごとに 1e6 へ置き直す（Assert と閾値は同じ）。
        int topUps = 0;
        for (int q = warm; q < 240; q++)
        {
            r.Markets[Catalog.PaperId].Stock = 1e6; r.Markets[Catalog.Goods.First(g => g.Name == "書籍").Id].Stock = 1e6; topUps++;
            sim.Run(1);
        }
        Assert.True(topUps == 240 - warm && topUps >= 200, $"対照：外生供給を置き直した四半期 {topUps}");
        double childShare = r.Pops[2].AgeShare(0, 15);   // 工場労働者の15歳未満の割合（粗出生で補充され続ける・年齢の層）
        Assert.True(childShare > 0.2, $"成熟社会で子供が払底した（子供比率 {childShare:P0}）＝粗出生の補充が機能していない");
        var edu = r.Markets[Catalog.EducationId];
        Assert.True(edu.LastProduced > 50, $"教育の生産が崩壊した（{edu.LastProduced:F1}）＝就学需要に教師の供給が応えていない");
        Assert.True(r.Pops[r.TeacherPopIndex].Size > 8, $"教師が枯渇した（{r.Pops[r.TeacherPopIndex].Size:F0}人）＝給与シグナルが教師に志望者を呼べていない");
    }

    // (2206) c339ct 教育の双子：昇格の流れ（PromotionSpeedPerQuarter）を 0 にした双子より、教師の人数と〈就学の需要に届いた割合〉が高い。
    //   届いた割合＝Σ 人数×5〜14 歳の割合×EducationFill ÷ Σ 人数×5〜14 歳の割合（InstrumentsPop.cs の school・eduFillW と同じ量・兵は除く）。上の試験の主張（産出 50 超・教師 8 超・子 0.2 超）は残す。
    [Fact(Skip = "(2263) c351lc 記録へ移した（軌道の 1 点を固定した試験・作者 2026-10-17）：240 四半期目の 1 点で比べるが、その頃は昇格の有る盤と無い盤の人数が近づき、差は種の揺れの内。着手前の木でも 8 種のうち 1 種で逆（線の後は 5 種）。昇格が教師を増やす事は 20〜160 四半期の 8 種の全てで成り立つ＝measurements/m2263_20261225_twin.txt。単体の番人は PromotionPolityFreeTests の G4b")]
    public void 教育市場は昇格の流れがあると教師の人数が昇格なしの双子より多い()
    {
        var (on, off) = 昇格の双子();
        Assert.True(on.teachers > 0 && off.teachers >= 0, $"前提：数が読める（あり {on.teachers:F1} / なし {off.teachers:F1}）");
        Assert.True(on.teachers > off.teachers, $"教師の人数が昇格なしの双子より多くない（あり {on.teachers:F1} / なし {off.teachers:F1}）");
    }

    [Fact(Skip = "既知の不具合（台帳 A145 の⑤の読み・root1222_capshare.md §3-4 の 2）：線の頭（c4228e5e8）で赤＝就学の需要に届いた割合は昇格あり 0.4408・なし 0.4451 で、昇格ありの方が低い。教師の人数の試験も (2263) で記録へ移した。直すのは教育の線＝この線は盤や閾値を替えて緑にしない")]
    public void 教育市場は昇格の流れがあると就学の需要に届いた割合が昇格なしの双子より高い()
    {
        var (on, off) = 昇格の双子();
        Assert.True(on.reach > 0 && off.reach >= 0, $"前提：数が読める（あり {on.reach:F3} / なし {off.reach:F3}）");
        Assert.True(on.reach > off.reach, $"就学の需要に届いた割合が昇格なしの双子より高くない（あり {on.reach:F4} / なし {off.reach:F4}）");
    }

    private static ((double teachers, double reach) on, (double teachers, double reach) off) 昇格の双子()
    {
        (double teachers, double reach) Run(bool promotion)
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(59), new NullAgent());   // 上の試験と同じ盤（英・最初から公教育）
            var r = sim.World.Region;
            if (!promotion) sim.World.Coef.PromotionSpeedPerQuarter = new RatePerQuarter(0);
            int bookId = Catalog.Goods.First(g => g.Name == "書籍").Id;
            r.Markets[Catalog.PaperId].Stock = 1e6; r.Markets[bookId].Stock = 1e6;
            int warm = sim.World.Coef.StartWarmupQuarters;
            sim.Run(warm);
            for (int q = warm; q < 240; q++) { r.Markets[Catalog.PaperId].Stock = 1e6; r.Markets[bookId].Stock = 1e6; sim.Run(1); }   // 上の試験と同じ外生供給の置き直し
            double num = 0, den = 0;
            foreach (var p in sim.World.AllPops()) { if (p.IsSoldier) continue; double kids = p.Size * p.AgeShare(5, 15); num += kids * p.EducationFill; den += kids; }
            return (sim.World.Region.Pops[sim.World.Region.TeacherPopIndex].Size, den > 0 ? num / den : 0);
        }
        return (Run(true), Run(false));
    }

    [Fact]
    public void 失業プールは失業者を同階級の稼げる職へ流し資格が無ければ降格する()   // ①''（2026-08-15作者指示・休眠JobSearchRatePerQuarter）の点火経路
    {
        // 双子シム（同シード＝決定論で同一状態）：ON側だけプールが動く＝差分がプールの効果そのもの。
        var off = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var on = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        off.Run(20); on.Run(20);
        on.World.Coef.JobSearchRatePerQuarter = new RatePerQuarter(0.10);
        foreach (var sim in new[] { off, on })
        {
            var r = sim.World.Region;
            var farmer = r.Pops[1]; var worker = r.Pops[r.MeritFromIndex];
            // 農民の半分が失業・労働者の1人あたり所得が農民を大きく上回る世界（工場が生産性で勝つ）を直接セット＝決定論
            farmer.UnemploymentRate = new Share(0.5); farmer.UnemploymentEma = new Share(0.5);   // JobSearchUsesEma点火（2026-08-16）＝プールは慢性失業（EMA）を読む
            farmer.EarnedPerMonth = farmer.LastEarnedPerMonth = new MoneyPerMonth(0.5 * farmer.Size); worker.EarnedPerMonth = worker.LastEarnedPerMonth = new MoneyPerMonth(10.0 * worker.Size);
            farmer.SubsistenceValuePerMonth = new MoneyPerMonth(0);   // (2114) c317hj 前提の置き換え：自給の値も 0（所得＝現金＋自給の値の下でも文の所得の数のまま）
            // 職人は識字0（資格なし）＋半分失業：同階級に入れる職が無い→下層の最良職（労働者）へ降格
            var artisan = r.Pops[r.ArtisanPopIndex];
            artisan.UnemploymentRate = new Share(0.5); artisan.UnemploymentEma = new Share(0.5); artisan.Literacy = 0.0; artisan.EarnedPerMonth = artisan.LastEarnedPerMonth = new MoneyPerMonth(0);
            double pop0 = 0; foreach (var p in r.Pops) pop0 += p.Size;
            Meritocracy.Step(sim.World, sim.World.Coef);
            double pop1 = 0; foreach (var p in r.Pops) pop1 += p.Size;
            Assert.True(System.Math.Abs(pop1 - pop0) < 1e-6 * pop0, "失業プールで人口保存が破れた");
        }
        var ro = off.World.Region; var rn = on.World.Region;
        Assert.True(rn.Pops[1].Size < ro.Pops[1].Size,
            $"失業した農民が稼げる職へ流れない（OFF {ro.Pops[1].Size:F1} / ON {rn.Pops[1].Size:F1}）");
        Assert.True(rn.Pops[rn.ArtisanPopIndex].Size < ro.Pops[ro.ArtisanPopIndex].Size,
            $"資格の無い失業職人が降格しない（OFF {ro.Pops[ro.ArtisanPopIndex].Size:F1} / ON {rn.Pops[rn.ArtisanPopIndex].Size:F1}）");
        Assert.True(rn.Pops[rn.MeritFromIndex].Size > ro.Pops[ro.MeritFromIndex].Size,
            "受け皿（下層の最良職＝労働者）が増えていない");
    }

    [Fact]
    public void 失業プールの着地はsoftmax按分でも動き低温の極限を超えない()   // JobPoolTemperature の経路（(1200) の後は softmax の 1 本・旧の総取りの枝は無い）
    {
        var wta = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());   // 低温の極限（T=1e-9＝ほぼ最良の 1 つへ寄る）
        var soft = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());  // softmax（T=0.15）
        wta.Run(20); soft.Run(20);
        wta.World.Coef.JobSearchRatePerQuarter = new RatePerQuarter(0.10);
        soft.World.Coef.JobSearchRatePerQuarter = new RatePerQuarter(0.10); soft.World.Coef.JobPoolTemperature = 0.15;
        wta.World.Coef.JobPoolTemperature = 1e-9;   // (1206) 比べる対の直し：以前は温度を置かず既定の 0.15 どうしの比べだった
        double before = 0;
        foreach (var sim in new[] { wta, soft })
        {
            var r = sim.World.Region;
            var farmer = r.Pops[1]; var worker = r.Pops[r.MeritFromIndex];
            farmer.UnemploymentRate = new Share(0.5); farmer.UnemploymentEma = new Share(0.5);   // EMA点火に追随
            farmer.EarnedPerMonth = farmer.LastEarnedPerMonth = new MoneyPerMonth(0.5 * farmer.Size); worker.EarnedPerMonth = worker.LastEarnedPerMonth = new MoneyPerMonth(10.0 * worker.Size);
            farmer.SubsistenceValuePerMonth = new MoneyPerMonth(0);   // (2114) c317hj 前提の置き換え：自給の値も 0（所得＝現金＋自給の値の下でも文の所得の数のまま）
            before = farmer.Size;
            Meritocracy.Step(sim.World, sim.World.Coef);
        }
        double movedWta = before - wta.World.Region.Pops[1].Size;
        double movedSoft = before - soft.World.Region.Pops[1].Size;
        Assert.True(movedSoft > 0, "softmax按分で失業農民が全く動かない");
        Assert.True(movedSoft <= movedWta + 1e-9, $"softmax按分が低温の極限より多く流した（低温 {movedWta:F2} / softmax {movedSoft:F2}）");
    }

    // ---- 聖職者の収入と人数（出生の線 (2288) で〈聖職者は世俗化で没落するが消えない〉と差し替えた 3 本・設計 D:/PoB_work/spare_1205/root1226_clergy.md 形 1）
    // 外した試験は、公教育になると聖職者が教育の収入を失って開幕の人数を割る、と主張していた。線の前は緑・出生の線で赤になった（種 53：開幕 182→公教育の後の最小 182）。
    // 外した訳：主張の前提が、この線より前に無くなっていた。(2213) の形〈AI の推奨・確認待ち〉では、教育の法を替えても聖職者の収入は変わらない（SchoolBothTeachTests のカとク）。元の作者の指示（台帳 A148）は〈法を替えても、前の教え方を即座に禁じない〉で、収入の事は言っていない。前の没落は、生まれすぎで貯えが薄まった反動だった。

    [Fact]
    public void 十分の一税の総額が同じなら聖職者の人数が半分の盤の1人の受け取りは2倍()
    {
        (double total, double perCap, double hand) Month(double share)
        {
            var sim = new Simulation(NationConfig.Japan().ToScenario(53), new NullAgent());
            sim.Run(4);
            var w = sim.World;
            Assert.Equal(StateReligionLaw.StateChurch, w.StateReligion);
            w.TaxRate = new Share(0); w.ProgressiveTax = 0; w.PollTax = 0; w.LandTax = 0; w.SocialSecurity = 0; w.SocialSecurityLaw = SocialSecurityLaw.PoorLaw;   // 十分の一税だけを残す
            double mass = 0;
            foreach (var p in w.AllPops())
            {
                p.SetSavings(System.Math.Max(p.Savings.Value, 0) + 10.0 * System.Math.Max(0, p.LastEarnedPerMonth.Value));   // 全員が払い切れる
                if (p.ClassId is PopClass.Peasant or PopClass.Worker or PopClass.Artisan or 12) mass += System.Math.Max(0, p.LastEarnedPerMonth.Value);
            }
            var clergy = w.AllPops().Where(p => p.ClassId == PopClass.Clergy && p.Size > 1e-9).ToList();
            Assert.True(clergy.Count > 1, $"前提：聖職者の居る州が {clergy.Count}");
            foreach (var p in clergy) p.Size *= share;
            var before = clergy.Select(p => p.EarnedPerMonth.Value).ToList();
            Fiscal.Step(w, w.Coef);
            var got = clergy.Select((p, i) => p.EarnedPerMonth.Value - before[i]).ToList();
            double perCap = got.Sum() / clergy.Sum(p => p.Size);
            for (int i = 0; i < clergy.Count; i++) Assert.Equal(1.0, got[i] / clergy[i].Size / perCap, 6);   // 国の全ての聖職者へ頭割り＝州で差が無い
            return (got.Sum(), perCap, 0.05 * mass);
        }
        var full = Month(1.0); var half = Month(0.5);
        Assert.True(full.hand > 0, "前提：大衆の先月の稼ぎが 0");
        Assert.Equal(1.0, full.total / full.hand, 6);   // 総額＝大衆（農民・工場労働者・職人・使用人）の先月の稼ぎの 5%
        Assert.Equal(1.0, half.total / full.total, 9);
        Assert.Equal(2.0, half.perCap / full.perCap, 9);
    }

    /// <summary>日本 1 国を、始めの置き方だけを替えて走らせる（外した試験と同じ盤＝統治 AI・議会と政治の錠なし。種 53 が元の種）。open・end・low＝首都の州の聖職者の開幕・終わり・途中の最小の人数。
    /// earn＝国の聖職者 1 人の先月の手取り÷工場労働者 1 人の先月の手取りを四半期ごとに読み、走りの全部で平均した物（終わりの 1 点を読まない）。</summary>
    private static (double open, double end, double low, double earn, World world) 聖職者の盤(int seed, int quarters, System.Action<World>? alter = null)
    {
        var sim = new Simulation(NationConfig.Japan().ToScenario((ulong)seed), new UtilityAgent());
        var w = sim.World;
        w.ParliamentEnabled = false; w.PoliticalLockEnabled = false;
        alter?.Invoke(w);
        double Clergy() => w.Region.Pops[w.Region.ClergyPopIndex].Size;
        double PerHead(int cls)
        {
            double earned = 0, heads = 0;
            foreach (var p in w.AllPops()) if (p.ClassId == cls) { earned += p.LastEarnedPerMonth.Value; heads += p.Size; }
            return earned / heads;
        }
        double open = Clergy(), low = open, earn = 0;
        for (int q = 0; q < quarters; q++)
        {
            sim.Run(1);
            low = System.Math.Min(low, Clergy());
            earn += PerHead(PopClass.Clergy) / PerHead(PopClass.Worker) / quarters;
        }
        return (open, Clergy(), low, earn, w);
    }

    /// <summary>法→十分の一税→聖職者の稼ぎ、の鎖の前半だけを見る。人数の差は主張しない：聖職者の出が稼ぎでなく貯えを読む今は、200 四半期では双子の人数に決まった差が無い（下の止める印）。
    /// 半分の線の訳：聖職者の稼ぎの 7〜9 割が十分の一税（root1226_clergy.md §1 の日本）。〈人は残る〉は人が消えない事の見張りで、出の仕組みの証拠ではない。</summary>
    [Theory]
    [InlineData(53)]
    [InlineData(54)]
    [InlineData(55)]
    public void 十分の一税が0の双子は聖職者1人の稼ぎが在る側の半分に届かず人は残る(int seed)
    {
        var church = 聖職者の盤(seed, 200);
        var none = 聖職者の盤(seed, 200, w => w.Coef.TitheRate = new Share(0));
        Assert.Equal(church.open, none.open);
        Assert.Equal(1.0, Privileges.TitheDegree(church.world, church.world.Coef));   // 前提：在る側は 200 四半期の後も国教のまま
        string nums = $"工場労働者 1 人の稼ぎに対する比：在る側 {church.earn:F2}・0 の側 {none.earn:F2}／人数：開幕 {church.open:F1}・在る側 {church.end:F1}（最小 {church.low:F1}）・0 の側 {none.end:F1}（最小 {none.low:F1}）";
        Assert.True(System.Math.Min(church.low, none.low) > 0.1, $"聖職者が居なくなった（{nums}）");
        Assert.True(none.earn < 0.5 * church.earn, $"十分の一税が 0 でも聖職者の稼ぎが在る側の半分より多い（{nums}）");
    }

    [Fact(Skip = "本当の不具合：聖職者の出が、稼ぎでなく貯えを読む（Meritocracy の専用の門と上流の転落）＝十分の一税が 3 割や 0 へ減っても人が職を離れず、開幕を割らない（種 53・200 四半期：開幕 182・国教の側 257・信仰の自由の側 268・十分の一税 0 の側 250 千人）。直す線は D:/PoB_work/spare_1205/root1226_clergy.md 形 2〈AI の推奨・確認待ち〉。盤や閾値を替えて緑にしない。"
        + "経緯：この場所に在った〈聖職者は世俗化で没落するが消えない〉は、線の前は緑で、出生の線 (2288) で赤になったので差し替えた。前の主張の前提〈公教育になると教育の収入を失う〉は、(2213) から既に無かった（教育の法を替えても聖職者の収入は変わらない＝(2213) の形〈AI の推奨・確認待ち〉）")]
    public void 十分の一税が3割と0の双子は聖職者が国教の側より順に少なく開幕も割るが人は残る()
    {
        var church = 聖職者の盤(53, 200);
        var free = 聖職者の盤(53, 200, w => { w.StateReligion = StateReligionLaw.ReligiousFreedom; w.Policy.StateReligion = StateReligionLaw.ReligiousFreedom; });
        var none = 聖職者の盤(53, 200, w => w.Coef.TitheRate = new Share(0));
        Assert.Equal((church.open, church.open), (free.open, none.open));
        Assert.Equal((StateReligionLaw.StateChurch, StateReligionLaw.ReligiousFreedom), (church.world.StateReligion, free.world.StateReligion));   // 前提：どちらの法も動いていない
        string nums = $"開幕 {free.open:F1}・国教の側 {church.end:F1}・信仰の自由の側 {free.end:F1}（最小 {free.low:F1}）・十分の一税 0 の側 {none.end:F1}（最小 {none.low:F1}）";
        Assert.True(free.end < church.end, $"十分の一税が 3 割の側で聖職者が少なくない（{nums}）");
        Assert.True(none.end < free.end, $"十分の一税が 0 の側で聖職者が 3 割の側より少なくない（{nums}）");
        Assert.True(free.low < free.open && none.end < none.open, $"十分の一税が減っても聖職者が開幕を割らない（{nums}）");
        Assert.True(System.Math.Min(free.low, none.low) > 0.1, $"聖職者が居なくなった（{nums}）");
    }

    [Fact]
    public void 転落物差し改革で所得に見合う資産の貴族は没落しない()   // rank7（点火0.3）のON経路＝テストは効果を明示するため1.0で検証：アンカーを「他人の平均」から「自分の年所得」へ
    {
        // ⚠2026-09-26：旧名「結晶資産持ち貴族は没落しない」は rank7(a)（結晶資産 IlliquidWealth 込みの判定資産）を見ていたが、
        //   結晶資産は休眠の枝だけが書き実走では常に0だった＝欄ごと削除（dorm-24）。残る生きた部分＝(b) のアンカーを見る番人へ置き換えた。
        // 双子シム（同シード＝決定論で同一状態）：ON側だけ物差しが変わる＝差分が改革の効果そのもの。
        var off = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var on = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        off.Run(20); on.Run(20);
        off.World.Coef.FallAnchorReform = 0;    // OFF側を明示ピン（2026-08-16に既定0→0.5で点火済み＝対照は明示しないと番人が空洞化する）
        on.World.Coef.FallAnchorReform = 1.0;   // ON側は効果を可視化する全強度（実運用の既定は0.3）
        double[] size0 = new double[2], size1 = new double[2];
        int si = 0;
        foreach (var sim in new[] { off, on })
        {
            var r = sim.World.Region;
            int nobleIdx = -1;   // 貴族＝聖職者でない閉鎖階級
            for (int i = 0; i < r.Pops.Count; i++) if (r.Pops[i].Closed && i != r.ClergyPopIndex) { nobleIdx = i; break; }
            Assert.True(nobleIdx >= 0, "閉鎖階級（貴族）が見つからない");
            var noble = r.Pops[nobleIdx];
            // 「資産は平均の半分・年所得も平均資産の半分」の貴族を直接セット（決定論）。
            // 旧物差し：Savings/Size=0.5×avg < 0.8×avg ＝転落圏。新物差し：資産 0.5×avg ≥ 0.8×年所得(=0.5×avg) ＝安泰（所得に見合う資産）。
            for (int it = 0; it < 6; it++)   // Savingsを書くと平均自身が動く＝数回の反復で不動点へ
            {
                double totalSav = 0, total = 0;
                foreach (var p in r.Pops) { totalSav += System.Math.Max(0, p.Savings.Value); total += p.Size; }
                noble.SetSavings(0.5 * (totalSav / total) * noble.Size);
            }
            double avgF; { double totalSav = 0, total = 0; foreach (var p in r.Pops) { totalSav += System.Math.Max(0, p.Savings.Value); total += p.Size; } avgF = totalSav / total; }
            noble.EarnedPerMonth = noble.LastEarnedPerMonth = new MoneyPerMonth(Calendar.PerYearToPerMonth(0.5 * avgF * noble.Size));   // 年所得/人 ＝ 平均貯蓄/人の半分（アンカーの言語）
            noble.LastEarnedPerMonth = noble.EarnedPerMonth;
            Assert.True(noble.Savings.Value / noble.Size < sim.World.Coef.UpperFallThreshold * avgF, "セットアップ不足：旧物差しの転落圏に居ない");
            size0[si] = noble.Size;
            Meritocracy.Step(sim.World, sim.World.Coef);
            size1[si] = r.Pops[nobleIdx].Size;
            si++;
        }
        Assert.True(size1[0] < size0[0] - 1e-9, $"旧物差しで貧窮貴族が転落しない（{size0[0]:F2}→{size1[0]:F2}）＝前提が崩れた");
        Assert.True(size1[1] > size0[1] - 1e-9, $"改革ONで所得に見合う資産の貴族が幽霊転落した（{size0[1]:F2}→{size1[1]:F2}）");
    }

    [Fact]
    public void 性別運搬は閉じた専門職へ女性を運ばず教師へは運ぶ()   // rank12（点火1.0・2026-08-16）のON経路
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(20);
        var w = sim.World; var c = w.Coef; var r = w.Region;
        w.WomenRights = WomenRightsLaw.None;   // 権利の梯子なし＝専門職（技師/官僚/医者）の access=0
        w.WomenWageRetention = 0.0;
        // ①昇格だけを残して隔離（他の移動機構は率0）
        c.JobSearchRatePerQuarter = new RatePerQuarter(0); c.PettyEntryRatePerQuarter = new RatePerQuarter(0);
        c.MiddleExitRatePerQuarter = new RatePerQuarter(0); c.UpperFallRatePerQuarter = new RatePerQuarter(0); c.CapitalRiseRatePerQuarter = new RatePerQuarter(0);
        var worker = r.Pops[r.MeritFromIndex];
        var eng = r.Pops[r.MeritToIndex];
        Assert.True(r.TeacherPopIndex >= 0, "教師popが無い");
        var teacher = r.Pops[r.TeacherPopIndex];
        worker.Literacy = 1.0; worker.EarnedPerMonth = worker.LastEarnedPerMonth = new MoneyPerMonth(1.0 * worker.Size); worker.SetAdultFemaleShare(0.6);
        eng.SetAdultFemaleShare(0.02); teacher.SetAdultFemaleShare(0.25);   // 初期符号化と同じ性別分離（技師0.02・教師0.25＝20歳以上の層）
        static double Fem(Pop p) => p.AgeShare(Pop.Layout.AdultAge, double.PositiveInfinity, 1) / p.AgeShare(Pop.Layout.AdultAge, double.PositiveInfinity);   // 大人の境（8層は20歳・11層は21歳＝性別の門 SetAdultFemaleShare と同じ層の境）
        foreach (var p in r.Pops) if (p.IsModernElite) { p.EducationFill = 1.0; }
        eng.EarnedPerMonth = eng.LastEarnedPerMonth = new MoneyPerMonth(10.0 * eng.Size); teacher.EarnedPerMonth = teacher.LastEarnedPerMonth = new MoneyPerMonth(10.0 * teacher.Size);
        double engSize0 = eng.Size, teaSize0 = teacher.Size;
        // 保存されるのは女性の人数（年齢の層の女の層×規模・2026-09-30 段4e 後半＝移し方は層×性ごとの人数を足す）
        double femMass0 = 0; foreach (var p in r.Pops) femMass0 += p.AgeShare(0, double.PositiveInfinity, 1) * p.Size;
        Meritocracy.Step(w, c);
        Assert.True(eng.Size > engSize0 + 1e-9, "技師への昇格が起きない（前提が崩れた）");
        Assert.True(teacher.Size > teaSize0 + 1e-9, "教師への昇格が起きない（前提が崩れた）");
        // 技師行きコホートは女性0（access=0）＝技師の女性比は流入で薄まる。教師行き（access=1.0）は従来どおりsrc平均0.6を運ぶ＝教師の女性比は上がる。
        Assert.True(Fem(eng) < 0.02, $"閉じた専門職の女性比が薄まらない（技師 {Fem(eng):F4}）");
        Assert.True(Fem(teacher) > 0.25, $"教師行きコホートの女性比が運ばれていない（教師 {Fem(teacher):F4}）");
        double femMass1 = 0; foreach (var p in r.Pops) femMass1 += p.AgeShare(0, double.PositiveInfinity, 1) * p.Size;
        Assert.True(System.Math.Abs(femMass1 - femMass0) < 1e-6 * System.Math.Max(1.0, femMass0),
            $"性別の選抜運搬で女性の総量が保存されない（{femMass0:F2}→{femMass1:F2}）");
    }

    /// <summary>★人の移し方の1本（2026-09-30 処理の一元化 段4e I・<c>Pop.Blend</c>）：女性比は「成人のうちの女性の割合」＝移る組と受け手を**成人数**で混ぜる
    /// （成人の女性の数が保存される）。旧＝5つの写し（州の中・社会移動・州の間・越境・招聘）が子供込みの規模で重み付けた＝子供比の違う組では女性の数がずれた
    /// （Military の G11#2 の直しが5つに届いていなかった）。盤面＝子供の多い村（子供比 0.5・女性比 0.5）から子供のいない POP（女性比 0.2）へ40人。
    /// ⚠突然変異「規模で重み付ける」で赤。</summary>
    [Theory]
    [InlineData(8)]
    [InlineData(11)]
    public void 人の移し方は女性比を成人数で混ぜ成人の女性の数を保存する(int bands)
    {
        // ★年齢の層（2026-09-30 段4e 後半）：性は層の中＝移し方は層×性の人数を足すだけ＝成人数で混ぜる形が構造で出る
        // ★(490) 配列は層の器（配列の長さから引く）で組む＝8層でも11層でも同じ主張（旧は 8 層の 16 本を直書きし、11 層の既定のプロセスでも 8 層の算術を叩いていた）。環境変数に依らず 2 つの器を並べて回す
        var lay = bands == 8 ? AgeLayout.Bands8 : AgeLayout.Bands11;
        double[] Mix(double kids, double adultMale, double adultFemale)   // 子供（大人に入る年齢より下の層）に kids を層の数で均等・大人の最初の層に男女を置く（和 = kids + adultMale + adultFemale）
        {
            var a = new double[2 * lay.Bands];
            for (int b = 0; b < lay.AdultFirstBand; b++) { a[2 * b] = kids / lay.AdultFirstBand / 2.0; a[2 * b + 1] = kids / lay.AdultFirstBand / 2.0; }
            a[2 * lay.AdultFirstBand] = adultMale; a[2 * lay.AdultFirstBand + 1] = adultFemale;
            return a;
        }
        double FemaleAdults(Pop p) => Pop.AgeShareOf(p.Ages, lay.AdultAge, double.PositiveInfinity, 1) * p.Size;
        double Fem(Pop p) => Pop.AgeShareOf(p.Ages, lay.AdultAge, double.PositiveInfinity, 1) / Pop.AgeShareOf(p.Ages, lay.AdultAge, double.PositiveInfinity, -1);   // 大人の境（8層は20歳・11層は21歳＝性別の門 SetAdultFemaleShare と同じ層の境）
        var from = new Pop { Size = 100, Ages = Mix(0.5, 0.25, 0.25) };   // 子供が半分・大人は男女半々
        var to = new Pop { Size = 100, Ages = Mix(0.0, 0.8, 0.2) };   // 子供がいない・大人の女性比 0.2
        double fem0 = FemaleAdults(from) + FemaleAdults(to);
        Pop.Blend(from, to, 40);
        // 受け手＝大人 100＋20（移る40人のうち大人20）・女性 20＋10 → 30/120＝0.25（規模で重み付けると (0.2×100＋0.5×40)/140＝0.2857）
        Assert.Equal(0.25, Fem(to), 12);
        Assert.Equal(20.0 / 140.0, Pop.AgeShareOf(to.Ages, 0, lay.AdultAge, -1), 12);
        Assert.Equal(0.5, Fem(from), 12);   // 選抜の無い移動は送り手の構成を1ビットも動かさない
        Assert.Equal(fem0, FemaleAdults(from) + FemaleAdults(to), 9);
    }
}
