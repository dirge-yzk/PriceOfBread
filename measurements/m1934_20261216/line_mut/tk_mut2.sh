set -u
cd D:/PoB_work/wt_c272tk
F=PriceOfBread.SimCore/Military.cs
python -I -X utf8 -c "
p='$F';b=open(p,'rb').read().decode('utf-8')
o='conscriptFrac = Math.Max(conscriptFrac, c.MobilizationConscriptFrac.Value);'
assert b.count(o)==1;open(p,'wb').write(b.replace(o,'conscriptFrac = conscriptFrac;').encode('utf-8'))"
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c272tk_art --filter "FullyQualifiedName~ConscriptTargetByEnvelopeTests" 2>&1 | grep -E "^\s+(失敗|X) |成功!|失敗!" | cut -c1-160
git checkout -- $F; git status --short | head -3
