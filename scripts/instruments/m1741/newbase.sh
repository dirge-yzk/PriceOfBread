#!/usr/bin/env bash
# (1741) 合流（m1738/newbase.sh の写し）：新しい基線 m1741 の keepsum と NG の基準（ng1741_20261209）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1741; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1741/base_ins $M/m1741_20261209/keepsum_insraw1741.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1741/a11 $M/m1741_20261209/keepsum_a11_1741.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1741/base_ins m1741 D:/PoB_work/wt_m1741/measurements/ng1741_20261209 rd:D:/PoB_work/wt_m1741/measurements/ng1738_20261209:m1738 > $M/m1741_20261209/ng1741_vs1738.txt 2>&1; echo "ng vs1738 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1741/base_ins m1741 D:/PoB_work/m1741_work/ngself rd:D:/PoB_work/wt_m1741/measurements/ng1741_20261209:m1741 > $M/m1741_20261209/ng1741_self.txt 2>&1; echo "ng self rc=$?"
