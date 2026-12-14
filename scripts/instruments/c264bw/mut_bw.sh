#!/usr/bin/env bash
# (1898) c264bw 突然変異の台本。使い捨ての木 <木> で、Simulation.cs に突然変異を 1 つずつ当てて名指しの試験を回す。
# 呼び方：bash mut_bw.sh <使い捨ての木> <出力フォルダ> <旧の木のコミット（M1＝旧の Simulation.cs）>
# M1：Simulation.cs を旧のコミットの物に戻す（＝何もしない実装 M0 と同じ）
# M2：key から FertilePool を外して Size だけにする（事前のパスと配りの両方）
# M3：regShare を掛け忘れる（bk＝key÷regKey）＝前半の形（82a16ed13）での突然変異
# (1898) 後半：反証役の低で配りを bk＝key÷massBirthKey へ約分し regKey・regShare を消したので、M2 と M3 を新しい行へ当て直した。
#   M3（後半）：分母を国の鍵の和でなく総数の物差し massBirthWeight に取り違える（二つの物差しを混ぜる）
set -u
T=$1; O=$2; OLD=$3
F=PriceOfBread.SimCore/Simulation.cs
R="python -I -X utf8 scripts/instruments/tools/replace1.py"
cd "$T" || exit 2
for m in M1 M2 M3; do
  git checkout -q HEAD -- $F
  case $m in
    M1) git show "$OLD:$F" > $F ;;
    M2) $R $F 'double key = p.Size * FertilePool(p, c);' 'double key = p.Size;' &&
        $R $F 'noMothers ? 0 : p.Size * FertilePool(p, c) / massBirthKey;' 'noMothers ? 0 : p.Size / massBirthKey;' ;;
    M3) $R $F 'noMothers ? 0 : p.Size * FertilePool(p, c) / massBirthKey;' 'noMothers ? 0 : p.Size * FertilePool(p, c) / massBirthWeight;' ;;
  esac
  git diff -- $F > "$O/mut_$m.diff"
  dotnet test PriceOfBread.Tests -c Release --artifacts-path "$O/art" --filter "FullyQualifiedName~DemographyBirthWeightTests" > "$O/mut_$m.txt" 2>&1
  echo "$m rc=$?" >> "$O/mut_rc.txt"
done
git checkout -q HEAD -- $F
echo done > "$O/mut.done"
