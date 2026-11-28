cd /d/PoB_work/c155lk2_work/mut
D=PriceOfBread.SimCore/Diplomacy.cs
for M in 1 2 3; do
  git checkout -q -- . 
  python - $M <<'PY'
import sys
m=sys.argv[1]
def rp(p,s,t):
    b=open(p,'rb').read(); S=s.encode(); assert b.count(S)==1,s; open(p,'wb').write(b.replace(S,t.encode()))
D='PriceOfBread.SimCore/Diplomacy.cs'
if m=='1':
    rp(D,'war.Score + c.WarPushSpeed.Close(pushShare), -CollapseScore','war.Score + c.WarPushSpeed.Close(pushShare) + 0.12 * (((war.Months * 2654435761L) % 1000) / 1000.0 * 2 - 1), -CollapseScore')
elif m=='2':
    rp(D,'double pushShare = aPush + bPush > 0','aPush += 0.5; double pushShare = aPush + bPush > 0')
else:
    rp('PriceOfBread.SimCore/Coefficients.p05_port_insurance.cs','WhitePeaceScore = 0.25;','WhitePeaceScore = 0.05;')
PY
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c155lk2_art_mut --filter "FullyQualifiedName~WarLuckZeroTests|FullyQualifiedName~CoefficientRelationTests|FullyQualifiedName~WarThemeTests" --logger "console;verbosity=normal" > /d/PoB_work/c155lk2_work/mtest_$M.txt 2>&1
done
git checkout -q -- .
echo done > /d/PoB_work/c155lk2_work/mut.done
