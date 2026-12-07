#!/usr/bin/env bash
# (1707) 合流（m1703/newbase.sh の写し）：新しい基線 m1707 の keepsum と NG の基準（ng1707_20261208）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1707; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1707/base_ins $M/m1707_20261208/keepsum_insraw1707.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1707/a11 $M/m1707_20261208/keepsum_a11_1707.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1707/base_ins m1707 D:/PoB_work/wt_m1707/measurements/ng1707_20261208 rd:D:/PoB_work/wt_m1707/measurements/ng1703_20261208:m1703 > $M/m1707_20261208/ng1707_vs1703.txt 2>&1; echo "ng vs1703 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1707/base_ins m1707 D:/PoB_work/m1707_work/ngself rd:D:/PoB_work/wt_m1707/measurements/ng1707_20261208:m1707 > $M/m1707_20261208/ng1707_self.txt 2>&1; echo "ng self rc=$?"
