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
run M1full "                held = false;
"
cp $O/orig.cs $F
echo done > $O/mut1full.done
