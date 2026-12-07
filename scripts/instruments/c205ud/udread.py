# (1693) c205ud 統一の宣戦（declare）の講和を件ごとに分ける紙の台本（読むだけ・エンジンの関数を呼ばない・表の列だけ）。
# 呼び方：python -X utf8 -I scripts/instruments/c205ud/udread.py <基線の生> <腕の生 または -> <種の起点 1|11> [種の数=10]
# 合流の読み手の末の行：python -X utf8 -I "$S/c205ud/udread.py" "$BASE" "$INS" $SB > "$OUT/udread.txt"
# 読む表：wars_s（開戦と参戦の並び・結末）・peaceva_s（講和の戦勝点と属国化の席・無い生では分けを飛ばす）・dep_s（宗主の時系列）・nation_s（本国の州の数・国の消え）。
# 群の作り方は D:/PoB_work/api_work/out_wd/wd_split.py の写し（参戦の行＝ally・suzerain・calltoarms はその前の開戦の行の群に入る）。
# 下の定数は Coefficients の今の既定を写した物（エンジンを読まない）。
import sys, os, collections

TERR_CESSION = 1.2   # TerritoryCessionScore
VASSALIZE = 1.4      # VassalizeWinScore
JOIN = ('ally', 'suzerain', 'calltoarms')


def rd(p):
    if not os.path.exists(p):
        return None, []
    with open(p, 'rb') as f:
        ls = f.read().decode('utf-8').splitlines()
    h = ls[0].split('\t')
    return {n: i for i, n in enumerate(h)}, [l.split('\t') for l in ls[1:] if l]


def num(s, d=float('nan')):
    try:
        return float(s)
    except ValueError:
        return d


def new_out():
    return {'seeds': 0, 'declare': 0, 'one': 0, 'rep': 0, 'one_rep': 0, 'suzjoin': 0, 'join': 0, 'gone': 0, 'gone_all': 0,
            'cls': collections.Counter(), 'one_targets': set(), 'abs': [], 'pairmax': (0, ''), 'xab': collections.Counter(),
            'after_resolve': 0, 'after_resolve_j': 0, 'pv': False, 'suz': collections.Counter(), 'pairs': collections.Counter(), 'res_pairs': 0, 'res_targets': set(), 'nat_gone': 0, 'nat_gone_nodecl': 0}


def seed(d, sd, out):
    ixw, wars = rd(os.path.join(d, f'wars_s{sd}.tsv'))
    ixp, pv = rd(os.path.join(d, f'peaceva_s{sd}.tsv'))
    ixd, dep = rd(os.path.join(d, f'dep_s{sd}.tsv'))
    ixn, nat = rd(os.path.join(d, f'nation_s{sd}.tsv'))
    out['pv'] = out['pv'] or ixp is not None
    home = {}; lastq = {}
    cols = [c for c in ('coreRegions', 'integratedRegions', 'nonCoreRegions') if ixn and c in ixn]
    for v in nat:
        q = int(v[ixn['quarter']]); n = v[ixn['nation']]
        home[(q, n)] = sum(num(v[ixn[c]] or '0', 0) for c in cols)
        lastq[n] = max(lastq.get(n, -1), q)
    maxq = max(lastq.values()) if lastq else -1
    ev = []
    for v in dep:
        k = v[ixd['kindCode']]
        if k in ('1', '3'):
            ev.append((int(v[ixd['month']]), k, v[ixd['suzerain']], v[ixd['dependent']]))
    ev.sort(key=lambda e: e[0])

    def suz_at(month, n):
        s = None
        for m, k, su, de in ev:
            if m > month: break
            if de != n: continue
            if k == '1': s = su
            elif k == '3' and s == su: s = None
        return s
    peaces = collections.defaultdict(list)
    for v in pv:
        if v[ixp['path']] != 'peace': continue
        peaces[(v[ixp['winner']], v[ixp['loser']])].append(v)
    groups = []
    for v in wars:
        e = v[ixw['entryCode']]
        if e in JOIN and groups:
            groups[-1]['joins'].append(e)
        else:
            groups.append({'w': v, 'joins': []})
    pair_n = collections.Counter(); seen = set(); resolved = set(); decl_gone = set()
    for g in groups:
        v = g['w']
        if v[ixw['entryCode']] != 'declare': continue
        a, b = v[ixw['sideA']], v[ixw['sideB']]
        q = int(v[ixw['q']]); mo = int(num(v[ixw['months']], 0)); vd = v[ixw['verdictCode']]
        hb = home.get((q, b), home.get((q - 1, b)))
        one = hb is not None and hb <= 1
        key = (a, b)
        rep = key in seen; seen.add(key); pair_n[key] += 1
        if key in resolved: out['after_resolve'] += 1; out['after_resolve_j'] += len(g['joins'])
        out['declare'] += 1
        out['suzjoin'] += g['joins'].count('suzerain')
        out['join'] += len(g['joins'])
        if rep: out['rep'] += 1
        # 国の消え：A 勝ちの declare の標的が、戦争の終わりの 1 四半期の後に nation_s から消えた（名の変わりも消えに数える＝上界）
        endq = (3 * q + mo) // 3
        if vd == '1' and lastq.get(b, -1) < min(maxq, endq + 1): out['gone_all'] += 1; decl_gone.add(b)
        if not one: continue
        out['one'] += 1
        out['one_targets'].add((sd, b))
        if rep: out['one_rep'] += 1
        if vd != '1':
            cls = 'f'
        elif ixp is None:
            cls = 'g'
        else:
            endm = 3 * q + mo
            cand = [p for p in peaces.get((a, b), []) if 3 * q - 1 <= int(p[ixp['monthAbs']]) <= endm + 4]
            if not cand:
                cls = 'g'
            else:
                p = min(cand, key=lambda p: abs(int(p[ixp['monthAbs']]) - endm))
                m = int(p[ixp['monthAbs']]); s = num(p[ixp['absScore']])
                ve = p[ixp['vEntered']] == '1'; va = p[ixp['vAcc']] == '1'; vm = p[ixp['vassalMade']] == '1'
                tp = p[ixp['treatyPortLike']] == '1'
                sz = suz_at(m, b)
                other = sz is not None and sz != a
                out['xab'][('他国の属国' if other else '属国でない', '<1.2' if s < TERR_CESSION else '>=1.2')] += 1
                if other: out['suz'][sz] += 1
                if s >= TERR_CESSION: resolved.add(key)
                if vm: cls = 'ok_vassal'
                elif s < VASSALIZE: cls = 'b'
                elif other: cls = 'a'
                elif ve and not va: cls = 'c'
                elif tp or not ve: cls = 'd'
                else: cls = 'e'
                if lastq.get(b, -1) < min(maxq, m // 3 + 1): out['gone'] += 1
                out['abs'].append(s)
        out['cls'][cls] += 1
    nat_gone = {n for n, lq in lastq.items() if lq < maxq}   # (1693) 後半：反証役の低 3＝declare 以外の講和（と反乱の再併合ほか全ての消え）で消えた国を U4 と分ける
    out['nat_gone'] += len(nat_gone); out['nat_gone_nodecl'] += len(nat_gone - decl_gone)
    out['res_pairs'] += len(resolved); out['res_targets'] |= {(sd, k[1]) for k in resolved}
    for k, n in pair_n.items():
        out['pairs'][n] += 1
        if n > out['pairmax'][0]: out['pairmax'] = (n, f'種{sd} {k[0]}→{k[1]}')


def run(d, s0, n):
    out = new_out()
    for sd in range(s0, s0 + n):
        if not os.path.exists(os.path.join(d, f'wars_s{sd}.tsv')): continue
        seed(d, sd, out); out['seeds'] += 1
    return out


NAMES = {'a': '(a) 負け手が他国の属国（戦勝点 1.4 以上）', 'b': '(b) 戦勝点＜1.4（宗主の有無を問わない）', 'c': '(c) 力の比で属国を受け入れない', 'd': '(d) 批准の拒否か遠すぎる',
         'e': '(e) その他の圧勝の枝', 'f': '(f) 攻め手の負け・白紙・終わらず', 'g': '(g) A 勝ちで講和の行なし（peaceva_s の無い生を含む）', 'ok_vassal': '片づいた（属国にした）'}


def show(lab, d, out):
    print(f'[{lab}] {d}（読めた種 {out["seeds"]}・peaceva_s {"あり" if out["pv"] else "なし"}）')
    print(f'  U1 declare {out["declare"]}・同じ組の 2 回目以降 {out["rep"]}・組ごとの最大 {out["pairmax"][0]}（{out["pairmax"][1]}）')
    print(f'  U2 declare の群の参戦の行 {out["join"]}・うち suzerain {out["suzjoin"]}')
    print(f'  U3 標的が本国 1 州の declare {out["one"]}・その国の数（種×国）{len(out["one_targets"])}・その 2 回目以降 {out["one_rep"]}')
    print(f'  U4 A 勝ちの declare の後に消えた標的（全ての州の数）{out["gone_all"]}・うち 1 州で講和の行がある物 {out["gone"]}')
    print('  U5 標的 1 州の declare の分け：' + '・'.join(f'{NAMES[k]} {out["cls"][k]}' for k in ('a', 'b', 'c', 'd', 'e', 'f', 'g', 'ok_vassal')))
    print('  U6 A 勝ちの講和（標的 1 州）の宗主×戦勝点：' + ('・'.join(f'{k[0]}{k[1]} {v}' for k, v in sorted(out['xab'].items())) or '-'))
    print('  U7 宗主（上の他国の属国の件）：' + ('・'.join(f'{k} {v}' for k, v in out['suz'].most_common(6)) or '-'))
    ab = out['abs']
    if ab:
        bands = collections.Counter('<1.0' if x < 1.0 else '1.0-1.2' if x < 1.2 else '1.2-1.4' if x < 1.4 else '>=1.4' for x in ab)
        print('  U8 A 勝ちの講和の戦勝点の帯：' + '・'.join(f'{k} {bands[k]}' for k in ('<1.0', '1.0-1.2', '1.2-1.4', '>=1.4')))
    print(f'  U9 紙の予言（この軌道のまま）：組の最初の 1.2 以上の A 勝ちの後の declare {out["after_resolve"]}・その参戦の行 {out["after_resolve_j"]}・1.2 以上の A 勝ちがあった組 {out["res_pairs"]}・その標的（種×国）{len(out["res_targets"])}')
    print(f'  U11 終わりの前に nation_s から消えた国（種×名・全ての理由）{out["nat_gone"]}・うち A 勝ちの declare の後の消え（U4）に入らない物 {out["nat_gone_nodecl"]}')
    print('  U10 組ごとの declare の回数の分布：' + '・'.join(f'{k}回 {v}' for k, v in sorted(out['pairs'].items())[:12]))


def main():
    base, arm, s0 = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    print(f'# udread 種 {s0}〜{s0 + n - 1}')
    show('基線', base, run(base, s0, n))
    if arm != '-':
        show('腕', arm, run(arm, s0, n))


if __name__ == '__main__':
    main()
