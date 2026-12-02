"""(1545) c173un 紙の台本（読むだけ・エンジンの関数を呼ばない・規則の名と旧の資格の国は下の手の表）。
  使い方: python un_read.py <基線の生> <腕の生> <種の起点> <種の終わり> [名札]
  数える物（種ごとと和）：
    F  ＝formation2_s の行の数・FX＝そのうち規則が旧の 3 名（V1）の外の行・規則の種類の数
    U  ＝統一の宣戦＝unifwar_s の engineCode=0 の行のうち、同じ四半期・同じ攻め手と標的の wars_s の declare（内戦でない）がある組（重複は 1 回）
    UX ＝U のうち攻め手が旧の 3 規則の資格の国（OLD＝3 規則の BaseNames の手の写し）の外
    W  ＝wars_s の内戦でない戦争の行の数（史実の桁の線 Hw＝腕÷基線）
  狙い（機構が働いたか・事前登録の数）：腕の FX の和 >0 かつ UX の和 >=1。基線（旗 1 の何もしない形）では FX=0・UX=0 になる＝門は旗 1 で落ちる。
  史実の桁の線：Hw＝腕の W÷基線の W >=10 で赤（内戦でない戦争の数）。統一の宣戦 U の腕÷基線は記録（基線の U が種ごとに 91〜191 組＝組で数えるので史実の件数と桁が合わない）。"""
import sys, csv, collections
V1 = {'北ドイツ連邦', 'ドイツ', 'イタリア'}
OLD = {'プロイセン', 'バイエルン', 'ザクセン', 'ハノーファー', 'ヴュルテンベルク', 'ライン諸邦',
       'サルデーニャ＝ピエモンテ', '両シチリア', '教皇領', 'トスカーナ', 'ヴェネツィア', 'ジェノヴァ'}

def rd(path):
    try:
        return list(csv.DictReader(open(path, encoding='utf-8'), delimiter='\t'))
    except FileNotFoundError:
        return None

def seed(raw, s):
    f = rd(f'{raw}/formation2_s{s}.tsv'); u = rd(f'{raw}/unifwar_s{s}.tsv'); w = rd(f'{raw}/wars_s{s}.tsv')
    if f is None or u is None or w is None: return None
    F = len(f); FX = sum(1 for r in f if r['rule'] not in V1); rules = collections.Counter(r['rule'] for r in f if r['rule'] not in V1)
    dec = set((r['sideA'], r['sideB'], int(r['q'])) for r in w if r['entryCode'] == 'declare' and r['civilWarFlag'] == '0')
    W = sum(1 for r in w if r['civilWarFlag'] == '0')
    seen = set(); U = UX = 0; att = collections.Counter()
    for r in u:
        if r['engineCode'] != '0': continue
        k = (r['attacker'], r['target'], int(r['q']))
        if k not in dec or k in seen: continue
        seen.add(k); U += 1
        if r['attacker'] not in OLD: UX += 1; att[r['attacker']] += 1
    return dict(F=F, FX=FX, U=U, UX=UX, W=W, rules=rules, att=att)

def main():
    b, a, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); lab = sys.argv[5] if len(sys.argv) > 5 else ''
    T = {'b': collections.Counter(), 'a': collections.Counter()}; R = collections.Counter(); ATT = collections.Counter(); umax = 0; n = 0
    for s in range(s0, s1 + 1):
        x, y = seed(b, s), seed(a, s)
        if x is None or y is None: print(f'{lab} 種 {s}: 生が欠ける（基線 {x is not None}・腕 {y is not None}）'); continue
        n += 1
        for k in ('F', 'FX', 'U', 'UX', 'W'): T['b'][k] += x[k]; T['a'][k] += y[k]
        R.update(y['rules']); ATT.update(y['att']); umax = max(umax, y['U'])
        print(f"{lab} 種 {s}: 基線 F {x['F']}・FX {x['FX']}・U {x['U']}・UX {x['UX']}・W {x['W']}｜腕 F {y['F']}・FX {y['FX']}・U {y['U']}・UX {y['UX']}・W {y['W']}")
    tb, ta = T['b'], T['a']
    print(f'{lab} 和（{n} 種）: 基線 {dict(tb)}｜腕 {dict(ta)}')
    print(f'{lab} 腕の V1 の外の規則（formation2_s の行）: {R.most_common(12)}')
    print(f'{lab} 腕の UX の攻め手: {ATT.most_common(12)}')
    aim = ta['FX'] > 0 and ta['UX'] >= 1
    hw = ta['W'] / tb['W'] if tb['W'] > 0 else float('nan')
    print(f'{lab} 狙い（FX>0 かつ UX>=1）: {"届いた" if aim else "届かない"}｜基線どうしの同じ判定（旗 1 の何もしない形）: {"届いた" if (tb["FX"] > 0 and tb["UX"] >= 1) else "届かない"}')
    ur = ta['U'] / tb['U'] if tb['U'] > 0 else float('nan')
    print(f'{lab} 史実の桁: Hw {hw:.3f}（線 10）→ {"赤" if hw >= 10 else "緑"}｜記録: U の腕÷基線 {ur:.3f}・腕の U の種ごとの最大 {umax}')

if __name__ == '__main__':
    main()
