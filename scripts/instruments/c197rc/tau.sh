#!/usr/bin/env bash
# (1690) c204fj 注：旗 ConscriptTargetByEnvelope は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1658) c197rc 突然変異 τ1〜τ3（試験の直しを確かめる・使い捨ての木 D:/PoB_work/c197rc_work/mt）
MT=D:/PoB_work/c197rc_work/mt; A=D:/PoB_work/c197rc_work/mt_art; O=D:/PoB_work/c197rc_work/tau_raw.tsv
F="FullyQualifiedName~NationalConsciousnessRemovedTests|FullyQualifiedName~MilitaryTests|FullyQualifiedName~WarExitFromCapacityTests|FullyQualifiedName~ConscriptTargetByEnvelopeTests"
cd $MT; : > $O
for m in none t1 t2 t3; do
  git checkout -q -- . ; git checkout -q c394b9d29 -- .
  case $m in
    t1) python -I -X utf8 -c "
p='PriceOfBread.Tests/ConscriptTargetByEnvelopeTests.cs';b=open(p,'rb').read()
o=b'var b = War(1, NationConfig.France(), NationConfig.Britain(), 0.2);\n        b.W.ConscriptionLaw = law;'
assert b.count(o)==1;open(p,'wb').write(b.replace(o,o.replace(b'War(1',b'War(0')))" || exit 1;;
    t2) python -I -X utf8 -c "
p='PriceOfBread.SimCore/Military.cs';b=open(p,'rb').read()
o=b'        if (atWar && w.Mobilized) conscriptFrac = Math.Max(conscriptFrac, c.MobilizationConscriptFrac.Value);'
assert b.count(o)==1;open(p,'wb').write(b.replace(o,b'        // tau2'))" || exit 1;;
    t3) git checkout -q 624526f86 -- PriceOfBread.Tests/MilitaryTests.cs PriceOfBread.Tests/WarExitFromCapacityTests.cs PriceOfBread.Tests/NationalConsciousnessRemovedTests.cs || exit 1;;
  esac
  rm -rf D:/PoB_work/c197rc_work/tau_trx_$m
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --filter "$F" --logger "trx;LogFileName=t.trx" --results-directory D:/PoB_work/c197rc_work/tau_trx_$m > D:/PoB_work/c197rc_work/tau_log_$m.txt 2>&1
  python -I -X utf8 -c "
import sys,re
t=open(sys.argv[1],encoding='utf-8').read()
r=re.findall(r'<UnitTestResult [^>]*testName=\"([^\"]+)\"[^>]*outcome=\"(\w+)\"',t)
bad=sorted(n.split('.')[-2]+'.'+n.split('.')[-1] if '(' not in n else n.split('.')[-2]+'.'+n.split('.',)[-1] for n,o in r if o!='Passed')
print('%s\t合計 %d\t赤 %d\t%s'%(sys.argv[2],len(r),len(bad),' ; '.join(bad)))" D:/PoB_work/c197rc_work/tau_trx_$m/t.trx $m >> $O
done
git checkout -q -- . ; git checkout -q c394b9d29 -- .
