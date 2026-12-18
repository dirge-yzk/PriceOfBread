#!/bin/bash
# (2055) c301rd 突然変異 μ1〜μ3：使い捨ての木 $1 で順に壊して該当の試験を回す。出力は $2 のファイルへ。
# 使い方：bash mutate.sh <木> <出力フォルダ>   （木は実装の後の形で、1 つ壊すたびに git checkout で戻す）
T=$1; O=$2; cd "$T" || exit 1
run(){ dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c301rd_mutart --filter "$1" > "$O/$2.log" 2>&1; grep -E "失敗!|成功!" "$O/$2.log" | tail -1 > "$O/$2.res"; git checkout -q -- . ; }
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/MultiNationSim.cs';b=open(p,'rb').read().decode();a=') ?? false)) rr.Dominance = 1.0; }';assert b.count(a)==1;open(p,'wb').write(b.replace(a,') ?? false)) { } }').encode())
PY
run "FullyQualifiedName~ReturnedDominanceFullTests" mu1
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/Coefficients.p08_audit_soldiers.cs';b=open(p,'rb').read().decode();a='    public double ForeignRuleFromTreaty'
assert b.count(a)==1;open(p,'wb').write(b.replace(a,'    public double ReturnedDominanceFull = 1.0;\n'+a).encode())
PY
run "FullyQualifiedName~RetiredNameRosterTests" mu2
python -I -X utf8 - <<'PY'
p='scripts/instruments/flags/flag_life.tsv';b=open(p,'rb').read().decode();L=b.split('\n');i=[k for k,l in enumerate(L) if l.startswith('InvadeSparesAlly\t')][0]
L.insert(i,'ReturnedDominanceFull\t1\t旗\t204\t206\t(1689) c204sl\t\t\t復活');open(p,'wb').write('\n'.join(L).encode())
PY
run "FullyQualifiedName~FlagLifeTableTests" mu3
echo end > "$O/mu.done"
