#!/usr/bin/env bash
# (1470) 合流の腕 Z（m1462/identz.sh の写し・ident 段 2・合わせた木から挙動の 1 本〔RailOpsFromTrack 0〕を戻した使い捨ての木 wt_m1470z・作業は E:＝zf の prune.py の E: の許しで刈る）。
#   宣言：removed-cols なし・テストの差 +12（fe +5・fb +3・ro +4・zp 0）＝数が違えば TD で直す。CPU の記録（m1462 の上書き 9）は外した。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1470_work/identz.mark bash scripts/instruments/m1470/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1470_work
export TEMP=E:/PoB_work/m1470z_tmp TMP=E:/PoB_work/m1470z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1470z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('E:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Efree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1470z $(date '+%F %T')" > E:/PoB_work/heavy_m1470z.run
bash scripts/instruments/ident/ident.sh run m1470z --tree D:/PoB_work/wt_m1470z --work E:/PoB_work/ident_m1470z --saveleak --ng --save 20261130 --stage2 --tests-delta ${TD:-12}
RC=$?
rm -f E:/PoB_work/heavy_m1470z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
