#!/usr/bin/env bash
# (1726) 合流（m1724/newbase.sh の写し）：新しい基線 m1726 の keepsum と NG の基準（ng1726_20261209）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1726; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1726/base_ins $M/m1726_20261209/keepsum_insraw1726.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1726/a11 $M/m1726_20261209/keepsum_a11_1726.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1726/base_ins m1726 D:/PoB_work/wt_m1726/measurements/ng1726_20261209 rd:D:/PoB_work/wt_m1726/measurements/ng1724_20261209:m1724 > $M/m1726_20261209/ng1726_vs1724.txt 2>&1; echo "ng vs1724 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1726/base_ins m1726 D:/PoB_work/m1726_work/ngself rd:D:/PoB_work/wt_m1726/measurements/ng1726_20261209:m1726 > $M/m1726_20261209/ng1726_self.txt 2>&1; echo "ng self rc=$?"
