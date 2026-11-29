#!/usr/bin/env bash
# (1462) 合流の腕 Z（m1454/identz.sh の写し・ident 段 2・合わせた木から挙動の 2 本〔RailBuyGateWorld 0・ImmigrationLawTarget 0〕を戻した使い捨ての木 wt_m1462z・作業は E:＝zf の prune.py の E: の許しで刈る）。
#   宣言：m3 の armsfill_s:techQualityMul 列を消した・テストの差 +9（hb −2・m3 0・lg +4・sl +7・zf 0）＝数が違えば TD で直す。
#   CPU の記録（上書き 9）はこの台本の中で起こす＝cpu_load.ps1 を Start-Process で起こし、終わりの印 identz.cpudone で止める。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1462_work/identz.mark bash scripts/instruments/m1462/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1462_work; M=$W/identz.cpudone; rm -f $M
export TEMP=E:/PoB_work/m1462z_tmp TMP=E:/PoB_work/m1462z_tmp
mkdir -p $TEMP
PS1=$(cygpath -w D:/PoB_work/wt_m1462/scripts/instruments/m1462/cpu_load.ps1); OUTC=$(cygpath -w $W/cpu_load_z.txt); MW=$(cygpath -w $M)
powershell.exe -NoProfile -Command "Start-Process -WindowStyle Hidden powershell.exe -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File','$PS1','$OUTC','$MW'"
cd D:/PoB_work/wt_m1462z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('E:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Efree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1462z $(date '+%F %T')" > E:/PoB_work/heavy_m1462z.run
bash scripts/instruments/ident/ident.sh run m1462z --tree D:/PoB_work/wt_m1462z --work E:/PoB_work/ident_m1462z --saveleak --ng --save 20261130 --stage2 --removed-cols armsfill_s:techQualityMul --tests-delta ${TD:-9}
RC=$?
rm -f E:/PoB_work/heavy_m1462z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
echo done > $M
exit $RC
