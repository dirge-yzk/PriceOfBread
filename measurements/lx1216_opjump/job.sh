#!/bin/bash
# job.sh ARM SEED QUARTERS
arm=$1; s=$2; q=$3; d=/home/user/oj/runs/${arm}_q$q/s$s
rm -rf $d; mkdir -p $d
export PYTHONUTF8=1 POB_INSTRUMENTS=$d/ins POB_INSTRUMENTS_NATIONS=清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ POB_OPJ_FLOWLOG=$d/fl POB_WARMORDER_LOG=$d/wo POB_OPJ_MKTLOG=$d/mk
case $arm in
  W20) ;;
  W20F) export POB_OPJ_FREEZE=1;;
  A3F) export POB_OPJ_FREEZE=1 POB_WARMORDER=3;;
  A3FK) export POB_OPJ_FREEZE=1 POB_WARMORDER=3 POB_OPJ_HANDCRAFT=1;;
  A3FKU) export POB_OPJ_FREEZE=1 POB_WARMORDER=3 POB_OPJ_HANDCRAFT=1 POB_COEF="UrbanFlowReal=1";;
esac
cd /home/user/PriceOfBread/PriceOfBread.Runner
t0=$(date +%s)
dotnet run -c Release --no-build -- selfplay-batch 1 - 0 $s $q > $d/rep.txt 2> $d/err.txt
echo "exit=$? sec=$(( $(date +%s)-t0 ))" > $d/done.txt
# 要る表だけ残す
cd $d/ins && for f in *.tsv; do case ${f%_s*} in class|nation|clsflow|pxgoods|factory|fslot|stock|urxpd) ;; *) rm -f $f;; esac; done
