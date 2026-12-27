# (2345) c368rc 税の鎖の試験の突然変異（使い捨ての木だけに書く・コミットは台本だけ）。使い方：python -I -X utf8 mut_rc.py <木の根> M1|M2|M3|M4
#   M1 環 1：人頭税 0.6 は国庫の台帳の税の行に載るが、同じ締めの中で払った層へ全額が戻る（歳入からも引き、税の請求の見込みにも数えない）。
#   M2 環 3：不満度の目標の生活の落差の項を 0 にする。   M3：人頭税 0.6 を使用人からだけ取らない（縛られた層だけ鎖が切れる）。
#   M4〔M1 の結果を見た後の足し〕：M1 は請求が貯蓄を超える層で払いの率が下がり、ほかの税まで軽くなる残りを持つ。M4 は人頭税を請求に入れず、国庫の台帳の税の行と出の行へ同じ額を書くだけ。
#   M1・M3・M4 は人頭税が法の最上段 0.5 を超える時だけ働く＝助走の盤は元の木と同じ。
import sys
root, m = sys.argv[1], sys.argv[2]
F, P = root + '/PriceOfBread.SimCore/Fiscal.cs', root + '/PriceOfBread.SimCore/Politics.cs'
def rep(path, pairs):
    b = open(path, 'rb').read().decode('utf-8')
    for o, n in pairs:
        assert b.count(o) == 1, (path, b.count(o), o)
        b = b.replace(o, n)
    open(path, 'wb').write(b.encode('utf-8'))
if m == 'M1':
    rep(F, [('            if (tax > 0) { taxPayers.Add(p); taxClaim.Add(tax); }', '            if (tax > 0) { taxPayers.Add(p); taxClaim.Add(tax); mutBack.Add(w.PollTax > 0.5 ? kPoll * ruleMul[pi] * rp : 0); }'),
            ('        var tithePayers = new List<Pop>();', '        var mutBack = new List<double>(); var tithePayers = new List<Pop>();'),
            ('revenue, TreasuryCat.Tax, fromWeights: taxClaim);', 'revenue, TreasuryCat.Tax, fromWeights: taxClaim);\n        { double back = 0; foreach (var x in mutBack) back += x; if (back > 0) revenue -= World.Transfer((w, null), (w, taxPayers, mutBack), back, TreasuryCat.OtherOut); }'),
            ('w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax, scan.RuleMul[pi]', 'w.TaxRate.Value, w.ProgressiveTax, w.PollTax > 0.5 ? 0 : w.PollTax, w.LandTax, scan.RuleMul[pi]')])
elif m == 'M2':
    rep(P, [('double want = LivingWant(p);', 'double want = 0 * LivingWant(p);')])
elif m == 'M3':
    rep(F, [('if (pollRate > 1e-9 && p.IsCommoner)', 'if (pollRate > 1e-9 && p.IsCommoner && !(pollRate > 0.5 && p.ClassName == "使用人"))')])
elif m == 'M4':
    rep(F, [('w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax, ruleMul[pi]', 'w.TaxRate.Value, w.ProgressiveTax, w.PollTax > 0.5 ? 0 : w.PollTax, w.LandTax, ruleMul[pi]'),
            ('w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax, scan.RuleMul[pi]', 'w.TaxRate.Value, w.ProgressiveTax, w.PollTax > 0.5 ? 0 : w.PollTax, w.LandTax, scan.RuleMul[pi]'),
            ('revenue, TreasuryCat.Tax, fromWeights: taxClaim);', 'revenue, TreasuryCat.Tax, fromWeights: taxClaim);\n        if (w.PollTax > 0.5) { double x = 0; foreach (var p in pops) if (p.IsCommoner && !p.IsCriminal) x += p.Size; x *= PollTaxPerHead(w, c) * w.PollTax; w.TreasuryLedger[(int)TreasuryCat.Tax] += x; w.TreasuryLedger[(int)TreasuryCat.OtherOut] -= x; }')])
else: sys.exit('M1|M2|M3|M4')
print('ok', m)
