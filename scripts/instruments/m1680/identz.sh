#!/usr/bin/env bash
# (1680) 合流の腕 Z（m1675/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0・POB_PARCLOSE=1・POB_PARDIP=1・POB_PARDISC=1〕・木は予言・tm・fc・pu を合わせ cd を入れない使い捨ての木 wt_m1680z・作業は D:）。
#   宣言：--tests-delta 1（tm +2・fc −2・pu +1）・--cost-allow 主食の台帳と配り直し（fc が .cost の件数の行の名から旗名を消した＝件数は同じ・反証役 fc の v の高・合流が予言で宣言）・--saveleak --ng --stage2。他の宣言なし（--grown-ok・--added-tables なし）。cd（+6・旗なし）は腕 Z の外。
#   [CallerLineNumber] の鍵：tm は SimCore 0 行・pu は Diplomacy.cs の :3320 より後だけ（鍵の口は :400・:416）＝ずれ 0。fc は EconomyStep.cs・Simulation.cs・InstrumentsFd.cs の行が減る＝鍵が動く物は既知の揺れ（fc の事前登録）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1680_work/identz.mark bash scripts/instruments/m1680/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0 POB_PARCLOSE=1 POB_PARDIP=1 POB_PARDISC=1
W=D:/PoB_work/m1680_work
export TEMP=D:/PoB_work/m1680z_tmp TMP=D:/PoB_work/m1680z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1680z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free) PARDIP=$POB_PARDIP PARCLOSE=$POB_PARCLOSE PARDISC=$POB_PARDISC" >> $W/arms_start.txt
echo "m1680z $(date '+%F %T')" > D:/PoB_work/heavy_m1680z.run
bash scripts/instruments/ident/ident.sh run m1680z --tree D:/PoB_work/wt_m1680z --work D:/PoB_work/ident_m1680z --saveleak --ng --save 20261207 --stage2 --tests-delta ${TD:-1} --cost-allow 主食の台帳と配り直し
RC=$?
rm -f D:/PoB_work/heavy_m1680z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
