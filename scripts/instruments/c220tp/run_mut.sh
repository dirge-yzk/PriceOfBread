#!/usr/bin/env bash
# (1740) c220tp 突然変異の台本：使い捨ての木 <木> で 原形・m1〜m7 を 1 つずつ当て、門の試験（ForeignShareTreatyTests・AiFirstWaveTests・RetiredNameRosterTests）を名指しの --filter で回す。
#   bash run_mut.sh <使い捨ての木> <出力のフォルダ> <ビルドの置き場>
# 出力：<出力>/<変異>.trx・<変異>.log・table.tsv（変異ごとに門の赤と緑）。最後に <出力>/done.mark（rc=0 …）。
T="${1:?木}"; O="${2:?出力}"; A="${3:?置き場}"
H="$(cd "$(dirname "$0")" && pwd)"
mkdir -p "$O"; : > "$O/table.tsv"
F="FullyQualifiedName~ForeignShareTreatyTests|FullyQualifiedName~AiFirstWaveTests|FullyQualifiedName~RetiredNameRosterTests"
for m in orig m1 m2 m3 m4 m5 m6 m7; do
  git -C "$T" checkout -q -- . || { echo "rc=2 checkout $m" > "$O/done.mark"; exit 2; }
  if [ "$m" != orig ]; then python -X utf8 -I "$H/mut_tp.py" apply "$T" "$m" >> "$O/apply.log" 2>&1 || { echo "rc=3 apply $m" > "$O/done.mark"; exit 3; }; fi
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$A" --filter "$F" --logger "trx;LogFileName=$m.trx" --results-directory "$O" > "$O/$m.log" 2>&1
  rc=$?
  if [ -f "$O/$m.trx" ]; then python -X utf8 -I "$H/mut_tp.py" table "$O/$m.trx" "$m" >> "$O/table.tsv"; else echo "$m	ビルドか実行が落ちた rc=$rc" >> "$O/table.tsv"; fi
done
git -C "$T" checkout -q -- .
echo "rc=0 $(date +%H:%M:%S)" > "$O/done.mark"
