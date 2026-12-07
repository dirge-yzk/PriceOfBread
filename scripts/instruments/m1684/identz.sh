#!/usr/bin/env bash
# (1684) 合流の腕 Z（m1680/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0〕・木は予言・tv・fk を合わせ uw を入れない使い捨ての木 wt_m1684z・作業は D:）。並列の線は無い＝POB_PAR* は立てない。
#   宣言：--tests-delta -2（tv +7・fk −9）・--cost-allow〈清算：A-1 の生産者の一覧と〉〈清算：A-1 の写しを 0 へ戻した生産者〉（fk の事前登録の宣言＝MultiNationSim.cs の CostLedger.Names の 2 行の名から旗名を消した・件数は同じ）・--saveleak --ng --stage2。
#   他の宣言なし（--grown-ok・--added-tables なし＝tv は計器の表に触れない）。uw（+9・旗 UnificationWarOutlook）は腕 Z の外。
#   [CallerLineNumber] の鍵：tv は SimCore の PlayText.cs の末に関数を足すだけ＝ずれ 0。fk は BilateralMarket.cs −12・MultiNationSim.cs −4・Meritocracy.cs −1 行＝鍵が動く表は既知の揺れ（fk の事前登録）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1684_work/identz.mark bash scripts/instruments/m1684/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0
W=D:/PoB_work/m1684_work
export TEMP=D:/PoB_work/m1684z_tmp TMP=D:/PoB_work/m1684z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1684z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1684z $(date '+%F %T')" > D:/PoB_work/heavy_m1684z.run
bash scripts/instruments/ident/ident.sh run m1684z --tree D:/PoB_work/wt_m1684z --work D:/PoB_work/ident_m1684z --saveleak --ng --save 20261207 --stage2 --tests-delta ${TD:--2} --cost-allow "清算：A-1 の生産者の一覧と,清算：A-1 の写しを 0 へ戻した生産者"
RC=$?
rm -f D:/PoB_work/heavy_m1684z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
