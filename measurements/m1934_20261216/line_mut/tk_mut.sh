set -u
cd D:/PoB_work/wt_c272tk
F=PriceOfBread.SimCore/Military.cs
run() { dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c272tk_art --filter "FullyQualifiedName~ConscriptTargetByEnvelopeTests" 2>&1 | grep -E "^\s+(失敗|X) |成功!|失敗!" | cut -c1-160; }
echo "== μ3 器から借入の段を外す（EnvelopeAt の borrow の行を消す）"
python -I -X utf8 -c "
p='$F';b=open(p,'rb').read().decode('utf-8')
o='if (war > 0 && Fiscal.BorrowGateOpen(w, c)) e += war * Fiscal.BorrowTicket(w.NominalGdpPerMonth.Value, c);'
assert b.count(o)==1;open(p,'wb').write(b.replace(o,'').encode('utf-8'))"
run
git checkout -- $F
echo "== μ4 皆兵の割合を落とす（戦時の割合 conscriptFrac を半分に）"
python -I -X utf8 -c "
p='$F';b=open(p,'rb').read().decode('utf-8')
o='double conscriptFrac = c.ConscriptionFraction.Value;'
assert b.count(o)==1;open(p,'wb').write(b.replace(o,'double conscriptFrac = 0.5 * c.ConscriptionFraction.Value;').encode('utf-8'))"
run
git checkout -- $F
echo "== 戻し確認"; git status --short | head -3
