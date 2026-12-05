# (1463) c158fe 突然変異を 1 本当てる（バイトで読み書き）。mu0＝何もしない（対照）。
import sys
T, m = sys.argv[1], sys.argv[2]
def rep(path, old, new):
    p = T + '/' + path; b = open(p, 'rb').read(); o = old.encode(); assert b.count(o) == 1, (m, b.count(o)); open(p, 'wb').write(b.replace(o, new.encode()))
if m == 'mu1': rep('PriceOfBread.SimCore/CultureRealms.cs', '"ヴェネツィア", "パドヴァ"],', '"ヴェネツィア"],')
elif m == 'mu2': rep('PriceOfBread.SimCore/CultureRealms.cs', '("サルデーニャ＝ピエモンテ", 2)', '("サルデーニャ＝ピエモンテ", 3)')
elif m == 'mu3': rep('PriceOfBread.SimCore/Instruments/InstrumentsUnif.cs', 'if (!Formations.IdentityEligible(p, rule)) continue;',
                     'if (!((rule.BaseNames is not null && System.Array.IndexOf(rule.BaseNames, p.BaseName) >= 0) || (rule.CultureIs is not null && rule.CultureIs == p.Culture))) continue;')
elif m == 'mu4': rep('PriceOfBread.SimCore/Formations.cs', 'AnyOfSet: ["ロッテルダム", "ケルン"], AnyOfMin: 2,', 'AnyOfSet: ["ロッテルダム", "ハーグ", "ケルン"], AnyOfMin: 2,')
elif m != 'mu0': sys.exit(2)
