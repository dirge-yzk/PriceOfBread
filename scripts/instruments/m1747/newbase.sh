#!/usr/bin/env bash
# (1747) 合流（m1741/newbase.sh の写し）：新しい基線 m1747 の keepsum と NG の基準（ng1747_20261209）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1747; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1747/base_ins $M/m1747_20261209/keepsum_insraw1747.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1747/a11 $M/m1747_20261209/keepsum_a11_1747.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1747/base_ins m1747 D:/PoB_work/wt_m1747/measurements/ng1747_20261209 rd:D:/PoB_work/wt_m1747/measurements/ng1741_20261209:m1741 > $M/m1747_20261209/ng1747_vs1741.txt 2>&1; echo "ng vs1741 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1747/base_ins m1747 D:/PoB_work/m1747_work/ngself rd:D:/PoB_work/wt_m1747/measurements/ng1747_20261209:m1747 > $M/m1747_20261209/ng1747_self.txt 2>&1; echo "ng self rc=$?"
