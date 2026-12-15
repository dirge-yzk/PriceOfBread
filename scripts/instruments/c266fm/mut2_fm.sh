#!/bin/bash
# (1905) 反証の直しの後の突然変異 M1（新の木で取り直し）・M5・M6
T=D:/PoB_work/c266fm_work/mt
F=$T/PriceOfBread.SimCore/Formations.cs
O=D:/PoB_work/c266fm_work/mut2
mkdir -p $O
cp $F $O/orig.cs
run() {
  name=$1; old=$2
  cp $O/orig.cs $F
  python -I -X utf8 - "$F" "$old" <<'PY'
import sys
p,o=sys.argv[1],sys.argv[2]
b=open(p,'rb').read().decode('utf-8')
assert b.count(o)==1,(o,b.count(o))
open(p,'wb').write(b.replace(o,'').encode('utf-8'))
PY
  (cd $T && dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c266fm_work/mtart --filter "FullyQualifiedName~FormationRevertTests|FullyQualifiedName~FormationHoldInstrumentTests" > $O/$name.log 2>&1)
  echo "== $name" >> $O/summary.txt
  grep -E "\[FAIL\]|合計:" $O/$name.log >> $O/summary.txt
}
rm -f $O/summary.txt
cp $O/orig.cs $F
(cd $T && dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c266fm_work/mtart --filter "FullyQualifiedName~FormationRevertTests|FullyQualifiedName~FormationHoldInstrumentTests" > $O/M0.log 2>&1)
echo "== M0（そのまま）" >> $O/summary.txt; grep -E "\[FAIL\]|合計:" $O/M0.log >> $O/summary.txt
run M1 "                if (!held) floor = 0;   // (1905) 名乗った名の規則を満たさなくなった＝段を問わず探す"
run M5 "            if (!held && best.Tier <= tier0) continue;   // (1905) 戻り（段が下がるか同じ段の別の名）＝都は動かさない"
run M6 "                if (!held && d.RenameNation(power, power.BaseName)) power.FormationTier = 0;   // (1905) 戻りの行き先が先着で取られた＝元の名へ戻る"
cp $O/orig.cs $F
echo done > $O/mut.done
