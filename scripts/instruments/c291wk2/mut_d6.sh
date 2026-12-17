#!/usr/bin/env bash
# (2017) c291wk2：D6 を足した後の突然変異（使い捨ての木＝枝の頭を detached で・出力は measurements/m2017_20261218/mut_M*.txt）。
#   bash scripts/instruments/c291wk2/mut_d6.sh <枝の木> <作業フォルダ>   待つ印は <作業フォルダ>/mut.done
SRC=${1:?枝の木}; W=${2:?作業フォルダ}; T=$W/mtree; A=$W/m_art; OUTD=$SRC/measurements/m2017_20261218
rm -f $W/mut.done; mkdir -p $W/mut
H=$(git -C $SRC rev-parse --short HEAD)
[ -d $T ] || git -C $SRC worktree add -q --detach $T $H; git -C $T checkout -q --detach $H
F=$T/PriceOfBread.SimCore/EconomyStep.cs
for M in ${MUTS:-M0 M1 M2}; do   # MUTS＝回す突然変異の名（後半で M3 を足した＝MUTS=M3 で M3 だけ）
  git -C $T checkout -q -- PriceOfBread.SimCore/EconomyStep.cs
  case $M in
    M1) python -I -X utf8 $SRC/scripts/instruments/tools/replace1.py $F 'coreSold / coreDemand : (available > 1e-12 ? 1.0 : 0); if (!p2)' 'coreSold / coreDemand : 0; if (!p2)' ;;
    M2) python -I -X utf8 $SRC/scripts/instruments/tools/replace1.py $F 'out double t1Mc, out double t1Base);' 'out double t1Mc, out double t1Base); if (!(t1Prev > 0)) s.Output = 0;' ;;
    M3) python -I -X utf8 $SRC/scripts/instruments/tools/replace1.py $F 'double t1Prev = s.Output;' 'double t1Prev = s.Output; double m3Prev = s.DesiredOutput;' && python -I -X utf8 $SRC/scripts/instruments/tools/replace1.py $F 'out double t1Mc, out double t1Base);' 'out double t1Mc, out double t1Base); if (!(m3Prev > 0)) s.Output = 0;' ;;   # 前の月の作りたい量が 0（採算 0）の作り手は起きない＝D6 だけが見る道
  esac
  dotnet build $T/PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $W/mut/build_$M.log 2>&1 || { echo "BUILDFAIL $M" >> $W/mut/err.txt; continue; }
  dotnet test $T/PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "FullyQualifiedName~ZeroDemandRationTests" --logger "trx;LogFileName=$W/mut/$M.trx" > $W/mut/$M.log 2>&1
  { echo "突然変異 $M（使い捨ての木 $H＝D6 を足した後）"; python -I -X utf8 - $W/mut/$M.trx <<'PY'
import sys,re
t=open(sys.argv[1],encoding='utf-8-sig').read()
for n,o in sorted(re.findall(r'testName="[^"]*\.([^".]+)"[^>]*outcome="(\w+)"',t)): print(n+'\t'+('緑' if o=='Passed' else '赤'))
PY
  } | tr -d '\r' > $OUTD/mut_$M.txt
done
git -C $T checkout -q -- PriceOfBread.SimCore/EconomyStep.cs
echo "rc=0 $(date '+%F %T')" > $W/mut.done
