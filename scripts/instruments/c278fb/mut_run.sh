#!/usr/bin/env bash
# (1953) c278fb 突然変異の束：使い捨ての木 <木>（実装の頭で detach）に μ0〜μ10 を 1 つずつ当て、T1〜T7 を回して表を書く。
# 使い方: bash mut_run.sh <木> <実装の頭> <出力の表> <作業フォルダ>
T=$1; HEAD=$2; OUT=$3; WK=$4
S=$(cd "$(dirname "$0")" && pwd)
: > "$OUT"
for m in m0 m1 m2 m3 m4 m5 m6 m7 m8 m9 m10; do
  git -C "$T" checkout -q --force "$HEAD" -- PriceOfBread.SimCore
  if [ "$m" = m0 ]; then git -C "$T" checkout -q --force 04e1aa5e7 -- PriceOfBread.SimCore; else python -I -X utf8 "$S/mut.py" "$T" "$m" >> "$WK/mut_apply.log" 2>&1; fi
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path D:/PoB_work/c278fb_mutart --filter "FullyQualifiedName~StateFractionalBuildTests" --logger "trx;LogFileName=$WK/mut_$m.trx" > "$WK/mut_$m.log" 2>&1
  red=$(grep -o 'testName="[^"]*" [^>]*outcome="Failed"' "$WK/mut_$m.trx" 2>/dev/null | sed 's/testName="[^"]*\.\([^".]*\)".*/\1/' | cut -d_ -f1 | sort -u | tr '\n' ' ')
  tot=$(grep -o 'total="[0-9]*"' "$WK/mut_$m.trx" 2>/dev/null | head -1)
  printf '%s\t赤: %s\t%s\n' "$m" "${red:-なし}" "$tot" >> "$OUT"
done
git -C "$T" checkout -q --force "$HEAD" -- PriceOfBread.SimCore
echo done > "$WK/mut.done"
