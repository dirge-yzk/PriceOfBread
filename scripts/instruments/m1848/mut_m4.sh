#!/bin/bash
# (1848) 合流：c251bx の反証役 v の中 1 の確かめ（M4 を欄の形で回す＝型でない名 Megaprojects を CanalGate の欄として戻すと RetiredNameRosterTests の DeletedBx1846 が赤になるか）。
# 使い捨ての木（木 A 4e44bf546 の detached worktree）で回し、出力を measurements/m1848_20261213/mut_m4_bx.txt へ写す。使い方：mut_m4.sh <使い捨ての木> <出力>
T=${1:?木}; OUT=${2:?出力}; cd "$T" || exit 1
: > "$OUT"
run() { # 名 ファイル 前 後
  python -I -X utf8 - "$2" "$3" "$4" <<'PY'
import sys
p,a,b=sys.argv[1:4]; s=open(p,'rb').read().decode('utf-8'); assert s.count(a)==1,a; open(p,'wb').write(s.replace(a,b,1).encode('utf-8'))
PY
  echo "== $1 $(git diff --stat | tail -1)" >> "$OUT"
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/m1848_work/mut_art --filter "FullyQualifiedName~RetiredNameRosterTests" 2>&1 | grep -E "成功!|失敗!|error CS|DeletedBx1846" | head -4 >> "$OUT"
  git checkout -q -- "$2"
}
echo "== M0 元のまま" >> "$OUT"
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/m1848_work/mut_art --filter "FullyQualifiedName~RetiredNameRosterTests" 2>&1 | grep -E "成功!|失敗!|error CS" | head -3 >> "$OUT"
run M4f PriceOfBread.SimCore/CanalGate.cs "public static class CanalGate
{" "public static class CanalGate
{
    internal static int Megaprojects;"
run M4c PriceOfBread.SimCore/Coefficients.cs "public sealed partial class Coefficients   // 全体のチューニング係数（§9-A/§9-D）
{" "public sealed partial class Coefficients   // 全体のチューニング係数（§9-A/§9-D）
{
    public double DiscontentLawGap = 0.0;"
echo done >> "$OUT"
