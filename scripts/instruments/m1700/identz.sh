#!/usr/bin/env bash
# (1700) 合流の腕 Z（m1696/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0〕・木は予言・pr・fk を合わせ gt を入れない使い捨ての木 wt_m1700z・作業は D:）。並列の線は無い＝POB_PAR* は立てない。
#   宣言：--tests-delta +2（pr +5・fk −3）・--saveleak --ng --stage2。--cost-allow・--grown-ok・--added-tables なし（pr・fk の報告の宣言）。gt（+7・旗 WarGateSkipsThreat・--grown-ok warpair_s）は腕 Z の外。
#   [CallerLineNumber] の鍵：pr は SimCore の PlayText.cs（文の関数）だけ＝鍵の呼び口なし。fk は Diplomacy.cs の :2320 以降と MultiNationSim.cs の :327 以降が −5 行（v の読み）＝既知の揺れ dep_s:callerLine の内の見込み。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1700_work/identz.mark bash scripts/instruments/m1700/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0
W=D:/PoB_work/m1700_work
export TEMP=D:/PoB_work/m1700z_tmp TMP=D:/PoB_work/m1700z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1700z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1700z $(date '+%F %T')" > D:/PoB_work/heavy_m1700z.run
bash scripts/instruments/ident/ident.sh run m1700z --tree D:/PoB_work/wt_m1700z --work D:/PoB_work/ident_m1700z --saveleak --ng --save 20261208 --stage2 --tests-delta ${TD:-2}
RC=$?
rm -f D:/PoB_work/heavy_m1700z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
