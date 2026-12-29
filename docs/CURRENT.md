# ★★★ CURRENT — 今の基線（⚠ 常に上書き・★ 追記しない）

> ★ **次の一手**：`docs/202609/00_未着手_部分実装_差し戻し_一覧_20260906.md` の〈次の波（波NNN〜）〉の行のうち波の番号が最大の行（済んだ行は `docs/history/00_一覧_書庫_20261222.md`・何を入れたかは実装ログの末尾の節）。
> ★ 今の基線は m2388（木 defab8005・種 1〜20 が同じ木・`measurements/b10_20261229_m2388_ins`〔M〕・`b10s11_20261229_m2388_ins`〔S11〕・`b5_20261229_m2388`〔素〕・`ng2388_20261229`・生 D:/PoB_work/keep_2388 の base_ins と a11）。m2384 との違いは、mbilln_s の healthcareQ の意味（0.5×医者の役務の充足）だけ（表の名と列は同じ）。1900〜49 年の人口は日本・アメリカ・清で約 0.8〜0.95 倍。m2381 との違いは、urxpd_s（7 列が消え、fedBound・wFed・wFoodCost の 3 列が入り、流れと z の式が替わった）と、f2_s の二重計上の許しの式だけ＝直に比べない。m2376 までとの違いは、armsfill_s の AffordShare（弾薬・小銃・大砲・馬の列）の意味（(2377) から、必要の費用でなく望む量の費用〔必要×値段の門×値段〕で割った値）、作り直した capskip_s（国×四半期の 1 行）、列を替えた trnation_s（railTargetIndex は陸の荷だけ）、portch_s から消えた 2 列、region_s の transportCapEnd→seaCapEnd、port_s の tradePotentialWeight と律速率の意味（海の荷だけ）＝どれも直に比べない。m2371 との違いは、mbilln_s の右端の 3 列（confidenceQ・heatQ・policyRateQ）だけ（消えた列と意味が変わった列は無い）。m2366 との違いは、cearn_s から消えた列 estateDebtSettledPerQuarter（値は全て 0 だった）と、種 11〜20 の生に増えた表 mbilln_s だけ（意味が変わった列は無い）。m2361 との違いは、femp_s から消えた列 actualStruct と、anchor_s から消えた列 activeRegionsN だけ（表の名は同じ・意味が変わった列は無い）。m2357 までとの違いは、capvan_s の lockOwnerBudgetN と f2_s の〈籠の費用が手元を超える〉側の意味（翌月の食の代金を残した後の手元で数える＝直に比べない。表の名と列は同じ）。m2349 との違いは、lwk_s の右端の 3 列（lawReachShare・lawHoursMulIndex・lawHoursCode）、osolve_s から消えた列 crisisFlag と goldCoverActiveFlag、trstat_s の P 行の value の意味（需要＋産出の重み・量 0 の財は前の値で止まる・切りなし＝直に比べない）。m2344 との違いは、armsfill_s の戦時の行の AffordShare・OrderQty・GotQty の意味（弾薬と馬は平時の必要まで買い、上乗せは武器庫の財だけ＝直に比べない。表の名と列は同じ）。m2339 までとの違いは、ideology_s の右端の 9 列（意識と新聞の届きと得票）と、relief_s の列 paid の名が askedTimesRate に替わった事（請求×支払い率で組んだ数＝払いの証拠に使わない）。m2335 までとの違いは、新しい表 relief_s、sf_s から消えた pensionToSoldiersCum、意味が変わった fiscal_s の claimWelfarePerMonth と claimPensionPerMonth＝直に比べない。検査〈工業化の差別化〉は (2337) で消えた（合格基準は 7 項）。m2330 までとの違いは、invade_s の右端の 25 列。世界の実質の産出は m2330 で 2.5 倍前後になった＝m2326 までの NG や成績と直に比べない。m2326 までとの違いは、新しい表が pbuild_s・mbill_s・mbilln_s・mbillc_s、列が変わった表が merch_s・hdroom_s・capvan_s・fslot_s・arrears_s・clsflow_s・conscripttgt_s・soldiervac_s。armsfill_s の弾薬と馬の寄与の列と、equipden_s の consumedGotQty・equipFillOldShare・readinessOldShare は意味が変わった＝m2321 までと直に比べない。m2316 までとの違いは、cearn_s の右端の 3 列（商人の居ない州の数え）。cearn_s の billBlockedClearings・billWithHeirDebtClearings・emptyDebtAfterEstate は数え方が変わった＝m2316 と比べない。m2311 までとの違いは、f2_s の右端の 17 列（再開の注文と食の代金）と、capvan_s の lkBudget0・lkBudgetPos の意味。m2306 までとの違いは、cearn_s の右端の 1 列 merchantStockSalesPerQuarter。portch_s の使う港と減衰の列は (2306) で意味が変わった＝m2301 までと直に比べない。財は m2301 から 122（錫鉱を消した）＝m2296 までとは財の名で合わせ、〈下流の無い財〉とハーネス不合格は錫鉱を除いて比べる。セーブの印は POBSIM4（古いセーブは開けない）。成績表の〈損失financing率〉〈計上外〉と cpeace の取り分の列は m2286 までと直に比べない。表を選ばない走りでは inheritintent_s と inheritpar_s が出ない。clsflow_s は列が 6 つ増えた＝m2281 と列の番号で比べない。pop_s の死の列と分母は兵を含む＝m2276 までと直に比べない。成績表の〈下流の無い財〉とハーネス不合格は m2271 までの印字と直に比べない。貿易÷GDP は m2266 まで、〈人口の倍率〉は m2241 まで、順位・政変・恐慌・落ち込み・国家の出入りは m2236 までと比べない。
> ★ **触らない所**：連結の回が走っている間は main の作業ツリー・他の担当の worktree・台帳・名簿・覚え書き。D: と E: の削除の許可は下。
> ⚠ これは【今の数値】の 1 枚。セッションを開いたら README §1 の次にここを読む。

★★★ **実装側が測定のたびに上書きすること**（⚠ 追記すると `HANDOFF.md〔削除済み・git の履歴にある〕` の二の舞になる）。

> ★★★ **作者 2026-12-05「D・Eドライブの削除は自由にしてください。ただし、PoB関係のファイルに限ります」（10-23 にも同じ許可）**：D: と E: の PoB の物は作者に聞かずに消してよく、消した物は報告に書く。対象外は PoB 以外の物・E:/PoB_archive/・E: のゲームのフォルダ・別のセッションの物（wt_uifix*・wt_lx*・lx_work ほか）・保留の材料として残すと決めた物（keep_1550_rej・c160im_work ほか）。合流が消すのは、作者のセッションの段 ② の古い keep（新しい keep の keepsum を確かめた後・次の合流の床に届かない時だけ）と、自分の作った物だけ。

---

⚠ 18 行目以降（前の更新の行・基線の行・旧の節）は `docs/CURRENT_書庫.md〔削除済み・git の履歴にある〕` へ移した（中身と並びは元のまま）。新しい合流は最終更新の行を最上段に置き、前の更新の行は最新の 1 本だけ残し、他は書庫の先頭へ移す（2026-12-01 (1487)）。

# 1. ★ ソース

| ★ 項目 | ⚠ 値 | ★ 出典 |
|---|---|---|
| ★ **最終更新（main へ合流済み）** | ⚠ **2026-12-29（(2388) 合流（波377）＝恒等の線 c377sm〔(2387) 試験の番人・古い読み手・注〕・c377dm〔(2386) 旧世代の設備の 2 欄・稼働の量・旗 LaborFloorOffGate を消す〕と、挙動の線 c377hc〔(2385) 扶養力の医療の値を 0.5×医者の役務の充足の 1 行へ〕を採った＝新しい基線 m2388・外した線は無い・残る保留は前からの rf・al・gm・名簿の残 291）** 詳細は実装ログ (2388)。 |
| 数（試験・国・州・財） | ⚠ 試験 **5843**（Category!=FullLength・`ident.cfg` の TESTS_NONFULL）＋FullLength **6**（TESTS_FULL）・国 **61**・州 **308**（本国州 227＋植民地起源 81）・財 **122**（主食 5・日用品 24・奢侈品 12・中間財 55・生産財 18・サービス 8） | `scripts/instruments/ident/ident.cfg`・`world.json`・`goods.json`（数を変える合流がこの行だけ直す） |
