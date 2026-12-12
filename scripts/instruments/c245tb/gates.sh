#!/bin/bash
# 使い方: gates.sh <木> <出力の名> ・木で試験を隔離ビルドして TradeBiasRemovedTests を回し、trx と要約を作業フォルダへ。終わりに <出力>.done を書く
T=$1; N=$2; W=D:/PoB_work/c245tb_work
cd "$T" || exit 9
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c245tb_art_$N --filter "FullyQualifiedName~TradeBiasRemovedTests" --logger "trx;LogFileName=$W/$N.trx" > $W/$N.log 2>&1
echo "rc=$?" > $W/$N.done
