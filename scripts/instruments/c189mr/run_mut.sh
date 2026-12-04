#!/bin/bash
# (1627) 使い捨ての木で突然変異を当て、試験を trx で回し、差分と trx の要約を 1 つのファイルへ追記する。
# 使い方：bash run_mut.sh <木> <台本> <名> <試験クラス> <出力> <trx の置き場>
T=$1; S=$2; N=$3; C=$4; O=$5; X=$6
cd "$T" || exit 2
git checkout -q -- PriceOfBread.SimCore || exit 2
python -I -X utf8 "$S" "$N" || exit 3
{ echo "== $N"; git diff -U0 -- PriceOfBread.SimCore | grep -E '^[-+][^-+]'; } >> "$O"
dotnet test PriceOfBread.Tests -c Release --artifacts-path "$T/../art" --filter "FullyQualifiedName~$C" --logger "trx;LogFileName=${C}_$N.trx" --results-directory "$X" 2>&1 | grep -E '^\s*(失敗|Failed|失敗!|成功!|Passed!|Failed!)' >> "$O"
git checkout -q -- PriceOfBread.SimCore
