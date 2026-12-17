# (1976) c283mg 突然変異の置き換え（バイトで読み書き・元の字が 1 か所だけあることを確かめる）。使い方：python -I -X utf8 mutate_apply.py <MultiNationSim.cs> <m1|m1b|m2|m3>
import sys
M = {
    # m1 人数に率を掛けない（旧の heads＝予約÷perHead）
    'm1': [('double heads = System.Math.Min(paidBudget / perHead,', 'double heads = System.Math.Min(dst.RecruitBudget / perHead,')],
    # m1b 支度金に率を掛ける（旧の ×FiscalFundingRatio を戻す）
    'm1b': [('double cost = System.Math.Min(perHead * moved, dst.RecruitBudget);', 'double cost = System.Math.Min(perHead * moved, dst.RecruitBudget) * dst.FiscalFundingRatio.Value;')],
    # m2 0 戻しを助走の門の内側へ戻す（招聘の段の直後・門の外の呼びを消す）
    'm2': [('            ClearRecruitReservations();   // (1976)', '            //m2 '),
           ('RecruitSpecialists(); ProbeDiff("技師の招聘");', 'RecruitSpecialists(); ClearRecruitReservations(); ProbeDiff("技師の招聘");')],
    # m3 移しを計画の順で（順の関数を恒等に＝実行時の層を読む）
    'm3': [('        if (!relay) { for (int e = 0; e < ne; e++) order[e] = e; return order; }', '        if (true) { for (int e = 0; e < ne; e++) order[e] = e; return order; }')],
}
p, m = sys.argv[1], sys.argv[2]
b = open(p, 'rb').read()
for old, new in M[m]:
    o = old.encode('utf-8')
    if b.count(o) != 1:
        print(f'{m}: 一致 {b.count(o)} 件：{old[:50]}'); sys.exit(1)
    b = b.replace(o, new.encode('utf-8'))
open(p, 'wb').write(b)
print(f'{m}: 入れた')
