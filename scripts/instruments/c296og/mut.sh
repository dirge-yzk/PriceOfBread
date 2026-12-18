#!/bin/bash
# (2037) c296og 突然変異の台本。使い捨ての木（呼び手が用意した worktree）で 1 本ずつ当てて試験を回す。使い方: mut.sh <木> <mu1|mu2>
set -e
T="$1"; M="$2"; F="$T/PriceOfBread.SimCore/Instruments/InstrumentsOpening.cs"
if [ "$M" = mu1 ]; then
  python -I -X utf8 - "$F" <<'PY'
import sys
p=sys.argv[1]; b=open(p,'rb').read()
o=b'OpenWrite(os, true, OpeningNationRow(warm ? "opened" : "built", 0, n.World, ow));'
assert b.count(o)==1
open(p,'wb').write(b.replace(o,b'if (!warm) OpenWrite(os, true, OpeningNationRow("built", 0, n.World, ow));'))
PY
elif [ "$M" = mu2 ]; then
  python -I -X utf8 - "$F" <<'PY'
import sys
p=sys.argv[1]; b=open(p,'rb').read()
o=b'if (++os.Days != 1 || !Wants("openmk_s")) return;'
assert b.count(o)==1
open(p,'wb').write(b.replace(o,o+b' sim.Nations[0].World.Regions[0].Markets[Catalog.BreadId].Price *= 1.0000001;'))
PY
fi
cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$T/../c296og_mut_art_$M" --filter "FullyQualifiedName~OpeningGaugeInstrumentTests" 2>&1 | grep -E "失敗|成功|error" | head -8
