# (2015) c290u4 突然変異の置き換え（バイトで読み書き・元が 1 箇所でなければ止める）
# 使い方: python -I -X utf8 mut_repl.py <木> <M2|M4>
#  M2＝押しの項 max(床,1−D−κC) を外す（Territory.cs・(2008) c289mu の M2 と同じ置き換え）
#  M4＝稼ぎ→充足の道を切る（Pop.NeedFill を 1.0 に固定＝失業者の稼ぎを保って充足が落ちない形の代わり・Model.cs:93）
import sys
t, m = sys.argv[1], sys.argv[2]
ret = 'return r.ProductivityBonus * wagePull * land * Math.Max(OpportunityFactorFloor, pushPenalty) * Math.Max(OpportunityFactorFloor, housingFriction);'.encode('utf-8')
nf = 'public double NeedFill => NeedTotal > 1e-9 ? PoliticalQuantities.Clamp01(NeedMet / NeedTotal) : 1.0;'.encode('utf-8')
jobs = {
    'M0': (None, []),
    'M2': ('PriceOfBread.SimCore/Territory.cs', [(ret, 'return r.ProductivityBonus * wagePull * land * Math.Max(OpportunityFactorFloor, housingFriction);'.encode('utf-8'))]),
    'M4': ('PriceOfBread.SimCore/Model.cs', [(nf, 'public double NeedFill => 1.0;'.encode('utf-8'))]),
}
rel, pairs = jobs[m]
if rel:
    p = t + '/' + rel
    d = open(p, 'rb').read()
    for a, b in pairs:
        if d.count(a) != 1:
            sys.exit(f'置き換えの元が 1 箇所でない：{d.count(a)}')
        d = d.replace(a, b)
    open(p, 'wb').write(d)
print(f'{m} を入れた')
