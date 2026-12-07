#!/usr/bin/env bash
# (1692) 合流の腕 Z（m1688/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0〕・木は予言・tw・fj を合わせ sl を入れない使い捨ての木 wt_m1692z・作業は D:）。並列の線は無い＝POB_PAR* は立てない。
#   宣言：--tests-delta +2（tw +7・fj −5）・--saveleak --ng --stage2。--cost-allow・--grown-ok・--added-tables なし（tw・fj の事前登録 [4] の宣言）。sl（+9・旗 ReturnedDominanceFull）は腕 Z の外。
#   [CallerLineNumber] の鍵：tw は Runner と試験だけ＝SimCore 0 行＝ずれ 0。fj は MarketFlow・EconomyStep・Simulation・Military・計器 4 本の行が動く＝鍵が動く表は既知の揺れ（fj の事前登録）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1692_work/identz.mark bash scripts/instruments/m1692/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0
W=D:/PoB_work/m1692_work
export TEMP=D:/PoB_work/m1692z_tmp TMP=D:/PoB_work/m1692z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1692z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1692z $(date '+%F %T')" > D:/PoB_work/heavy_m1692z.run
bash scripts/instruments/ident/ident.sh run m1692z --tree D:/PoB_work/wt_m1692z --work D:/PoB_work/ident_m1692z --saveleak --ng --save 20261207 --stage2 --tests-delta ${TD:-2}
RC=$?
rm -f D:/PoB_work/heavy_m1692z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
