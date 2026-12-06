#!/usr/bin/env bash
# (1670) c199sr 突然変異：bash mut_sr.sh <使い捨ての木> <出力フォルダ>（木は c199sr の HEAD を detach で checkout した物）
# μ1 参加に闘争度の max を戻す／μ2 名簿の名を SimCore へ書き戻す／μ2b 名簿の行を抜いた木で書き戻す（赤にならない＝抜くだけでは見えない）／μ3 思想の mil を闘争度へ戻す／μ4 UnrestOf を 0.62−満足度へ戻す
T=$1; O=$2; mkdir -p "$O"
F="FullyQualifiedName~SatReadersToDiscontentTests|FullyQualifiedName~DiscontentReaderTests|FullyQualifiedName~FactionFloorRegionTests|FullyQualifiedName~RetiredNameRosterTests|FullyQualifiedName~DiscontentSplitTests"
mut() { python -I -X utf8 - "$@" <<'PY'
import sys
name=sys.argv[1]; T=sys.argv[2]
def sub(rel,old,new):
    p=T+'/'+rel; b=open(p,'rb').read(); o=old.encode(); assert b.count(o)==1,(rel,old[:40],b.count(o)); open(p,'wb').write(b.replace(o,new.encode()))
if name in('M1',): sub('PriceOfBread.SimCore/FactionSnapshot.cs','return DiscontentOf(w, p, coord, lawGap);','return Math.Max(DiscontentOf(w, p, coord, lawGap), p.Militancy);')
if name in('M2','M2b'): sub('PriceOfBread.SimCore/Politics.cs','    internal static double EffectiveVoice(','    internal static double DiscontentRaw(World w, Coefficients c, Pop p, double distance) => 0;\r\n\r\n    internal static double EffectiveVoice(')
if name=='M2b':
    p=T+'/PriceOfBread.Tests/RetiredNameRosterTests.cs'; L=open(p,'rb').read().split(b'\n'); L=[l for l in L if b'"DeletedSr1670"' not in l]; open(p,'wb').write(b'\n'.join(L))
if name=='M3': sub('PriceOfBread.SimCore/Ideology.cs','mil = disc;   // 思想は D だけ','mil = p.Militancy;   //')
if name=='M4': sub('PriceOfBread.SimCore/SelfPlay.cs','        => Politics.AvgMassDiscontent(w);','        => Math.Max(0, UnrestSatisfactionThreshold - sat);')
PY
}
for M in M1 M2 M2b M3 M4; do
  (cd "$T" && git checkout -q -- . )
  mut $M "$T" || { echo "$M 適用失敗" >> "$O/summary.txt"; continue; }
  (cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$T/../c199sr_mutart" --filter "$F" > "$O/$M.log" 2>&1)
  echo "$M $(grep -E '失敗!|成功!' "$O/$M.log" | tail -1 | cut -c1-120)" >> "$O/summary.txt"
done
(cd "$T" && git checkout -q -- . )
echo done > "$O/mut.done"
