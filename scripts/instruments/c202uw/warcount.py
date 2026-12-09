# (1681) 線 c202uw の紙の台本：戦争の 4 つの数（上書き 10）と統一の宣戦の数を、基線の生と腕の生に同じ定義で掛けて並べる（どれも記録・採否の門にしない）。
# 呼び方：python -X utf8 -I warcount.py <基線の生> <腕の生 または -> <種の起点 1|11> [種の数=10]
#   合流の読み手（read_m1680.sh の写し）の末の行：python -X utf8 -I $S/c202uw/warcount.py "$BASE" "$INS" $SB > "$OUT/warcount.txt"
# 読む表：wars_s（終わった戦争と続いている戦争・入口の札 entryCode）・wexit_s（戦争×月の出口の判定の直前の行）・cpeace_s（崩壊の講和の群）・unifwar_s（統一の宣戦の可否の評価）。
# 数の定義（エンジンの関数を読まない・表の列だけ）：
#   W1 戦争の行＝wars_s の行（内戦の行を含む）の和と 1 世界あたり（m1680 の M は 14,979＝1,498／世界）。
#   W2 開戦の札＝wars_s の entryCode の main（緊張の道）と declare（統一の宣戦とプレイヤーの宣戦）の行の数。
#   W3 伊と独の小国どうしの行＝sideA と sideB がどちらも MINOR の 9 邦の名（m1680 の M は 3,633）。
#   W4a 再戦（定義 A＝paper_ce の rewar と同じ）＝崩壊の講和（cpeace_s の行）の後 12 か月以内に負け手が片側にいる戦争が始まった講和の数・負け手が A の側の数。
#   W4b 再戦（定義 B＝R17 の型）＝崩壊の講和で終わった戦争（wexit_s の最後の行に崩壊の旗・表の最後の月より前に終わった）の同じ組（向きを問わない）で
#        12 か月以内に始まった戦争の数・そのうち崩壊した側が A（攻め手）の数。
#   U  統一の宣戦の評価（unifwar_s）＝engineCode ごとの数・engineCode 0（宣戦した評価）の数・outCode の数（列があれば）・
#      攻め手の Military が標的より小さい割合（engineCode 0 の行・newCode 0〔今の門を通る評価〕の行。列 milA・milT が無い生は〈列なし〉）。
import sys, os, collections

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'c199ce'))
import paper_ce   # noqa: E402  rewar（定義 A）と wexit_wars（戦争の同定）を同じ版で使う

MINOR = {'ジェノヴァ', 'ライン諸邦', '教皇領', 'トスカーナ', 'ヴェネツィア', 'バイエルン', 'ザクセン', 'ハノーファー', 'ヴュルテンベルク'}

NOT_IN_ROSTER = ('cpeace_s', 'warentry_s')   # (1733) 名簿（measurements/m1717_20261208/s11_tables.txt）に無い表＝S11 の a11 では全ての種に無いのが正しい

def die(msg):
    sys.stderr.write('warcount.py: ' + msg + '\n'); sys.exit(3)

def read_tsv(p):
    # (1720) 出来事の時だけ書く表は戦争 0 の種に無い＝無い表は 0 行として読む（見出しは同じ名の表を持つ別の種から取る）。
    # (1733) 0 行と読むのは、同じ種の nation_s か clock_s がある時だけ。名簿にある表が全ての種に無い時と、種の生が丸ごと無い時は落とす（rc≠0）。
    if not os.path.exists(p):
        import glob, re
        d, fn = os.path.split(p); m = re.match(r'(.+_s)(\d+)\.tsv$', fn)
        if not m: die(f'表が無い: {p}')
        if not any(os.path.exists(os.path.join(d, f'{t}{m.group(2)}.tsv')) for t in ('nation_s', 'clock_s')):
            die(f'種 {m.group(2)} の生が無い（nation_s も clock_s も無い）: {d}')
        for q in sorted(glob.glob(os.path.join(d, re.sub(r's\d+\.tsv$', 's*.tsv', fn)))):
            with open(q, 'rb') as f:
                return f.read().decode('utf-8').splitlines()[0].split('\t'), []
        if m.group(1) in NOT_IN_ROSTER: return [], []
        die(f'名簿にある表 {m.group(1)} が全ての種に無い: {d}')
    with open(p, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t')
    return h, [l.split('\t') for l in lines[1:] if l]

paper_ce.read_tsv = read_tsv   # (1720) paper_ce.rewar・wexit_wars の表の読みも同じ寛容な読みにする（paper_ce.py は触らない）

def rewar_b(d, sd):
    h, rows = read_tsv(os.path.join(d, f'wexit_s{sd}.tsv'))
    ix = {n: i for i, n in enumerate(h)}
    wars = []; last = {}
    maxm = max(int(r[ix['month']]) for r in rows) if rows else 0
    for r in rows:   # 戦争の同定は paper_ce.wexit_wars と同じ（月が飛ぶか累計の押しが減ったら別の戦争）
        m = int(r[ix['month']]); key = (r[ix['powerIdA']], r[ix['powerIdB']])
        w = last.get(key); cum = float(r[ix['cumPushA']]) + float(r[ix['cumPushB']])
        if w is None or w['m1'] != m - 1 or cum < w['cum']:
            w = {'key': key, 'm0': m, 'civil': r[ix['civilFlag']] == '1'}; wars.append(w); last[key] = w
        w['m1'] = m; w['cum'] = cum
        w['colA'] = r[ix['oldCollapseAFlag']] == '1'; w['colB'] = r[ix['oldCollapseBFlag']] == '1'
    starts = collections.defaultdict(list)
    for w in wars:
        if not w['civil']: starts[frozenset(w['key'])].append(w)
    ended = rew = lose_att = 0
    for w in wars:
        if w['civil'] or not (w['colA'] or w['colB']) or w['m1'] >= maxm: continue
        ended += 1
        loser = w['key'][0] if w['colA'] else w['key'][1]
        nxt = [s for s in starts[frozenset(w['key'])] if w['m1'] < s['m0'] <= w['m1'] + 12]
        if nxt:
            rew += 1
            if nxt[0]['key'][0] == loser: lose_att += 1
    return ended, rew, lose_att

def side(d, seeds):
    if not d or d == '-' or not os.path.isdir(d): die(f'生のフォルダが無い: {d}')   # (1733) 旧は None（〈生が無い〉と書いて rc=0）
    S = collections.Counter(); ent = collections.Counter(); uc = collections.Counter(); oc = collections.Counter()
    ucols = None; small_e = n_e = small_n = n_n = 0
    for sd in seeds:
        h, rows = read_tsv(os.path.join(d, f'wars_s{sd}.tsv')); ix = {n: i for i, n in enumerate(h)}
        for r in rows:
            S['wars'] += 1
            if r[ix['civilWarFlag']] == '1': S['civil'] += 1
            ent[r[ix['entryCode']]] += 1
            if r[ix['sideA']] in MINOR and r[ix['sideB']] in MINOR: S['minor'] += 1
        e, rw, la = rewar_b(d, sd); S['bEnded'] += e; S['bRewar'] += rw; S['bLoserAtt'] += la
        p = os.path.join(d, f'unifwar_s{sd}.tsv')
        if True:   # (1733) 無い時は read_tsv が同じ種の生を確かめて 0 行にする（旧は無ければ読み飛ばした）
            h, rows = read_tsv(p); ix = {n: i for i, n in enumerate(h)}
            if os.path.exists(p): ucols = 'milA' in ix
            for r in rows:
                uc[r[ix['engineCode']]] += 1
                if ucols:
                    oc[r[ix['outCode']]] += 1
                    small = float(r[ix['milA']]) < float(r[ix['milT']])
                    if r[ix['engineCode']] == '0': n_e += 1; small_e += small
                    if r[ix['newCode']] == '0': n_n += 1; small_n += small
    A = paper_ce.rewar(d, seeds) if any(os.path.exists(os.path.join(d, f'cpeace_s{sd}.tsv')) for sd in seeds) else None   # S11 の 107 表は cpeace_s を書かない
    return dict(S=S, ent=ent, uc=uc, oc=oc, ucols=ucols, small=(small_e, n_e, small_n, n_n), A=A, n=len(seeds))

def fmt(name, X):
    if X is None: return [f'[{name}] 生が無い']
    S, n = X['S'], X['n']; out = [f'[{name}] 種 {n} 本']
    out.append(f'  W1 戦争の行 {S["wars"]}（1 世界あたり {S["wars"] / n:.1f}）・内戦の行 {S["civil"]}・国家間 {S["wars"] - S["civil"]}')
    out.append(f'  W2 開戦の札 main {X["ent"]["main"]}・declare {X["ent"]["declare"]}・全ての札 {dict(sorted(X["ent"].items()))}')
    out.append(f'  W3 伊と独の小国どうしの行 {S["minor"]}（全体の {S["minor"] / max(1, S["wars"]):.4f}）')
    A = X['A'] or dict(peace=0, rewar=0, rewar_a=0)
    if X['A'] is None: out.append('  W4a 再戦（定義 A）cpeace_s が無い（S11 の 107 表の外）')
    if X['A'] is not None: out.append(f'  W4a 再戦（定義 A）崩壊の講和 {A["peace"]}・12 か月以内に負け手が片側の戦争 {A["rewar"]}（{A["rewar"] / max(1, A["peace"]):.4f}）・負け手が A {A["rewar_a"]}')
    out.append(f'  W4b 再戦（定義 B）崩壊で終わった戦争 {S["bEnded"]}・同じ組で 12 か月以内 {S["bRewar"]}（{S["bRewar"] / max(1, S["bEnded"]):.4f}）・崩壊した側が攻め手 {S["bLoserAtt"]}')
    out.append(f'  U 統一の宣戦の評価 engineCode {dict(sorted(X["uc"].items()))}・宣戦した評価（engineCode 0）{X["uc"]["0"]}')
    if X['ucols']:
        se, ne, sn, nn = X['small']
        out.append(f'  U outCode {dict(sorted(X["oc"].items()))}')
        out.append(f'  U 攻め手の Military＜標的：engineCode 0 の行（分母＝宣戦の数）{se}/{ne}（{se / max(1, ne):.4f}）・newCode 0（今の門を通る評価）の行（分母＝評価の数＝旗 1 では勝ち目の無い組が飛ばされて毎四半期に積もる＝宣戦の数の割合と比べない）{sn}/{nn}（{sn / max(1, nn):.4f}）')
    else:
        out.append('  U 攻め手の Military＜標的：列なし（milA・milT は (1681) の計器の列）')
    return out

def main():
    if len(sys.argv) < 4:
        sys.stderr.write('使い方: warcount.py <基線の生> <腕の生 または -> <種の起点> [種の数]\n'); return 2
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3]); n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    seeds = list(range(sb, sb + n))
    out = [f'# warcount base={base} arm={arm} seeds={sb}-{sb + n - 1}']
    out += fmt('基線', side(base, seeds))
    if arm != '-': out += fmt('腕', side(arm, seeds))
    sys.stdout.buffer.write(('\n'.join(out) + '\n').encode('utf-8'))
    return 0

if __name__ == '__main__':
    sys.exit(main())
