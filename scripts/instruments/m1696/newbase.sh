#!/usr/bin/env bash
# (1696) 合流（m1692/newbase.sh の写し）：新しい基線 m1696 の keepsum と NG の基準（ng1696_20261207）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1696; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1696/base_ins $M/m1696_20261207/keepsum_insraw1696.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1696/a11 $M/m1696_20261207/keepsum_a11_1696.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1696/base_ins m1696 D:/PoB_work/wt_m1696/measurements/ng1696_20261207 rd:D:/PoB_work/wt_m1696/measurements/ng1692_20261207:m1692 > $M/m1696_20261207/ng1696_vs1692.txt 2>&1; echo "ng vs1692 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1696/base_ins m1696 D:/PoB_work/m1696_work/ngself rd:D:/PoB_work/wt_m1696/measurements/ng1696_20261207:m1696 > $M/m1696_20261207/ng1696_self.txt 2>&1; echo "ng self rc=$?"
