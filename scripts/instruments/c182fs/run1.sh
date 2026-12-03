#!/usr/bin/env bash
# (1598) c182fs 旗 1 の最初の出力：計器つき 1 種（種 1・表 fslot_s・cons_s・factory_s）を measure.sh を通して回す（形の 4・事前登録 §13）。
# 呼び方：bash scripts/instruments/c182fs/run1.sh <出力フォルダ（D:/ の形）>
# 起こす前に D: の空き〈35GB＋量（1GB 未満の見込み）〉を測り、heavy_fs.run を書き、終わりに消す。同時の重い仕事が 2 本以上なら起こさない。
set -u
O="${1:?出力フォルダ}"
FREE=$(df -BG /d | awk 'NR==2{gsub("G","",$4); print $4}')
HV=$(ls D:/PoB_work/heavy_*.run 2>/dev/null | wc -l)
echo "D: の空き ${FREE}GB・重い仕事 ${HV} 本"
if [ "$FREE" -lt 36 ]; then echo "空きが足りない"; exit 2; fi
if [ "$HV" -ge 2 ]; then echo "重い仕事が 2 本走っている"; exit 3; fi
echo "c182fs run1 $(date '+%F %T')" > D:/PoB_work/heavy_fs.run
mkdir -p "$O/ins"
cd "$(dirname "$0")/../../.." || exit 1
POB_INSTRUMENTS="$O/ins" POB_INSTRUMENTS_TABLES="fslot_s,cons_s,factory_s" POB_INSTRUMENTS_NATIONS="清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ" \
  bash measure.sh "$O/b1.txt" selfplay-batch 1
RC=$?
rm -f D:/PoB_work/heavy_fs.run
exit $RC
