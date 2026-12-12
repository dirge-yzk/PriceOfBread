#!/usr/bin/env bash
# (1826) c246rw 突然変異の台本：使い捨ての木（<木>＝git worktree・HEAD が挙動のコミット）で Military.RecruitPool を壊し、
#   名指しの --filter "FullyQualifiedName~RecruitWageLaborPriceTests" を回して門ごとの赤と緑を書く。
#   使い方: bash mut.sh <使い捨ての木> <出力フォルダ>   ＝出力フォルダに mu<N>.diff・mu<N>.log・mu<N>.trx と表 table.txt。終わりに done を書く。
set -u
T="$1"; O="$2"; mkdir -p "$O"
F="$T/PriceOfBread.SimCore/Military.cs"
cp "$F" "$O/Military.cs.orig"
apply() {   # $1=名 $2=旧 $3=新
  python -I -X utf8 -c "
import sys
p,old,new=sys.argv[1],sys.argv[2],sys.argv[3]
s=open(p,'rb').read().decode('utf-8')
assert s.count(old)==1,(old,s.count(old))
open(p,'wb').write(s.replace(old,new).encode('utf-8'))" "$F" "$2" "$3"
}
run() {   # $1=名
  ( cd "$T" && git diff -- PriceOfBread.SimCore/Military.cs > "$O/$1.diff" )
  ( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$O/art" --filter "FullyQualifiedName~RecruitWageLaborPriceTests" --logger "trx;LogFileName=$O/$1.trx" > "$O/$1.log" 2>&1 )
  local row="$1"
  for g in G1 G2 G3 G4; do
    if grep -q "失敗 PriceOfBread.Tests.RecruitWageLaborPriceTests.${g}_" "$O/$1.log"; then row="$row $g=赤"; elif grep -q "成功!\|失敗!" "$O/$1.log"; then row="$row $g=緑"; else row="$row $g=?"; fi
  done
  echo "$row  | $(grep -E '^(成功|失敗)!' "$O/$1.log" | head -1 | cut -c1-80)" >> "$O/table.txt"
  cp "$O/Military.cs.orig" "$F"
}
: > "$O/table.txt"
echo "木 $(cd "$T" && git rev-parse --short HEAD)" >> "$O/table.txt"
run mu0_none
apply mu1 '            { adults += WorkingAdults(p); heads += p.Size; }' '            { adults += WorkingAdults(p); heads += p.Size; bill += Math.Max(0, p.EarnedPerMonth.Value); }'
apply mu1 '            if (s.GoodId != Catalog.LaborId && s.GoodId != Catalog.FarmLaborId) continue;' '            if (s.GoodId >= 0) continue;'
run mu1_earned
apply mu2 'if (sold > 0 && m.Price > 0) bill += sold * m.Price;' 'if (sold > 0 && m.Price > 0) bill += sold;'
run mu2_noprice
apply mu3 'if (s.Bankrupt || !EconomyStep.IsHumanLaborSupply(s) || ' 'if (s.Bankrupt || '
run mu3_nohuman
apply mu4 'double sold = m.LastProduced > 1e-12 ? s.Output * (m.LastSold / m.LastProduced) : 0;' 'double sold = s.Output;'
run mu4_output
( cd "$T" && git diff --stat -- PriceOfBread.SimCore/Military.cs ) > "$O/restored.txt"
echo done > "$O/done"
