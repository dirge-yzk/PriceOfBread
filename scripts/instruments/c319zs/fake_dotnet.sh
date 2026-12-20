#!/usr/bin/env bash
# (2123) 偽の dotnet（突然変異の確かめ用・ビルドしない）。口：FAKE_LF（FullLength の件数・既定 6）・FAKE_SILENT_A=1（組 A の走りは trx を書くが出力 0 バイト）
[ "$1" = build ] && exit 0
PROJ=$2; LIST=0; FILT=""; LOGGER=""; RD=""
shift 2
while [ $# -gt 0 ]; do case "$1" in --list-tests) LIST=1;; --filter) FILT=$2; shift;; --logger) LOGGER=$2; shift;; --results-directory) RD=$2; shift;; esac; shift; done
N=0
case "$PROJ" in
  PriceOfBread.Tests.Ui) N=5;;
  PriceOfBread.Tests)
    case "$FILT" in
      "Category=FullLength") N=${FAKE_LF:-6};;
      "Category!=FullLength") N=10;;
      "Name~A") N=6;;
      "Name~B") N=4;;
      *) N=0;;
    esac;;
  *) exit 0;;   # 知らない道＝本物の穴と同じく 0 バイト・rc=0
esac
if [ $LIST = 1 ]; then echo "実行可能なテスト:"; i=0; while [ $i -lt $N ]; do echo "    T_${PROJ##*.}_$i"; i=$((i+1)); done; exit 0; fi
[ $N = 0 ] && exit 0
if [ -n "$LOGGER" ]; then
  FN=${LOGGER#*LogFileName=}; mkdir -p "$RD"
  { echo '<?xml version="1.0" encoding="utf-8"?><TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010"><Results>'
    i=0; while [ $i -lt $N ]; do echo "<UnitTestResult testName=\"T_${FN}_$i\" outcome=\"Passed\" />"; i=$((i+1)); done
    echo '</Results></TestRun>'; } > "$RD/$FN"
fi
[ "$FILT" = "Name~A" ] && [ "${FAKE_SILENT_A:-0}" = 1 ] && exit 0
echo "合計: $N"; exit 0
