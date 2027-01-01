namespace PriceOfBread.SimCore;

/// <summary>(1256) 計器のフックを表ごとに閉じる：書く表がどれも選ばれていなければ真偽が偽＝フックの入口で積算ごと飛ぶ。CearnOn と同じ static bool で、SelectTables・Configure・型の初期化で決め直す（呼びごとに HashSet を引かない）。共有する状態を持つ組は 1 つの bool に束ねる（対応表 measurements/m1256_*_hookmap.tsv）。</summary>
internal static class Tg
{
    internal static bool Admin = true;
    internal static bool AiBuild = true;
    internal static bool Anchor = true;
    internal static bool Arms = true;
    internal static bool ArmsCopy = true;   // (2453) armsfill_s・equipden_s（決算が使う値段と車両の控え InstrumentsArms.ArmsHead）
    internal static bool Arrears = true;   // (1599) arrears_s
    internal static bool Basisx = true;
    internal static bool BuyShadow = true;
    internal static bool Cede = true;
    internal static bool Capskip = true;
    internal static bool Capvan = true;   // (1736) capvan_s
    internal static bool Cess = true;
    internal static bool Clock = true;
    internal static bool Dipcool = true;
    internal static bool Discontent = true;
    internal static bool Divhost = true;
    internal static bool Fd = true;
    internal static bool Femp = true;
    internal static bool Osolve = true;   // (1712) c210os osolve_s
    internal static bool Coup = true;   // (1599) coupgate_s
    internal static bool Armycmd = true;   // (1749) armycmd_s
    internal static bool Cwend = true;   // (1359)
    internal static bool Lawstep = true;   // (1372)
    internal static bool Idn = true;
    internal static bool Inherit = true;   // (2284) inheritintent_s・inheritpar_s（州の移りの控え InheritAccs・InheritRegs・InheritOwnStarts の入口）
    internal static bool Invfin = true;   // (1478) invfin_s・invfinr_s
    internal static bool LawGate = true;
    internal static bool Lw = true;
    internal static bool Lwk = true;
    /// <summary>(1771) 労働の控え（hook A・B）の門＝lwk_s 系の表か labor_s のどれかが選ばれている時。表 lwk_s を書く門 Lwk とは別（labor_s だけで lwk_s を書かない）。</summary>
    internal static bool LwkRec = true;
    internal static bool Mintcap = true;
    internal static bool Pe = true;   // (2254) priceelas_s・pebudget_s
    internal static bool Pc = true;   // (1483) pband_s・pclear_s・pcost_s・ppower_s・pstaple_s
    internal static bool PopClose = true;
    internal static bool PopYear = true;   // (2054) popyear_s
    internal static bool Marryin = true;   // (2196) marryin_s
    internal static bool Farmslot = true;   // (2224) farmslot_s
    internal static bool Timeuse = true;   // (2414) timeuse_s
    internal static bool Paysale = true;
    internal static bool Portch = true;
    internal static bool Facfloor2 = true;   // (1435)
    internal static bool Hdroom = true;   // (1581) hdroom_s
    internal static bool Imcap = true;   // (1592) imcap_s
    internal static bool Pxstep = true;
    internal static bool Rnd = true;   // (1599) rnd_s
    internal static bool Rk = true;
    internal static bool Fiscal = true;   // (1603) fiscal_s
    internal static bool Stock = true;   // (1603) stock_s
    internal static bool Class = true;   // (1603) class_s
    internal static bool Burscan = true;   // (1603) burscan_s
    internal static bool Epi = true;   // (1603) epi_s
    internal static bool Lrlock = true;   // (1603) lrlock_s
    internal static bool Slotcmp = true;   // (1607) slotcmp_s
    internal static bool RouteKm = true;   // (1549) migration_s・xmig_s の routeKm が清算の写しを引く
    internal static bool SatNeeds = true;
    internal static bool F2 = true;   // (1714) c211f2 f2_s
    internal static bool Sb = true;
    internal static bool Scalars = true;
    internal static bool Sf = true;
    internal static bool Silverst = true;
    internal static bool SoldierVac = true;
    internal static bool Subst = true;
    internal static bool U4 = true;
    internal static bool Wexit = true;   // (1599) wexit_s（Cede の群の中の 1 表）
    internal static bool War = true;

    static Tg() { Refresh(); }

    /// <summary>選びの今の値（Instruments.Wants）から全ての bool を決め直す。</summary>
    internal static void Refresh()
    {
        Admin = Instruments.Wants("admrule_s");
        AiBuild = Instruments.Wants("aib_s");
        Anchor = Instruments.Wants("anchor_s");
        Arms = Instruments.Wants("armsfill_s");
        ArmsCopy = Arms || Instruments.Wants("equipden_s");   // (2453)
        Arrears = Instruments.Wants("arrears_s");   // (1599)
        Basisx = Instruments.Wants("cearn_s") || Instruments.Wants("cpop_s") || Instruments.Wants("landsale_s") || Instruments.Wants("landshare_s");
        BuyShadow = Instruments.Wants("minecap_s") || Instruments.Wants("nationgood_s") || Instruments.Wants("prodcap_s") || Instruments.Wants("recipeout_s") || Instruments.Wants("s4cost_s") || Instruments.Wants("sellr_s") || Instruments.Wants("t1buy_s") || Instruments.Wants("tb_s") || Instruments.Wants("tradeskip_s") || Instruments.Wants("trnation_s") || Instruments.Wants("trrail_s") || Instruments.Wants("trroute_s") || Instruments.Wants("trstat_s") || Instruments.Wants("tskshadow_s") || Instruments.Wants("tsreg_s");
        Cede = Instruments.Wants("cederule_s") || Instruments.Wants("cpeace_s") || Instruments.Wants("wexit_s") || Instruments.Wants("crownpc_s") || Instruments.Wants("dep_s") || Instruments.Wants("formation2_s") || Instruments.Wants("formhold_s") || Instruments.Wants("ideology_s") || Instruments.Wants("imp_s") || Instruments.Wants("monai_s") || Instruments.Wants("mongood_s") || Instruments.Wants("monlaw_s") || Instruments.Wants("parlseat_s") || Instruments.Wants("poppref_s") || Instruments.Wants("rule_s") || Instruments.Wants("tensionwhy_s") || Instruments.Wants("unifwar_s") || Instruments.Wants("warband_s") || Instruments.Wants("warentry_s") || Instruments.Wants("warpair_s");
        Capskip = Instruments.Wants("capskip_s");
        Cess = Instruments.Wants("cess_s") || Instruments.Wants("cessp_s");
        Clock = Instruments.Wants("clock_s");
        Dipcool = Instruments.Wants("dipcool_s");
        Discontent = Instruments.Wants("dcont_s");
        Divhost = Instruments.Wants("divhost_s");
        Fd = Instruments.Wants("fd_s");
        Femp = Instruments.Wants("femp_s");
        Osolve = Instruments.Wants("osolve_s");   // (1712)
        Coup = Instruments.Wants("coupgate_s");   // (1599)
        Armycmd = Instruments.Wants("armycmd_s");   // (1749)
        Cwend = Instruments.Wants("cwend_s");   // (1359)
        Lawstep = Instruments.Wants("lawstep_s");   // (1372)
        Idn = Instruments.Wants("idn_s");
        Inherit = Instruments.Wants("inheritintent_s") || Instruments.Wants("inheritpar_s");   // (2284)
        Invfin = Instruments.Wants("invfin_s") || Instruments.Wants("invfinr_s");   // (1478)
        LawGate = Instruments.Wants("lawgate_s");
        Lw = Instruments.Wants("labor_s");
        Lwk = Instruments.Wants("lwk_s") || Instruments.Wants("pop_s") || Instruments.Wants("urxpd_s") || Instruments.Wants("urxrt_s");
        LwkRec = Lwk || Lw;   // (1771)
        Mintcap = Instruments.Wants("mintcap_s") || Instruments.Wants("mintreg_s");
        PopClose = Instruments.Wants("popclose_s");
        PopYear = Instruments.Wants("popyear_s");   // (2054)
        Marryin = Instruments.Wants("marryin_s");   // (2196)
        Farmslot = Instruments.Wants("farmslot_s");   // (2224)
        Timeuse = Instruments.Wants("timeuse_s");   // (2414)
        Paysale = Instruments.Wants("paysale2_s");
        Capvan = Instruments.Wants("capvan_s");   // (1736)
        Pe = Instruments.Wants("priceelas_s") || Instruments.Wants("pebudget_s");   // (2254)
        Pc = Instruments.Wants("pband_s") || Instruments.Wants("pclear_s") || Instruments.Wants("pcost_s") || Instruments.Wants("ppower_s") || Instruments.Wants("pstaple_s");   // (1483)
        Portch = Instruments.Wants("portch_s");
        Facfloor2 = Instruments.Wants("facfloor2_s");   // (1435)
        Hdroom = Instruments.Wants("hdroom_s");   // (1581)
        Imcap = Instruments.Wants("imcap_s");   // (1592)
        Pxstep = Instruments.Wants("pxstep_s");
        Rnd = Instruments.Wants("rnd_s");   // (1599)
        Lrlock = Instruments.Wants("lrlock_s");   // (1603)
        Slotcmp = Instruments.Wants("slotcmp_s");   // (1607)
        Epi = Instruments.Wants("epi_s");   // (1603)
        Burscan = Instruments.Wants("burscan_s");   // (1603)
        Class = Instruments.Wants("class_s");   // (1603)
        Stock = Instruments.Wants("stock_s");   // (1603)
        Fiscal = Instruments.Wants("fiscal_s");   // (1603)
        Rk = Instruments.Wants("nation_s") || Instruments.Wants("rponset_s") || Instruments.Wants("rulepeace_s") || Instruments.Wants("rulepower_s") || Instruments.Wants("score_s");
        RouteKm = Instruments.Wants("migration_s") || Instruments.Wants("xmig_s");
        SatNeeds = Instruments.Wants("satneeds_s");
        F2 = Instruments.Wants("f2_s");   // (1714)
        Sb = Instruments.Wants("sbu_s");
        Scalars = Instruments.Wants("scalars_s");
        Sf = Instruments.Wants("sf_s");
        Silverst = Instruments.Wants("silverst_s");
        SoldierVac = Instruments.Wants("soldiervac_s");
        Subst = Instruments.Wants("subst_s");
        U4 = Instruments.Wants("consf_s");
        Wexit = Instruments.Wants("wexit_s");   // (1599)
        War = Instruments.Wants("wars_s") || Instruments.Wants("warpolity_s") || Instruments.Wants("invade_s") || Instruments.Wants("warentry_s") || Instruments.Wants("warpair_s") || Instruments.Wants("warband_s");
    }
}
