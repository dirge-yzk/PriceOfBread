#!/usr/bin/env bash
# (1703) 合流の腕 Z（m1703/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0〕・木は予言・fm を合わせ ca を入れない使い捨ての木 wt_m1703z・作業は D:）。並列の線は無い＝POB_PAR* は立てない。
#   宣言：--tests-delta -5（fm −5＝3679→3674・線の報告）・--saveleak --ng --stage2。--cost-allow・--grown-ok・--added-tables なし（fm の報告と事前登録 [4]）。ca（+7・旗 InvadeSparesAlly・--grown-ok warentry_s）は腕 Z の外。
#   [CallerLineNumber] の鍵：fm は World.cs（:898 付近の 1 行減）・Transport.cs・BilateralMarket.cs の後ろの行が前へ動く（fm の事前登録 [4]）＝既知の揺れ dep_s:callerLine の内の見込み。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1703_work/identz.mark bash scripts/instruments/m1703/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0
W=D:/PoB_work/m1703_work
export TEMP=D:/PoB_work/m1703z_tmp TMP=D:/PoB_work/m1703z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1703z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1703z $(date '+%F %T')" > D:/PoB_work/heavy_m1703z.run
bash scripts/instruments/ident/ident.sh run m1703z --tree D:/PoB_work/wt_m1703z --work D:/PoB_work/ident_m1703z --saveleak --ng --save 20261208 --stage2 --tests-delta ${TD:--5}
RC=$?
rm -f D:/PoB_work/heavy_m1703z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
