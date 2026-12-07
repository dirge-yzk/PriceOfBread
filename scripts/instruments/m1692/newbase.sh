#!/usr/bin/env bash
# (1692) 合流（m1688/newbase.sh の写し）：新しい基線 m1692 の keepsum と NG の基準（ng1692_20261207）を作る。bash newbase.sh（run_in_background で bg.sh から起こす）
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1692; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1692/base_ins $M/m1692_20261207/keepsum_insraw1692.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1692/a11 $M/m1692_20261207/keepsum_a11_1692.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1692/base_ins m1692 D:/PoB_work/wt_m1692/measurements/ng1692_20261207 rd:D:/PoB_work/wt_m1692/measurements/ng1688_20261207:m1688 > $M/m1692_20261207/ng1692_vs1688.txt 2>&1; echo "ng vs1688 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1692/base_ins m1692 D:/PoB_work/m1692_work/ngself rd:D:/PoB_work/wt_m1692/measurements/ng1692_20261207:m1692 > $M/m1692_20261207/ng1692_self.txt 2>&1; echo "ng self rc=$?"
