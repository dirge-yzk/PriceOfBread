#!/bin/bash
# (2068) c305rp 突然変異：使い捨ての木で Simulation.cs のぼろ布製紙の投入の行を書き換え、RagPaperRecipeTests（R1・R2）を回して赤と緑を書く。
# 使い方: bash mut.sh <使い捨ての木（線の頭の worktree）> <出力のファイル> <作業フォルダ>
# 書き換えは python のバイトの置き換え（1 か所だけ一致することを確かめる）。終わったら印 <出力>.done を書く。
set -u
TREE=$1; OUT=$2; WORK=$3
F="$TREE/PriceOfBread.SimCore/Simulation.cs"
NEW='Inputs = [new Input(Catalog.HempId, 1.0), new Input(Catalog.LaborId'
: > "$OUT"
run_one () {
  local name=$1 rep=$2
  git -C "$TREE" checkout -q -- PriceOfBread.SimCore/Simulation.cs
  python -I -X utf8 - "$F" "$NEW" "$rep" <<'PY'
import sys
p, a, b = sys.argv[1], sys.argv[2].encode('utf-8'), sys.argv[3].encode('utf-8')
d = open(p, 'rb').read()
assert d.count(a) == 1, d.count(a)
open(p, 'wb').write(d.replace(a, b))
PY
  dotnet test "$TREE/PriceOfBread.Tests" -c Release --artifacts-path "$WORK/mut_art" --filter "FullyQualifiedName~RagPaperRecipeTests" --logger "trx;LogFileName=$WORK/mut_$name.trx" > "$WORK/mut_$name.log" 2>&1
  local rc=$?
  local r1 r2
  r1=$(grep -o 'testName="[^"]*R1_[^"]*"[^>]*outcome="[A-Za-z]*"' "$WORK/mut_$name.trx" | grep -o 'outcome="[A-Za-z]*"')
  r2=$(grep -o 'testName="[^"]*R2_[^"]*"[^>]*outcome="[A-Za-z]*"' "$WORK/mut_$name.trx" | grep -o 'outcome="[A-Za-z]*"')
  local cs
  cs=$(grep -o '\[C[0123]\]' "$WORK/mut_$name.trx" | sort -u | tr '\n' ' ')   # 追記 2：R2 の条件ごとの赤（C1 綿布の需要・C2 材料の充足・C3 麻の需要）
  echo -e "$name\trc=$rc\tR1 $r1\tR2 $r2\tR2 の赤の条件 [${cs}]\t置き換え: $rep" >> "$OUT"
}
run_one base "$NEW"
run_one mu1 'Inputs = [new Input(Catalog.HempId, 1.0), new Input(Catalog.CottonClothId, 0.4), new Input(Catalog.LaborId'
run_one mu2 'Inputs = [new Input(Catalog.LaborId'
run_one mu3 'Inputs = [new Input(Catalog.HempId, 0.6), new Input(Catalog.LaborId'
git -C "$TREE" checkout -q -- PriceOfBread.SimCore/Simulation.cs
echo done > "$OUT.done"
