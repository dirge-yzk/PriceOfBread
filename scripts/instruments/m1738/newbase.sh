#!/usr/bin/env bash
# (1738) 合流（m1735/newbase.sh の写し）：新しい基線 m1738 の keepsum と NG の基準（ng1738_20261209）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1738; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1738/base_ins $M/m1738_20261209/keepsum_insraw1738.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1738/a11 $M/m1738_20261209/keepsum_a11_1738.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1738/base_ins m1738 D:/PoB_work/wt_m1738/measurements/ng1738_20261209 rd:D:/PoB_work/wt_m1738/measurements/ng1735_20261209:m1735 > $M/m1738_20261209/ng1738_vs1735.txt 2>&1; echo "ng vs1735 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1738/base_ins m1738 D:/PoB_work/m1738_work/ngself rd:D:/PoB_work/wt_m1738/measurements/ng1738_20261209:m1738 > $M/m1738_20261209/ng1738_self.txt 2>&1; echo "ng self rc=$?"
