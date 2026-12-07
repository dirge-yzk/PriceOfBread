#!/usr/bin/env bash
# (1688) 合流（m1688/newbase.sh の写し）：新しい基線 m1688 の keepsum と NG の基準（ng1688_20261207）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1688; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1688/base_ins $M/m1688_20261207/keepsum_insraw1688.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1688/a11 $M/m1688_20261207/keepsum_a11_1688.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1688/base_ins m1688 D:/PoB_work/wt_m1688/measurements/ng1688_20261207 rd:D:/PoB_work/wt_m1688/measurements/ng1684_20261207:m1684 > $M/m1688_20261207/ng1688_vs1684.txt 2>&1; echo "ng vs1680 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1688/base_ins m1688 D:/PoB_work/m1688_work/ngself rd:D:/PoB_work/wt_m1688/measurements/ng1688_20261207:m1688 > $M/m1688_20261207/ng1688_self.txt 2>&1; echo "ng self rc=$?"
