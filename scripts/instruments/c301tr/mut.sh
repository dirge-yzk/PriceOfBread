#!/usr/bin/env bash
# (2052) c301tr 突然変異：使い捨ての木で Territory.cs の Rehome の 1 行を差し替え、門の試験を回して赤と緑を表にする。
# 使い方：bash mut.sh <使い捨ての木> <出力フォルダ> <突然変異の名 mu1|mu2>
#   mu1＝旧の 0 戻しに戻す。mu2＝前の在庫＝在庫 のまま作った分だけ残す。
T="${1:?木}"; O="${2:?出力}"; MU="${3:?mu1|mu2}"; mkdir -p "$O"
cd "$T" || exit 2
F=PriceOfBread.SimCore/Territory.cs
NEW='m.PrevStock = m.Stock - m.LastProduced; m.LastSold = m.LastImport = m.LastExport = m.LastShortage = 0;'
case "$MU" in
  mu1) REP='m.PrevStock = m.Stock; m.LastProduced = m.LastSold = m.LastImport = m.LastExport = m.LastShortage = 0;' ;;
  mu2) REP='m.PrevStock = m.Stock; m.LastSold = m.LastImport = m.LastExport = m.LastShortage = 0;' ;;
  *) echo "知らない突然変異 $MU"; exit 2 ;;
esac
git checkout -q -- "$F"
python -I -X utf8 scripts/instruments/tools/replace1.py "$F" "$NEW" "$REP" > "$O/$MU.replace.txt" 2>&1 || { echo "置き換えに失敗"; cat "$O/$MU.replace.txt"; exit 3; }
git diff --stat > "$O/$MU.diffstat.txt"
ART=D:/PoB_work/c301tr_art_mut
dotnet build PriceOfBread.Tests -c Release --artifacts-path "$ART" > "$O/$MU.build.log" 2>&1 || { echo "BUILD FAILED"; tail -20 "$O/$MU.build.log"; git checkout -q -- "$F"; exit 3; }
dotnet test PriceOfBread.Tests -c Release --no-build --artifacts-path "$ART" --filter "FullyQualifiedName~RehomeKeepProducedTests|FullyQualifiedName~NationgoodOutputEventTests|FullyQualifiedName~InvariantTests" --logger "trx;LogFileName=$MU.trx" --results-directory "$O" > "$O/$MU.test.log" 2>&1
RC=$?
git checkout -q -- "$F"
echo "$MU test rc=$RC"
exit 0
