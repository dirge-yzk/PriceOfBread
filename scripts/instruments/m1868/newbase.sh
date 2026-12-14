#!/usr/bin/env bash
# (1868) 合流（m1747/newbase.sh の写し）：新しい基線 m1868 の keepsum と NG の基準（ng1868_20261214）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1868; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1868/base_ins $M/m1868_20261214/keepsum_insraw1868.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1868/a11 $M/m1868_20261214/keepsum_a11_1868.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1868/base_ins m1868 D:/PoB_work/wt_m1868/measurements/ng1868_20261214 rd:D:/PoB_work/wt_m1868/measurements/ng1856_20261214:m1856 > $M/m1868_20261214/ng1868_vs1856.txt 2>&1; echo "ng vs1856 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1868/base_ins m1868 D:/PoB_work/m1868_work/ngself rd:D:/PoB_work/wt_m1868/measurements/ng1868_20261214:m1868 > $M/m1868_20261214/ng1868_self.txt 2>&1; echo "ng self rc=$?"
