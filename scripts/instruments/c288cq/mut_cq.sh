#!/usr/bin/env bash
# (2002) c288cq 突然変異の台本：使い捨ての木で Politics.cs を 1 か所ずつ壊し、ConscriptWarGateTests の赤と緑を数える。
# 使い方: bash scripts/instruments/c288cq/mut_cq.sh <木のコミット> <作業フォルダ> <出力フォルダ>
#   作業フォルダに worktree を作り（--detach）、突然変異ごとにビルドと試験を回し、<出力フォルダ>/mut_<名>.txt に試験ごとの結果を書く。終わりに worktree を消す。
#   終わりに <作業フォルダ>/mut.done に rc=<数> を書く（waitmark の印）。
C="${1:?コミット}"; WD="${2:?作業フォルダ}"; OUT="${3:?出力}"
REPO=$(git rev-parse --show-toplevel); T="$WD/mut"; ART="$WD/mut_art"; mkdir -p "$OUT"; rm -f "$WD/mut.done"
git -C "$REPO" worktree add --detach "$T" "$C" > "$WD/mut_wt.log" 2>&1 || { echo "rc=8 worktree" > "$WD/mut.done"; exit 8; }
P="$T/PriceOfBread.SimCore/Politics.cs"
LAW='w.ConscriptionLaw >= ConscriptionLaw.Selective && '
CIV='x.CivilWarParent is null && '
EXI='d.Wars.Exists(x => x.CivilWarParent is null && (x.A == sp || x.B == sp));'
fail=0
for M in M0 M1 M2 M3 M4; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore/Politics.cs
  case $M in
    M0) A='bool atWarNow = ConscriptWarNow(w);'; B='bool atWarNow = w.AtWarNow;' ;;
    M1) A="$LAW"; B='' ;;
    M2) A="$CIV"; B='' ;;
    M3) A='>= ConscriptionLaw.Selective && w.Diplomacy'; B='>= ConscriptionLaw.Universal && w.Diplomacy' ;;
    M4) A="$EXI"; B='d.Wars.Exists(x => x.CivilWarParent is null && (x.A == sp || x.B == sp)) && !w.InCivilWar;' ;;
  esac
  python -I -X utf8 "$REPO/scripts/instruments/tools/replace1.py" "$P" "$A" "$B" > "$OUT/mut_$M.txt" 2>&1 || { echo "置き換え失敗" >> "$OUT/mut_$M.txt"; fail=$((fail+1)); continue; }
  git -C "$T" diff --stat >> "$OUT/mut_$M.txt"
  dotnet build "$T/PriceOfBread.Tests" -c Release --artifacts-path "$ART" > "$WD/mut_build_$M.log" 2>&1 || { echo "ビルド失敗" >> "$OUT/mut_$M.txt"; fail=$((fail+1)); continue; }
  dotnet test "$T/PriceOfBread.Tests" -c Release --no-build --artifacts-path "$ART" --filter "FullyQualifiedName~ConscriptWarGateTests" --logger "trx;LogFileName=$WD/mut_$M.trx" > "$WD/mut_test_$M.log" 2>&1
  python -I -X utf8 "$REPO/scripts/instruments/c288cq/trx_sum.py" "$WD/mut_$M.trx" >> "$OUT/mut_$M.txt"
done
git -C "$T" checkout -q -- PriceOfBread.SimCore/Politics.cs
git -C "$REPO" worktree remove --force "$T" >> "$WD/mut_wt.log" 2>&1
echo "rc=$fail $(date +%H:%M)" > "$WD/mut.done"
