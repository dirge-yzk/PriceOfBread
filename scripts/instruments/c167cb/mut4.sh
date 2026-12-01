#!/usr/bin/env bash
# (1511) c167cb 突然変異 μ4（事前登録の追記 1）：使い捨ての木の PopDecision.cs の Move で、受け手の大きさを 0.01×量だけ減らす。new と old の試験で 1 回ずつ。結果は $W/mutation.txt へ足す。
W=D:/PoB_work/c167cb_work; T=D:/PoB_work/wt_c167cb_mut; O=$W/mutation.txt
F=PriceOfBread.Tests/ClsflowInstrumentTests.cs; P=PriceOfBread.SimCore/PopDecision.cs
mkdir -p $W/tmp; export TEMP=$W/tmp TMP=$W/tmp AVALONIA_TELEMETRY_OPTOUT=1
cd $T || exit 1
echo "# μ4（追記 1）$(date '+%F %T')" >> $O
python -X utf8 - <<'PY' > $W/mut_mu4.edit.txt 2>&1 || { echo "mu4 編集に失敗" >> $O; exit 1; }
p='D:/PoB_work/wt_c167cb_mut/PriceOfBread.SimCore/PopDecision.cs'
b=open(p,'rb').read(); o=b'Pop.Blend(src, dst, amount);'
assert b.count(o)==1
open(p,'wb').write(b.replace(o, o+b' dst.Size -= 0.01 * amount;')); print('ok mu4')
PY
for form in new old; do
  if [ $form = old ]; then git checkout -q d71f08e97 -- $F; else git checkout -q HEAD -- $F; fi
  dotnet build PriceOfBread.Tests -c Release --artifacts-path $W/art_mut -v q -nologo > $W/mut_${form}_mu4.build.txt 2>&1 || { echo "$form mu4 BUILDFAIL" >> $O; continue; }
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $W/art_mut --no-build --filter "FullyQualifiedName~ClsflowInstrumentTests" > $W/mut_${form}_mu4.test.txt 2>&1
  echo "$form mu4 rc=$? $(grep -E '合計:' $W/mut_${form}_mu4.test.txt | tail -1 | cut -c1-90)" >> $O
  grep -E "^\s+失敗 " $W/mut_${form}_mu4.test.txt | cut -c1-120 >> $O
  grep -E "≠|対照" $W/mut_${form}_mu4.test.txt | cut -c1-200 | sed 's/^ */    文 /' >> $O
done
git checkout -q HEAD -- $P $F
echo "木の残り：$(git status --short | wc -l) 件" >> $O
