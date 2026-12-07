#!/usr/bin/env bash
# (1688) 合流の腕 Z（m1684/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0〕・木は予言・tg・fh を合わせ cl を入れない使い捨ての木 wt_m1688z・作業は D:）。並列の線は無い＝POB_PAR* は立てない。
#   宣言：--tests-delta -9（tg 0・fh −9）・--saveleak --ng --stage2。--cost-allow・--grown-ok・--added-tables なし（tg・fh の事前登録 [4] の宣言）。cl（+8・旗 CollapseLoserFullWeary）は腕 Z の外。
#   [CallerLineNumber] の鍵：tg は PlayText.cs の ActiveWarLine の文字列だけ＝ずれ 0。fh は FactionSnapshot.cs −1・InternationalMarket.cs −1・PopDecision.cs −3・InstrumentsStProc.cs −2・InstrumentsDiscontent.cs −1・InstrumentsFacfloor2.cs −1 行ほか＝鍵が動く表は既知の揺れ（fh の事前登録）。
#   [CallerLineNumber] の鍵：tv は SimCore の PlayText.cs の末に関数を足すだけ＝ずれ 0。fk は BilateralMarket.cs −12・MultiNationSim.cs −4・Meritocracy.cs −1 行＝鍵が動く表は既知の揺れ（fk の事前登録）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1688_work/identz.mark bash scripts/instruments/m1688/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0
W=D:/PoB_work/m1688_work
export TEMP=D:/PoB_work/m1688z_tmp TMP=D:/PoB_work/m1688z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1688z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1688z $(date '+%F %T')" > D:/PoB_work/heavy_m1688z.run
bash scripts/instruments/ident/ident.sh run m1688z --tree D:/PoB_work/wt_m1688z --work D:/PoB_work/ident_m1688z --saveleak --ng --save 20261207 --stage2 --tests-delta ${TD:--9}
RC=$?
rm -f D:/PoB_work/heavy_m1688z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
