#!/usr/bin/env bash
# (2057) c302tx 突然変異：使い捨ての木で Territory.cs の Rehome の注の 1 行目を文 1 つに差し替え、門の試験を回して赤と緑を表にする。
# 使い方：bash mut.sh <使い捨ての木> <出力フォルダ> <突然変異の名 mu1|mu2|mu3|mu4> ...（複数を順に回す）
#   mu1＝旧の 0 戻し。mu2＝前の在庫＝在庫 だけを書く。mu3＝tr の形（作った分だけ残す）。mu4＝指示の形（作った分と輸出を残す）。
#   Sovereign を分ける if は戻さない（門の試験は Ceded だけを呼ぶ）。
T="${1:?木}"; O="${2:?出力}"; shift 2; mkdir -p "$O"
cd "$T" || exit 2
F=PriceOfBread.SimCore/Territory.cs
NEW='// (2057) c302tx 州が移っても市場の月の帳（作った分・売れた量・輸入・輸出・不足・世帯の買い・前の在庫）は 0 に戻さない＝州と一緒に移る。'
ART=D:/PoB_work/c302tx_art_mut
for MU in "$@"; do
  case "$MU" in
    mu1) REP='foreach (var m in r.Markets) { m.PrevStock = m.Stock; m.LastProduced = m.LastSold = m.LastImport = m.LastExport = m.LastShortage = 0; m.PopBought = null; }' ;;
    mu2) REP='foreach (var m in r.Markets) { m.PrevStock = m.Stock; }' ;;
    mu3) REP='foreach (var m in r.Markets) { m.PrevStock = m.Stock - m.LastProduced; m.LastSold = m.LastImport = m.LastExport = m.LastShortage = 0; m.PopBought = null; }' ;;
    mu4) REP='foreach (var m in r.Markets) { m.PrevStock = m.Stock - m.LastProduced + m.LastExport; m.LastSold = m.LastImport = m.LastShortage = 0; m.PopBought = null; }' ;;
    *) echo "知らない突然変異 $MU"; continue ;;
  esac
  git checkout -q -- "$F"
  MSYS_NO_PATHCONV=1 python -I -X utf8 scripts/instruments/tools/replace1.py "$F" "$NEW" "$REP" > "$O/$MU.replace.txt" 2>&1 || { echo "$MU 置き換えに失敗"; continue; }
  git diff --stat > "$O/$MU.diffstat.txt"
  if ! dotnet build PriceOfBread.Tests -c Release --artifacts-path "$ART" > "$O/$MU.build.log" 2>&1; then echo "$MU BUILD FAILED"; git checkout -q -- "$F"; continue; fi
  dotnet test PriceOfBread.Tests -c Release --no-build --artifacts-path "$ART" --filter "FullyQualifiedName~RehomeKeepProducedTests|FullyQualifiedName~NationgoodOutputEventTests|FullyQualifiedName~InvariantTests" --logger "trx;LogFileName=$MU.trx" --results-directory "$O" > "$O/$MU.test.log" 2>&1
  echo "$MU test rc=$?"
  git checkout -q -- "$F"
done
echo done > "$O/mut.done"
