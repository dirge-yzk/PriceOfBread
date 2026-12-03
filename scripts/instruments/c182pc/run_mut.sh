#!/bin/bash
# 使い捨ての木で突然変異を 1 本ずつ当て、ColonyConservationWarTests の結果を mutation.txt へ
T=D:/PoB_work/c182pc_work/mut; OUT=$1
: > $OUT
for m in mu1 mu2; do
  git -C $T checkout -q -- PriceOfBread.SimCore
  python -I -X utf8 - $T $m <<'PY' >> $OUT
import sys
t,m=sys.argv[1:3]
if m=='mu1': f,o,n='Diplomacy.cs','if (r.Tier == RegionTier.Colonial) SovereignColonialRegions++;','if (r.Tier == RegionTier.Colonial) { }'
else: f,o,n='Territory.cs','if (tierLeft == RegionTier.Core) dg.SovereignColonialRegions--;','if (tierLeft == RegionTier.Core) { }'
p=t+'/PriceOfBread.SimCore/'+f
b=open(p,'rb').read().decode('utf-8'); assert b.count(o)==1; open(p,'wb').write(b.replace(o,n).encode('utf-8'))
print(m,'applied',f)
PY
  dotnet test $T/PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c182pc_art_mut --filter "FullyQualifiedName~ColonyConservationWarTests" > $T/../mut_$m.log 2>&1
  echo "$m: $(grep -a '失敗:' $T/../mut_$m.log | cut -c1-120)" >> $OUT
  grep -a "\[FAIL\]" $T/../mut_$m.log | cut -c1-200 >> $OUT
done
git -C $T checkout -q -- PriceOfBread.SimCore
echo done >> $OUT
