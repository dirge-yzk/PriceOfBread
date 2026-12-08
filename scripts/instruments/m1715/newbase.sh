#!/usr/bin/env bash
# (1715) 合流（m1713/newbase.sh の写し）：新しい基線 m1715 の keepsum と NG の基準（ng1715_20261208）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1715; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1715/base_ins $M/m1715_20261208/keepsum_insraw1715.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1715/a11 $M/m1715_20261208/keepsum_a11_1715.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1715/base_ins m1715 D:/PoB_work/wt_m1715/measurements/ng1715_20261208 rd:D:/PoB_work/wt_m1715/measurements/ng1713_20261208:m1713 > $M/m1715_20261208/ng1715_vs1713.txt 2>&1; echo "ng vs1713 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1715/base_ins m1715 D:/PoB_work/m1715_work/ngself rd:D:/PoB_work/wt_m1715/measurements/ng1715_20261208:m1715 > $M/m1715_20261208/ng1715_self.txt 2>&1; echo "ng self rc=$?"
