#!/usr/bin/env bash
# (1675) 合流：新しい基線 m1675 の keepsum と NG の基準（ng1675_20261207）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1675; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1675/base_ins $M/m1675_20261207/keepsum_insraw1675.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1675/a11 $M/m1675_20261207/keepsum_a11_1675.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1675/base_ins m1675 D:/PoB_work/wt_m1675/measurements/ng1675_20261207 rd:D:/PoB_work/wt_m1675/measurements/ng1671_20261206:m1671 > $M/m1675_20261207/ng1675_vs1671.txt 2>&1; echo "ng vs1671 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1675/base_ins m1675 D:/PoB_work/m1675_work/ngself rd:D:/PoB_work/wt_m1675/measurements/ng1675_20261207:m1675 > $M/m1675_20261207/ng1675_self.txt 2>&1; echo "ng self rc=$?"
