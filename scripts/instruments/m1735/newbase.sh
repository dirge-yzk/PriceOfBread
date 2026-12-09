#!/usr/bin/env bash
# (1735) 合流（m1730/newbase.sh の写し）：新しい基線 m1735 の keepsum と NG の基準（ng1735_20261209）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1735; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1735/base_ins $M/m1735_20261209/keepsum_insraw1735.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1735/a11 $M/m1735_20261209/keepsum_a11_1735.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1735/base_ins m1735 D:/PoB_work/wt_m1735/measurements/ng1735_20261209 rd:D:/PoB_work/wt_m1735/measurements/ng1730_20261209:m1730 > $M/m1735_20261209/ng1735_vs1730.txt 2>&1; echo "ng vs1730 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1735/base_ins m1735 D:/PoB_work/m1735_work/ngself rd:D:/PoB_work/wt_m1735/measurements/ng1735_20261209:m1735 > $M/m1735_20261209/ng1735_self.txt 2>&1; echo "ng self rc=$?"
