#!/usr/bin/env bash
# (1724) 合流（m1717/newbase.sh の写し）：新しい基線 m1724 の keepsum と NG の基準（ng1724_20261209）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1724; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1724/base_ins $M/m1724_20261209/keepsum_insraw1724.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1724/a11 $M/m1724_20261209/keepsum_a11_1724.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1724/base_ins m1724 D:/PoB_work/wt_m1724/measurements/ng1724_20261209 rd:D:/PoB_work/wt_m1724/measurements/ng1717_20261208:m1717 > $M/m1724_20261209/ng1724_vs1717.txt 2>&1; echo "ng vs1717 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1724/base_ins m1724 D:/PoB_work/m1724_work/ngself rd:D:/PoB_work/wt_m1724/measurements/ng1724_20261209:m1724 > $M/m1724_20261209/ng1724_self.txt 2>&1; echo "ng self rc=$?"
