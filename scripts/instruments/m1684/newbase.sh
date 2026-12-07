#!/usr/bin/env bash
# (1684) 合流（m1680/newbase.sh の写し）：新しい基線 m1684 の keepsum と NG の基準（ng1684_20261207）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1684; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1684/base_ins $M/m1684_20261207/keepsum_insraw1684.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1684/a11 $M/m1684_20261207/keepsum_a11_1684.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1684/base_ins m1684 D:/PoB_work/wt_m1684/measurements/ng1684_20261207 rd:D:/PoB_work/wt_m1684/measurements/ng1680_20261207:m1680 > $M/m1684_20261207/ng1684_vs1680.txt 2>&1; echo "ng vs1680 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1684/base_ins m1684 D:/PoB_work/m1684_work/ngself rd:D:/PoB_work/wt_m1684/measurements/ng1684_20261207:m1684 > $M/m1684_20261207/ng1684_self.txt 2>&1; echo "ng self rc=$?"
