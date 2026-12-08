#!/usr/bin/env bash
# (1717) 合流（m1715/newbase.sh の写し）：新しい基線 m1717 の keepsum と NG の基準（ng1717_20261208）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1717; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1717/base_ins $M/m1717_20261208/keepsum_insraw1717.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1717/a11 $M/m1717_20261208/keepsum_a11_1717.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1717/base_ins m1717 D:/PoB_work/wt_m1717/measurements/ng1717_20261208 rd:D:/PoB_work/wt_m1717/measurements/ng1715_20261208:m1715 > $M/m1717_20261208/ng1717_vs1715.txt 2>&1; echo "ng vs1715 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1717/base_ins m1717 D:/PoB_work/m1717_work/ngself rd:D:/PoB_work/wt_m1717/measurements/ng1717_20261208:m1717 > $M/m1717_20261208/ng1717_self.txt 2>&1; echo "ng self rc=$?"
