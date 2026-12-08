#!/usr/bin/env bash
# (1711) 合流（m1707/newbase.sh の写し）：新しい基線 m1711 の keepsum と NG の基準（ng1711_20261208）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1711; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1711/base_ins $M/m1711_20261208/keepsum_insraw1711.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1711/a11 $M/m1711_20261208/keepsum_a11_1711.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1711/base_ins m1711 D:/PoB_work/wt_m1711/measurements/ng1711_20261208 rd:D:/PoB_work/wt_m1711/measurements/ng1707_20261208:m1707 > $M/m1711_20261208/ng1711_vs1707.txt 2>&1; echo "ng vs1707 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1711/base_ins m1711 D:/PoB_work/m1711_work/ngself rd:D:/PoB_work/wt_m1711/measurements/ng1711_20261208:m1711 > $M/m1711_20261208/ng1711_self.txt 2>&1; echo "ng self rc=$?"
