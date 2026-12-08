#!/usr/bin/env bash
# (1713) 合流（m1711/newbase.sh の写し）：新しい基線 m1713 の keepsum と NG の基準（ng1713_20261208）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1713; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1713/base_ins $M/m1713_20261208/keepsum_insraw1713.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1713/a11 $M/m1713_20261208/keepsum_a11_1713.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1713/base_ins m1713 D:/PoB_work/wt_m1713/measurements/ng1713_20261208 rd:D:/PoB_work/wt_m1713/measurements/ng1713_20261208:m1713 > $M/m1713_20261208/ng1713_vs1711.txt 2>&1; echo "ng vs1707 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1713/base_ins m1713 D:/PoB_work/m1713_work/ngself rd:D:/PoB_work/wt_m1713/measurements/ng1713_20261208:m1713 > $M/m1713_20261208/ng1713_self.txt 2>&1; echo "ng self rc=$?"
