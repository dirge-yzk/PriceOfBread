#!/usr/bin/env bash
# (1728) 合流（m1726/newbase.sh の写し）：新しい基線 m1728 の keepsum と NG の基準（ng1728_20261209）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1728; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1728/base_ins $M/m1728_20261209/keepsum_insraw1728.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1728/a11 $M/m1728_20261209/keepsum_a11_1728.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1728/base_ins m1728 D:/PoB_work/wt_m1728/measurements/ng1728_20261209 rd:D:/PoB_work/wt_m1728/measurements/ng1726_20261209:m1726 > $M/m1728_20261209/ng1728_vs1726.txt 2>&1; echo "ng vs1726 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1728/base_ins m1728 D:/PoB_work/m1728_work/ngself rd:D:/PoB_work/wt_m1728/measurements/ng1728_20261209:m1728 > $M/m1728_20261209/ng1728_self.txt 2>&1; echo "ng self rc=$?"
