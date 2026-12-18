# (2040) c297u6 突然変異の置き換え（バイトで読み書き・元が 1 箇所でなければ止める）
# 使い方: python -I -X utf8 mut_repl.py <木> <M0|MB|MS|MS2|D0|D1>
#  MB＝月初の RemainingBudget を貯蓄から取らず 0 にする（EconomyStep.cs:722＝貯蓄→買いの入口を切る）
#  MS＝精算 SettleMonth で稼ぎを貯蓄へ足さない（Model.cs:226＝払いだけ引く＝稼ぎ→貯蓄の道を切る）
#  MS2＝精算で貯蓄を一切動かさない（稼ぎも払いも足さない＝貨幣保存を壊さない形）
#  D0＝試験の末尾に充足 5 値のビット列を書く記録の 1 行だけを足す（対照）
#  D1＝D0 に加えて U5 の b の LastEarnedPerMonth の書き込み（:176）を消す＝死んだ書き込みかを充足のビットで比べる
import sys
t, m = sys.argv[1], sys.argv[2]
T = 'PriceOfBread.Tests/OpportunityUnempOnceTests.cs'
E = 'PriceOfBread.SimCore/EconomyStep.cs'
M = 'PriceOfBread.SimCore/Model.cs'
dbg_a = '        Assert.Equal(laborA, laborC);   // 対照'.encode('utf-8')
dbg_b = ('        System.IO.File.AppendAllText(System.Environment.GetEnvironmentVariable("U6_OUT") ?? "NUL", string.Join(",", new[] { laborA, laborB, laborC, othA, othB }.Select(x => System.BitConverter.DoubleToInt64Bits(x).ToString())) + "\\n");\n').encode('utf-8') + dbg_a
dead = '            lp.LastEarnedPerMonth = new MoneyPerMonth(0.1 * old);\n'.encode('utf-8')
jobs = {
    'M0': [],
    'MB': [(E, 'p.RemainingBudget = p.Savings.Value; p.NeedMet = 0;'.encode('utf-8'), 'p.RemainingBudget = 0; p.NeedMet = 0;'.encode('utf-8'))],
    'MS': [(M, '_savings += Calendar.OneMonthOf(EarnedPerMonth - PaidPerMonth);\n        if (Instruments.On)'.encode('utf-8'), '_savings += Calendar.OneMonthOf(new MoneyPerMonth(0) - PaidPerMonth);\n        if (Instruments.On)'.encode('utf-8'))],
    'MS2': [(M, '_savings += Calendar.OneMonthOf(EarnedPerMonth - PaidPerMonth);\n        if (Instruments.On)'.encode('utf-8'), '_savings += Calendar.OneMonthOf(new MoneyPerMonth(0));\n        if (Instruments.On)'.encode('utf-8'))],
    'D0': [(T, dbg_a, dbg_b)],
    'D1': [(T, dbg_a, dbg_b), (T, dead, b'')],
}
for rel, a, b in jobs[m]:
    p = t + '/' + rel
    d = open(p, 'rb').read()
    if d.count(a) != 1:
        sys.exit(f'置き換えの元が 1 箇所でない：{rel} {d.count(a)}')
    open(p, 'wb').write(d.replace(a, b))
print(f'{m} を入れた')
