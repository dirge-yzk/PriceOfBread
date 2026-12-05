#!/usr/bin/env bash
# (1454) 合流の腕 Z（ident 段 2・合わせた木から挙動の 2 本〔ImmigrationPrefReadsRoomCap 0・PolicyRateFxWeight 0.2〕を戻した使い捨ての木 wt_m1454z・作業は E:）。
#   宣言：rb の railspend_s を消した・テストの差 +6（rb −10・sp +6・mp +7・fx +3・zt 0）。
#   CPU の記録（上書き 9）はこの台本の中で起こす＝cpu_load.ps1 を Start-Process で起こし、終わりの印 identz.cpudone で止める。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1454_work/identz.mark bash scripts/instruments/m1454/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1454_work; M=$W/identz.cpudone; rm -f $M
export TEMP=E:/PoB_work/m1454z_tmp TMP=E:/PoB_work/m1454z_tmp
mkdir -p $TEMP
PS1=$(cygpath -w D:/PoB_work/wt_m1454/scripts/instruments/m1454/cpu_load.ps1); OUTC=$(cygpath -w $W/cpu_load_z.txt); MW=$(cygpath -w $M)
powershell.exe -NoProfile -Command "Start-Process -WindowStyle Hidden powershell.exe -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File','$PS1','$OUTC','$MW'"
cd D:/PoB_work/wt_m1454z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('E:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Efree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1454z $(date '+%F %T')" > E:/PoB_work/heavy_m1454z.run
bash scripts/instruments/ident/ident.sh run m1454z --tree D:/PoB_work/wt_m1454z --work E:/PoB_work/ident_m1454z --saveleak --ng --save 20261129 --stage2 --removed-tables railspend --tests-delta ${TD:-6}
RC=$?
rm -f E:/PoB_work/heavy_m1454z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
echo done > $M
exit $RC
