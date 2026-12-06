#!/usr/bin/env bash
# (1653) 合流の腕 Z（m1487/identz.sh の写し・ident 段 2〔pe が計器の表 peaceva_s を足す＝全ての表〕・木は予言・dv・pe を合わせ vc を入れない使い捨ての木 wt_m1653z・作業は D:）。
#   宣言：--added-tables peaceva_s（pe）・--tests-delta 7（dv 0・pe +7）・--cost-allow GDP：（合流が腕の前に足した＝dv が消した NominalGdpPerMonth の読みが GDP の控えの取り直しを 1 回減らしうる・反証役 v の中）・--saveleak --ng --stage2。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/c195m_work/identz.mark bash scripts/instruments/m1653/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0 POB_PARCLOSE=1
W=D:/PoB_work/c195m_work
export TEMP=D:/PoB_work/m1653z_tmp TMP=D:/PoB_work/m1653z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1653z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1653z $(date '+%F %T')" > D:/PoB_work/heavy_m1653z.run
bash scripts/instruments/ident/ident.sh run m1653z --tree D:/PoB_work/wt_m1653z --work D:/PoB_work/ident_m1653z --saveleak --ng --save 20261206 --stage2 --tests-delta ${TD:-7} --added-tables peaceva_s --cost-allow GDP：
RC=$?
rm -f D:/PoB_work/heavy_m1653z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
