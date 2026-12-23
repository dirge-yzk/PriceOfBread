"""(2217) 記録だけ：1790〜1850 年の教育の値段÷聖職者の費用（1.0×物価の水準＋紙 0.05×紙の値段）。門 W1 の判定には使わない（予言 3-2 の b）。
python -I -X utf8 edu_price.py <基準の生> <腕の生> <種の起点>
物価の水準＝医療の行の自分の費用÷0.3（医療は作り方が 1 つ・基準で 教育の行の自分の費用÷0.4 とちょうど一致する事を確かめた。腕の教育の行は 2 つの作り方の重みが混ざるので使わない）。"""
import sys
N = ['イギリス', 'フランス', 'オーストリア', 'プロイセン', 'ロシア', 'オスマン', '日本', '清']; Y = [1790, 1800, 1820, 1850]
def load(d, s0):
    R = {}
    for s in range(s0, s0 + 10):
        with open(f'{d}/pcost_s{s}.tsv', encoding='utf-8-sig') as f:
            h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(k) for k in ('priceDemW', 'selfPartCapW')]
            for l in f:
                v = l.rstrip('\r\n').split('\t')
                if v[1] in N and v[0].isdigit() and int(v[0]) in Y and v[2] in ('教育', '紙', '医療'):
                    R[s, v[1], int(v[0]), v[2]] = [float(v[i]) for i in ix]
    return R
B, A, S0 = sys.argv[1], sys.argv[2], int(sys.argv[3]); b, a = load(B, S0), load(A, S0)
bad = max(abs(b[k][1] / 0.4 / (b[k[:3] + ('医療',)][1] / 0.3) - 1) for k in b if k[3] == '教育' and b[k][1] > 0); print(f'基準の水準の突き合わせ（教育÷0.4 対 医療÷0.3）の最大の差 {bad:.2e}')
for n in N:
    o = []
    for y in Y:
        r = {}
        for t, d in (('基準', b), ('腕', a)):
            L = [d[s, n, y, '教育'][0] / (d[s, n, y, '医療'][1] / 0.3 + 0.05 * d[s, n, y, '紙'][0]) for s in range(S0, S0 + 10) if (s, n, y, '教育') in d and (s, n, y, '紙') in d]
            r[t] = f'{sum(L)/len(L):.3f}（{min(L):.2f}〜{max(L):.2f}）' if L else '-'
        o.append(f"{y} 基準 {r['基準']} 腕 {r['腕']}")
    print(n, '｜'.join(o))
