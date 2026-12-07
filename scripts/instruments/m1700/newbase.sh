#!/usr/bin/env bash
# (1700) 合流（m1696/newbase.sh の写し）：新しい基線 m1700 の keepsum と NG の基準（ng1700_20261208）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1700; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1700/base_ins $M/m1700_20261208/keepsum_insraw1700.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1700/a11 $M/m1700_20261208/keepsum_a11_1700.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1700/base_ins m1700 D:/PoB_work/wt_m1700/measurements/ng1700_20261208 rd:D:/PoB_work/wt_m1700/measurements/ng1696_20261207:m1696 > $M/m1700_20261208/ng1700_vs1696.txt 2>&1; echo "ng vs1696 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1700/base_ins m1700 D:/PoB_work/m1700_work/ngself rd:D:/PoB_work/wt_m1700/measurements/ng1700_20261208:m1700 > $M/m1700_20261208/ng1700_self.txt 2>&1; echo "ng self rc=$?"
