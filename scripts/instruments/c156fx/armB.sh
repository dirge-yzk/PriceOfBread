#!/usr/bin/env bash
# (1450) c156fx 腕 B：係数 0 の木（引数のコミット）を写して計器つき 10 種を回す。
#   呼び方：bash scripts/instruments/tools/bg.sh D:/PoB_work/c156fx_work/armB.mark bash scripts/instruments/c156fx/armB.sh <コミット>
SP="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
C="${1:?コミット}"
export POB_WORK=D:/PoB_work/c156fx_work
export POB_INSTRUMENTS_NATIONS="清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ"
export POB_INSTRUMENTS_TABLES="money_s,scalars_s,nation_s,fiscal_s,pxmonth_s,capinv_s,divhost_s,silverst_s,s4cost_s,region_s,migration_s,wars_s,stock_s,casualty_s,flow_s,class_s"
date '+START %F %T'
bash $SP/batch.sh prep c156fxB commit:$C plain || exit 1
INS=1 bash $SP/batch.sh run c156fxB 10
RC=$?
date '+END %F %T'
exit $RC
