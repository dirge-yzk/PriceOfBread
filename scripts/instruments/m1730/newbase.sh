#!/usr/bin/env bash
# (1730) 合流（m1728/newbase.sh の写し）：新しい基線 m1730 の keepsum と NG の基準（ng1730_20261209）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1730; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1730/base_ins $M/m1730_20261209/keepsum_insraw1730.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1730/a11 $M/m1730_20261209/keepsum_a11_1730.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1730/base_ins m1730 D:/PoB_work/wt_m1730/measurements/ng1730_20261209 rd:D:/PoB_work/wt_m1730/measurements/ng1728_20261209:m1728 > $M/m1730_20261209/ng1730_vs1728.txt 2>&1; echo "ng vs1728 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1730/base_ins m1730 D:/PoB_work/m1730_work/ngself rd:D:/PoB_work/wt_m1730/measurements/ng1730_20261209:m1730 > $M/m1730_20261209/ng1730_self.txt 2>&1; echo "ng self rc=$?"
