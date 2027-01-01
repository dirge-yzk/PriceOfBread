# (2451) c393sel の記録の足し（反証役 2 人の〈中〉〈低〉の求め・記録だけ・門ではない）：2 か月分を超えた行の荷と増えた荷を、切られた行の荷と国をまたぐ荷に対する割合で・主食だけの閉じ方の漏れ。読むだけ。
#   python -I -X utf8 sel_extra.py <生 M>,<生 S11>
import collections as C, csv, glob, re, sys
def rd(ds):
    for d in ds.split(','):
        for p in sorted(glob.glob(f'{d}/paydown_s*.tsv')):
            s = int(re.search(r'_s(\d+)\.tsv$', p)[1])
            for r in csv.DictReader(open(p, encoding='utf-8-sig'), delimiter='\t'): yield s, r
for nm, ok in (('種 1〜10', lambda s: s <= 10), ('種 11〜20', lambda s: s > 10), ('20 種', lambda s: True)):
    S = C.defaultdict(C.Counter)
    for s, r in rd(sys.argv[1]):
        if ok(s):
            for k, v in r.items():
                if k not in ('year', 'group', 'hist') and v: S[r['group']][k] += float(v)
    A = sum(S.values(), C.Counter()); cr = A['crossRefQty']
    if not cr: continue
    print(f'{nm}：切られた行の荷 {A["oldRefQty"]:.4g}→{A["newRefQty"]:.4g}（増えた荷÷国をまたぐ荷 {(A["newRefQty"] - A["oldRefQty"]) / cr:.2%}）・2 か月分を超えた行の荷÷切られた行の荷 {A["overTwoNewRefQty"] / A["newRefQty"]:.3f}・÷国をまたぐ荷 {A["overTwoNewRefQty"] / cr:.2%}（切られた行には国内の荷も入る＝目安）')
    for g in ('one_staple', 'many_staple'):
        x = S[g]
        print(f'  {g}：買えずに閉じた行 {x["shutRows"]:.0f}・うち払いの安い売り手が残った行 {x["shutCheaperRows"] / max(1, x["shutRows"]):.2f}・見直せば買えた量÷その組の荷 {x["shutCheaperRefQty"] / max(1e-300, x["newRefQty"]):.2%}・2 か月分を超えた行の荷÷荷 {x["overTwoNewRefQty"] / max(1e-300, x["newRefQty"]):.2f}')
