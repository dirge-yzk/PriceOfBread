#!/usr/bin/env bash
# (1680) 合流（m1675/newbase.sh の写し）：新しい基線 m1680 の keepsum と NG の基準（ng1680_20261207）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1680; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1680/base_ins $M/m1680_20261207/keepsum_insraw1680.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1680/a11 $M/m1680_20261207/keepsum_a11_1680.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1680/base_ins m1680 D:/PoB_work/wt_m1680/measurements/ng1680_20261207 rd:D:/PoB_work/wt_m1680/measurements/ng1675_20261207:m1675 > $M/m1680_20261207/ng1680_vs1675.txt 2>&1; echo "ng vs1675 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1680/base_ins m1680 D:/PoB_work/m1680_work/ngself rd:D:/PoB_work/wt_m1680/measurements/ng1680_20261207:m1680 > $M/m1680_20261207/ng1680_self.txt 2>&1; echo "ng self rc=$?"
