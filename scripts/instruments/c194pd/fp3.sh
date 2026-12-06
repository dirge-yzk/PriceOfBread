#!/usr/bin/env bash
# (1647) 同じ種を 3 回（種 1・200 四半期・計器あり 9 国・口 1）＝指紋の一致（使い捨て）
W=/d/PoB_work/c194pd_work; DLL=D:/PoB_work/c194pd_art/bin/PriceOfBread.Runner/release/PriceOfBread.Runner.dll
export POB_INSTRUMENTS_NATIONS="清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ"
export POB_PARDISC=1
for k in 1 2 3; do
  rm -rf $W/fp$k; mkdir -p $W/fp$k/ins
  ( cd /d/PoB_work/wt_c194pd/PriceOfBread.Runner && POB_INSTRUMENTS=D:/PoB_work/c194pd_work/fp$k/ins dotnet $DLL selfplay-batch 1 - 1 1 200 > $W/fp$k/report.txt 2>&1 )
  ( cd $W/fp$k/ins && ls | grep -v '^burscan_s\|^clock_s' | sort | xargs sha256sum > ../tables.sha )
  sha256sum $W/fp$k/report.txt | cut -c1-64 > $W/fp$k/report.sha
done
