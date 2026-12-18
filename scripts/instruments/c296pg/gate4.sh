#!/usr/bin/env bash
# (2036) c296pg 門 (4)：計器 prodguard_s だけを点けた計器つきの走り 1 本（種 1〜2・668 四半期）。印は <作業フォルダ>/gate4.done
#   bash gate4.sh <木> <作業フォルダ>
T=${1:?木}; W=${2:?作業フォルダ}
rm -f $W/gate4.done; rm -rf $W/g4; mkdir -p $W/g4/ins
echo "gate4 $(date '+%F %T')" > D:/PoB_work/heavy_pg.run
( cd $T && POB_INSTRUMENTS=$W/g4/ins POB_INSTRUMENTS_TABLES=prodguard_s bash measure.sh $W/g4/out.txt selfplay-batch 2 - 2 1 668 > $W/g4/measure.log 2>&1 )
RC=$?
rm -f D:/PoB_work/heavy_pg.run
echo "rc=$RC $(date '+%F %T')" > $W/gate4.done
