#!/usr/bin/env bash
# (1655) 同じ種を 3 回（種 1・200 四半期・計器あり 9 国・口 1）＝報告と全表の指紋の一致（使い捨て）。呼び方：bash fp3.sh <Runner.exe> <出力フォルダ>
EXE=${1:?Runner.exe}; W=${2:?出力フォルダ}; mkdir -p $W
export POB_INSTRUMENTS_NATIONS="清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ"
export POB_PARDIP=1
for k in 1 2 3; do
  rm -rf $W/fp$k; mkdir -p $W/fp$k/ins
  ( cd $W/fp$k && POB_INSTRUMENTS=$(cygpath -m $W/fp$k/ins) $EXE selfplay-batch 1 - 1 1 200 > $W/fp$k/report.txt 2>&1 )
  ( cd $W/fp$k/ins && ls | grep -v '^burscan_s\|^clock_s' | sort | xargs sha256sum > ../tables.sha )
  sha256sum $W/fp$k/report.txt | cut -c1-64 > $W/fp$k/report.sha
done
{ for k in 1 2 3; do echo "fp$k report $(cat $W/fp$k/report.sha) tables $(wc -l < $W/fp$k/tables.sha) tables_sha $(sha256sum $W/fp$k/tables.sha | cut -c1-16)"; done
  cmp -s $W/fp1/tables.sha $W/fp2/tables.sha && cmp -s $W/fp1/tables.sha $W/fp3/tables.sha && cmp -s $W/fp1/report.sha $W/fp2/report.sha && cmp -s $W/fp1/report.sha $W/fp3/report.sha && echo "一致：3 回とも報告と全表が同じ" || echo "不一致"; } > $W/fp3.txt
exit 0
