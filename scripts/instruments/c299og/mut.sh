#!/bin/bash
# (2046) c299og 突然変異の台本。使い捨ての木（呼び手が用意した worktree）で 1 本ずつ当てて試験を回す。使い方: mut.sh <木> <mu1|mu2|mu3>
set -e
T="$1"; M="$2"; F="$T/PriceOfBread.SimCore/Instruments/InstrumentsOpening.cs"
python -I -X utf8 - "$F" "$M" <<'PY'
import sys
p,m=sys.argv[1],sys.argv[2]; b=open(p,'rb').read().decode('utf-8')
def rep(o,n):
    global b
    assert b.count(o)==1, o
    b=b.replace(o,n)
if m=='mu1':   # 中央を最小で書く
    rep('C(fMed); C(fMin)','C(fMin); C(fMin)')
elif m=='mu2': # 予算の変わりを opened でなく直前の月と比べる（opened の控えを毎行で更新する）
    rep('for (int k = 0; k < 5; k++) C(ow.OpenedBudget is { } ob ? bud[k] - ob[k] : double.NaN);','for (int k = 0; k < 5; k++) { C(ow.OpenedBudget is { } ob ? bud[k] - ob[k] : double.NaN); if (ow.OpenedBudget is not null) ow.OpenedBudget[k] = bud[k]; }')
elif m=='mu3': # d1 の行を戻す（opened の行を d1 の名でも書く）
    rep('foreach (var s in rows) OpenWrite(os, false, s);\n            }\n        }\n        if (warm)','foreach (var s in rows) OpenWrite(os, false, s);\n                var d1 = new List<string>(); OpeningMarketRows("d1", 0, n.World, d1, record: false);\n                foreach (var s in d1) OpenWrite(os, false, s);\n            }\n        }\n        if (warm)')
open(p,'wb').write(b.encode('utf-8'))
PY
cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$T/../c299og_mut_art_$M" --filter "FullyQualifiedName~OpeningGaugeInstrumentTests" 2>&1 | grep -E "失敗|成功|error|Failed|Passed" | head -8
