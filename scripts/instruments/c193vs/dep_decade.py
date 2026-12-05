# -*- coding: utf-8 -*-
# (1642) c193vs の紙の台本：属国の数を 10 年ごと・道ごとに数える（読むだけ・エンジンを呼ばない）。
# 使い方: python -I -X utf8 dep_decade.py <生のフォルダ> <種の起点> <種の数> [<比べる生のフォルダ> <種の起点> <種の数>]
#   生のフォルダには dep_s<N>.tsv と tensionwhy_s<N>.tsv が要る（列強＝tensionwhy の rankA/rankB が 3＝PowerRank.Great）。
# 出すもの：
#   [A] 10 年の終わりごとの 属国の総数・列強どうしの属国の数（宗主も従属国もその四半期に列強）・列強の数（種の平均）。
#   [B] 道ごと（屈服 Subjugate・講和の属国 Vassalized・保護国 Protectorate・宗主の交代 SuzeraintyTaken・初期 Seed）の
#       件数と、そのうち〈従属国がその四半期に列強〉の件数・〈宗主も従属国も非 Minor〉の件数。
#   [C] 再生の検算（名前で再生した結び目の数と linksAfterCount の食い違いの件数＝政体の改名で国名が変わると外れる＝[A] の列強どうしは近似・総数は表の値）。
#   予言の読みは [B] の〈従属国が列強〉の件数（事象の時点の格＝正確）と [A] の総数で行う。
# 講和の 3 か所の見分け：priorSuzerainOfDependent が空でない ResolvePeace＝宗主の交代。空の物は行の小さいほうを Vassalized、
#   それより大きい行を Protectorate（同じ木の中で行の順は変わらない）。
import sys, os, collections

VLINE, PLINE = 2780, 2789   # ResolvePeace の属国化・保護国の SetDependency の行（基線 5b34f66c3 と枝 c193vs で同じ）

def load_rank(path):
    """(year, q) -> {nation: rank} を tensionwhy から作る（両側の列を使う）。"""
    rk = collections.defaultdict(dict)
    with open(path, 'rb') as f:
        head = f.readline().decode('utf-8').rstrip('\r\n').split('\t')
        iy, iq, ia, ib, ra, rb = (head.index(k) for k in ('year', 'q', 'nationA', 'nationB', 'rankA', 'rankB'))
        for line in f:
            p = line.decode('utf-8').rstrip('\r\n').split('\t')
            if len(p) <= rb or not p[iy].isdigit():
                continue
            d = rk[(int(p[iy]), int(p[iq]))]
            d[p[ia]] = int(p[ra]); d[p[ib]] = int(p[rb])
    return rk

def rank_at(rk, keys, y, q, name):
    # その四半期の表、無ければそれより前で最も近い四半期
    k = (y, q)
    if k in rk and name in rk[k]:
        return rk[k][name]
    for kk in reversed(keys):
        if kk <= k and name in rk[kk]:
            return rk[kk][name]
    return 0

def one_seed(d, s):
    dep = os.path.join(d, 'dep_s%d.tsv' % s)
    tw = os.path.join(d, 'tensionwhy_s%d.tsv' % s)
    if not (os.path.exists(dep) and os.path.exists(tw)):
        return None
    rk = load_rank(tw)
    keys = sorted(rk.keys())
    rows = []
    with open(dep, 'rb') as f:
        head = f.readline().decode('utf-8').rstrip('\r\n').split('\t')
        ix = {k: head.index(k) for k in head}
        for line in f:
            p = line.decode('utf-8').rstrip('\r\n').split('\t')
            p += [''] * (len(head) - len(p))
            if not p[ix['kindCode']].isdigit():
                continue
            rows.append(p)
    # 表は種類ごとに書かれる（解除の行が後ろにまとまる）＝月で並べ直す（同じ月の中は書いた順・末尾の行〔kind 2〕は最後）
    rows = [r for _, r in sorted(enumerate(rows), key=lambda t: (int(t[1][ix['kindCode']]) == 2, int(t[1][ix['month']]), t[0]))]
    # 反証役の低の指摘で直した：種ごとの最小の行でなく、基線と腕で同じ固定の 2 行（Diplomacy.cs の属国化 :2780・保護国 :2789）で分ける
    # （腕で属国化が 0 の種に保護国の行を属国化と数える取り違えを避ける・pt と pp は Diplomacy.cs を触らない＝行はずれない）
    vline = VLINE
    links = {}   # dependent -> suzerain
    mism = 0
    path_n = collections.Counter(); path_gp = collections.Counter(); path_nm = collections.Counter()
    snaps = {}
    last_la = [0]
    def snap(y_end):
        q = 3
        n_all = last_la[0]   # 総数は表の linksAfterCount（正確）。列強どうしは名前の再生（国名の改名で外れることがある＝近似）
        gp = sum(1 for dpn, sz in links.items()
                 if rank_at(rk, keys, y_end, q, sz) == 3 and rank_at(rk, keys, y_end, q, dpn) == 3)
        kk = [k for k in keys if k <= (y_end, q)]
        ngp = sum(1 for v in rk[kk[-1]].values() if v == 3) if kk else 0
        return (n_all, gp, ngp)
    decades = list(range(1790, 1960, 10))
    di = 0
    for p in rows:
        kind = int(p[ix['kindCode']]); month = int(p[ix['month']]); y = int(p[ix['year']])
        while di < len(decades) and y >= decades[di] and kind != 2:
            snaps[decades[di]] = snap(decades[di] - 1); di += 1
        if kind == 1:
            sz, dpn = p[ix['suzerain']], p[ix['dependent']]
            links[dpn] = sz
            mem = p[ix['callerMember']]
            if mem == 'ResolvePeace':
                if p[ix['priorSuzerainOfDependent']] != '':
                    path = 'Taken'
                elif int(p[ix['callerLine']]) == VLINE:
                    path = 'Vassalized'
                elif int(p[ix['callerLine']]) == PLINE:
                    path = 'Protectorate'
                else:
                    path = 'ResolvePeaceOther'
            elif mem == 'Subjugate':
                path = 'Subjugate'
            elif mem == 'SeedDependencies':
                path = 'Seed'
            else:
                path = mem
            q = (month % 12) // 3 if y > 0 else 0
            yy = y if y > 0 else 1783
            rs, rd = rank_at(rk, keys, yy, q, sz), rank_at(rk, keys, yy, q, dpn)
            path_n[path] += 1
            if rd == 3: path_gp[path] += 1
            if rd > 0 and rs > 0: path_nm[path] += 1
            la = p[ix['linksAfterCount']]
            if la != '':
                last_la[0] = int(la)
                if int(la) != len(links): mism += 1
        elif kind == 3:
            dpn = p[ix['dependent']]
            if links.get(dpn) == p[ix['suzerain']] or dpn in links:
                links.pop(dpn, None)
        elif kind == 2:
            la = p[ix['linksAfterCount']]
            if la != '' and int(la) != len(links): mism += 1
    while di < len(decades):
        snaps[decades[di]] = snap(min(decades[di] - 1, 1950)); di += 1
    return snaps, path_n, path_gp, path_nm, mism, vline

def run(d, s0, n):
    res = [r for r in (one_seed(d, s) for s in range(s0, s0 + n)) if r is not None]
    return res

def summary(tag, res):
    k = len(res)
    print('[%s] 種の数 %d' % (tag, k))
    if k == 0:
        return {}
    print('[A] 10年の終わり\t属国の総数\t列強どうしの属国\t列強の数（種の平均）')
    out = {}
    for dec in sorted(res[0][0].keys()):
        a = sum(r[0][dec][0] for r in res) / k; g = sum(r[0][dec][1] for r in res) / k; ng = sum(r[0][dec][2] for r in res) / k
        out[dec] = (a, g, ng)
        print('%d\t%.1f\t%.2f\t%.1f' % (dec - 1, a, g, ng))
    print('[B] 道\t件数\t従属国が列強\t両方が非Minor（合計・%d 種）' % k)
    pn = collections.Counter(); pg = collections.Counter(); pm = collections.Counter()
    for r in res:
        pn.update(r[1]); pg.update(r[2]); pm.update(r[3])
    for path in ('Seed', 'Subjugate', 'Vassalized', 'Protectorate', 'Taken'):
        print('%s\t%d\t%d\t%d' % (path, pn[path], pg[path], pm[path]))
    for path in sorted(set(pn) - {'Seed', 'Subjugate', 'Vassalized', 'Protectorate', 'Taken'}):
        print('%s\t%d\t%d\t%d' % (path, pn[path], pg[path], pm[path]))
    peace = ('Vassalized', 'Protectorate', 'Taken')
    out['peace_gp'] = sum(pg[x] for x in peace); out['peace_n'] = sum(pn[x] for x in peace)
    print('[E] 講和の 3 か所で属国にした件数 %d・うち従属国が列強 %d・両方が非Minor %d' % (out['peace_n'], out['peace_gp'], sum(pm[x] for x in peace)))
    print('[C] 再生の食い違い %d 件・Vassalized の行 %s' % (sum(r[4] for r in res), sorted({r[5] for r in res})))
    dv = [v for kk, v in out.items() if isinstance(kk, int)]
    sgp = sum(v[1] for v in dv); sall = sum(v[0] for v in dv)
    print('[D] 10年ごとの合計：列強どうし %.2f・属国の総数 %.1f' % (sgp, sall))
    return out

if __name__ == '__main__':
    a = sys.argv[1:]
    base = summary('基線 ' + a[0], run(a[0], int(a[1]), int(a[2])))
    if len(a) >= 6:
        arm = summary('腕 ' + a[3], run(a[3], int(a[4]), int(a[5])))
        if base and arm:
            bd = [v for kk, v in base.items() if isinstance(kk, int)]; ad = [v for kk, v in arm.items() if isinstance(kk, int)]
            bg = sum(v[1] for v in bd); ag = sum(v[1] for v in ad)
            ba = sum(v[0] for v in bd); aa = sum(v[0] for v in ad)
            print('[予言の読み（記録だけ）] 講和で列強を属国にした件数: 基線 %d → 腕 %d %s' % (base['peace_gp'], arm['peace_gp'], '減った' if arm['peace_gp'] < base['peace_gp'] else '減っていない'))
            print('[予言の読み（記録だけ）] 列強どうしの属国（10年ごとの合計・名前の再生の近似）: 基線 %.2f → 腕 %.2f %s' % (bg, ag, '減った' if ag < bg else '減っていない'))
            print('[予言の読み（記録だけ）] 属国の総数（10年ごとの合計）: 基線 %.1f → 腕 %.1f %s' % (ba, aa, '減るか同じ' if aa <= ba else '増えた'))
