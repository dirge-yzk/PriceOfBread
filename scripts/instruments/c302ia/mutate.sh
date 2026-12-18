#!/bin/bash
# (2058) c302ia 突然変異 μ1〜μ4：使い捨ての木 $1 で順に壊して該当の試験を回す。出力は $2 のフォルダへ。
# 使い方：bash mutate.sh <木> <出力フォルダ>   （木は実装の後の形で、1 つ壊すたびに git checkout で戻す）
T=$1; O=$2; cd "$T" || exit 1
run(){ dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c302ia_mutart --filter "$1" > "$O/$2.log" 2>&1; grep -E "失敗!|成功!" "$O/$2.log" | tail -1 > "$O/$2.res"; git checkout -q -- . ; }
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/World.cs';b=open(p,'rb').read().decode();a='if (Diplomacy.HasAlliance(SelfPower, target)) { reason = "同盟国"; return false; }'
assert b.count(a)==1;open(p,'wb').write(b.replace(a,'').encode())
PY
run "FullyQualifiedName~InvadeSparesAllyTests" mu1
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/Instruments/InstrumentsWar.cs';b=open(p,'rb').read().decode();a='if (!skipAlly && d.HasAlliance(self, t)) return 5;'
assert b.count(a)==1;open(p,'wb').write(b.replace(a,'').encode())
PY
run "FullyQualifiedName~InvadeSparesAllyTests|FullyQualifiedName~WarInstrumentTests" mu2
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/Coefficients.p05_port_insurance.cs';b=open(p,'rb').read().decode();a='    public double MaxDependents'
assert b.count(a)==1;open(p,'wb').write(b.replace(a,'    public double InvadeSparesAlly = 1;\n'+a).encode())
PY
run "FullyQualifiedName~RetiredNameRosterTests" mu3
python -I -X utf8 - <<'PY'
p='scripts/instruments/flags/flag_life.tsv';b=open(p,'rb').read().decode();L=b.split('\n');i=[k for k,l in enumerate(L) if l.startswith('InvadeSparesAlly\t')]
assert not i
L.insert(85,'InvadeSparesAlly\t1\t旗\t207\t209\t(1701) c207ca\t\t\t復活');open(p,'wb').write('\n'.join(L).encode())
PY
run "FullyQualifiedName~FlagLifeTableTests" mu4
echo end > "$O/mu.done"
