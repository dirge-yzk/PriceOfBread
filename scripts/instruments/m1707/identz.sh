#!/usr/bin/env bash
# (1707) 合流の腕 Z（m1703/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0〕・木は予言＋tp＋fn を合わせ mr を入れない使い捨ての木 wt_m1707z・作業は D:）。並列の線は無い＝POB_PAR* は立てない。
#   宣言：--tests-delta 4（tp +4・fn 0＝3681→3685・線の報告）・--saveleak --ng --stage2。--cost-allow・--grown-ok・--added-tables なし（tp・fn の報告と事前登録）。mr（+7・旗 FactionMergeOnce・--grown-ok facfloor2_s）は腕 Z の外。
#   [CallerLineNumber] の鍵：fn は Transport.cs の :66 より後ろの行が 1 行前へ動く（fn の事前登録）＝既知の揺れ dep_s:callerLine の内の見込み。tp の Diplomacy.cs は行数を変えない。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1707_work/identz.mark bash scripts/instruments/m1707/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0
W=D:/PoB_work/m1707_work
export TEMP=D:/PoB_work/m1707z_tmp TMP=D:/PoB_work/m1707z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1707z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1707z $(date '+%F %T')" > D:/PoB_work/heavy_m1707z.run
bash scripts/instruments/ident/ident.sh run m1707z --tree D:/PoB_work/wt_m1707z --work D:/PoB_work/ident_m1707z --saveleak --ng --save 20261208 --stage2 --tests-delta ${TD:-4}
RC=$?
rm -f D:/PoB_work/heavy_m1707z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
