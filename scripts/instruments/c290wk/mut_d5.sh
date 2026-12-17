#!/usr/bin/env bash
# (2013) c290wk 後半：D5 を〈充足＞0〉に緩めた後の突然変異の回し直し（使い捨ての木＝枝の頭を detached で・出力は measurements/m2013_20261218/mut2_M*.txt）。
#   bash scripts/instruments/c290wk/mut_d5.sh <枝の木> <作業フォルダ>   待つ印は <作業フォルダ>/mut2.done
SRC=${1:?枝の木}; W=${2:?作業フォルダ}; T=$W/mtree; A=$W/m_art; OUTD=$SRC/measurements/m2013_20261218
rm -f $W/mut2.done; mkdir -p $W/mut2
H=$(git -C $SRC rev-parse --short HEAD)
[ -d $T ] || git -C $SRC worktree add -q --detach $T $H
F=$T/PriceOfBread.SimCore/EconomyStep.cs
for M in M0 M1 M2; do
  git -C $T checkout -q -- PriceOfBread.SimCore/EconomyStep.cs
  case $M in
    M1) python -I -X utf8 $SRC/scripts/instruments/tools/replace1.py $F 'coreSold / coreDemand : (available > 1e-12 ? 1.0 : 0); if (!p2)' 'coreSold / coreDemand : 0; if (!p2)' ;;
    M2) python -I -X utf8 $SRC/scripts/instruments/tools/replace1.py $F 'out double t1Mc, out double t1Base);' 'out double t1Mc, out double t1Base); if (!(t1Prev > 0)) s.Output = 0;' ;;
  esac
  dotnet build $T/PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $W/mut2/build_$M.log 2>&1 || { echo "BUILDFAIL $M" >> $W/mut2/err.txt; continue; }
  dotnet test $T/PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "FullyQualifiedName~ZeroDemandRationTests" --logger "trx;LogFileName=$W/mut2/$M.trx" > $W/mut2/$M.log 2>&1
  { echo "突然変異 $M（使い捨ての木 $H＝D5 を〈充足＞0〉に緩めた後）"; python -I -X utf8 - $W/mut2/$M.trx <<'PY'
import sys,re
t=open(sys.argv[1],encoding='utf-8-sig').read()
for n,o in sorted(re.findall(r'testName="[^"]*\.([^".]+)"[^>]*outcome="(\w+)"',t)): print(n+'\t'+('緑' if o=='Passed' else '赤'))
PY
  } | tr -d '\r' > $OUTD/mut2_$M.txt
done
git -C $T checkout -q -- PriceOfBread.SimCore/EconomyStep.cs
echo "rc=0 $(date '+%F %T')" > $W/mut2.done
