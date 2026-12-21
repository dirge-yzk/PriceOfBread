#!/usr/bin/env bash
# (2050) c300cd 突然変異 μ1〜μ3（使い捨ての木 $1 で 1 本ずつ戻して回す）  使い方：mutate.sh <木> <出力フォルダ>
T="$1"; O="$2"; cd "$T" || exit 1
F='--artifacts-path D:/PoB_work/c300cd_mutart'
run(){ git checkout -q -- . ; "$@"; dotnet test PriceOfBread.Tests -c Release $F --filter "$FILT" > "$O/$NAME.log" 2>&1; grep -E "失敗|成功" "$O/$NAME.log" | tail -1 > "$O/$NAME.res"; git checkout -q -- . ; }
NAME=mu1; FILT="FullyQualifiedName~OpeningColonyDominanceTests"
run python -I -X utf8 -c "
p='PriceOfBread.SimCore/MultiNationSim.cs';b=open(p,'rb').read().decode();n=b.replace('                reg.Dominance = 1.0;\n','');assert n!=b;open(p,'wb').write(n.encode())"
NAME=mu2; FILT="FullyQualifiedName~RetiredNameRosterTests"
run python -I -X utf8 -c "
p='PriceOfBread.SimCore/Coefficients.p08_audit_soldiers.cs';b=open(p,'rb').read().decode();n=b.replace('    public double ReturnedDominanceFull','    public double OpeningColonyDominanceFull = 1.0;\n    public double ReturnedDominanceFull',1);assert n!=b;open(p,'wb').write(n.encode())"
NAME=mu3; FILT="FullyQualifiedName~FlagLifeTableTests"
run python -I -X utf8 -c "
p='scripts/instruments/flags/flag_life.tsv';b=open(p,'rb').read().decode();L=b.split('\n');r=[l for l in L if l.startswith('ReturnedDominanceFull\t')][0];n=b.replace(r+'\n',r+'\n'+r.replace('ReturnedDominanceFull','OpeningColonyDominanceFull',1)+'\n',1);assert n!=b;open(p,'wb').write(n.encode())"
echo ALLDONE > "$O/mark"
