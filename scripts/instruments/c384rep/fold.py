# (2413) 生の表を種ごとの小さい表へ畳む（式は post85.py と post52.py のまま＝本番 taxrep87 と 1 字も違わない写しを呼ぶだけ）。
#   python -I -X utf8 fold.py <生の置き場> <畳みの置き場> <種の始め> <種の終わり>
#   先の場所：<畳みの置き場>/s<種>/{fis,nat,doc,fam,reg,rep,wld,chk,x_*}.tsv と、最後に書く印 fold.done（生の道・元の表の大きさと時刻）。印の生が同じなら飛ばす。
#   hit.tsv（追記 2 で足した）＝9 国の甲が立った決め 1 つに 1 行：四半期・国・式を引き直しても足りないか・続く 3 か月に自前の金で請求に足りない月が在ったか・段が上がったか。基線は計器が 0 なので行が無い
#   終了 0＝全部畳んだ・2＝決められない（生が無い・列が無い・字の壊れ）
import glob, importlib.util as I, json, os, shutil, sys, time
from concurrent.futures import ProcessPoolExecutor
os.environ['POST_NO_JOB'] = '1'   # 専門職の席の表 jobentry_s は main に無い（arms52 の止める線は読まない）
H = os.path.dirname(os.path.abspath(__file__)); SRC = ('nation', 'fiscal', 'clsflow', 'nationgood', 'anchor', 'popclose', 'pop', 'class', 'cpeace')
def load(n): s = I.spec_from_file_location(n, f'{H}/{n}.py'); m = I.module_from_spec(s); s.loader.exec_module(m); return m
def norm(p): return os.path.normcase(os.path.abspath(p)).replace('\\', '/')
def stamp(D, s): return {t: [(q := os.stat(p)).st_size, q.st_mtime_ns] for t in SRC if os.path.exists(p := f'{D}/{t}_s{s}.tsv')}   # 無い表は印に出ない（cpeace_s は S11 の束に無い）
def same(D, O, s):
    try: m = json.load(open(f'{O}/s{s}/fold.done', encoding='utf-8'))
    except (OSError, ValueError): return False
    return m['raw'] == norm(D) and m['files'] == stamp(D, s)
N9 = ('フランス', 'イギリス', '清', '日本', 'ロシア', 'プロイセン', 'アメリカ', 'オーストリア', 'オスマン')
def cols(p, need):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in need]
        for l in f: v = l.rstrip('\r\n').split('\t'); yield [v[i] for i in I]
def hits(D, s, every=False):
    """決め＝四半期 q の頭（月 3q+1 の決算の前）。式と〈本当に足りない月〉の数え方は taxrep87 の kit/timing.py の c と同じ（借りと切り下げを除いた余剰が負の月）。every＝計器の代わりに全ての決めを数える（数え方の確かめだけ）。"""
    H = {(int(q), n): float(t) > float(b) for q, n, b, t, h in cols(f'{D}/nation_s{s}.tsv', ('quarter', 'nation', 'monopolyTierBeforeDecisionStage', 'monopolyTierTargetDecisionStage', 'monopolyPushHitCount')) if n in N9 and int(q) >= 0 and (every or float(h) > 0)}
    if not H: return []
    F = {(n, int(m)): tuple(map(float, v)) for m, n, *v in cols(f'{D}/fiscal_s{s}.tsv', ('monthIndex', 'nation', 'treasuryAtClaimStock', 'revenueBasePerMonth', 'claimTotalPerMonth', 'spareBeforeBorrowPerMonth', 'borrowedPerMonth', 'devaluedPerMonth', 'payRateShare')) if n in N9 and int(m) >= 1}; R = []
    for (q, n), up in sorted(H.items()):
        m = 3 * q + 1; p, x, y, z = (F.get((n, k)) for k in (m - 1, m, m + 1, m + 2))
        if not (p and x and y and z): R.append((q, n, -1, -1, int(up))); continue   # 国が途中で消えた・開幕の四半期＝割合の分母に入れない
        if every and (not p[1] > 0 or p[6] < 1): continue
        R.append((q, n, int(x[0] + 3 * p[1] < x[2] + y[2] + z[2]), int(min(x[3], y[3] - x[4] - x[5], z[3] - x[4] - x[5] - y[4] - y[5]) < 0), int(up)))
    return R
def one(a):
    D, O, s = a; o = f'{O}/s{s}'
    if same(D, O, s): return s, '前の畳みを使う', None
    t = time.time(); shutil.rmtree(o, ignore_errors=True); os.makedirs(o); k = stamp(D, s); A, B = load('post52'), load('post85')
    try: _, R = B.one((D, s)); _, X, nf = A.one((D, s)); J = hits(D, s)
    except (OSError, ValueError, SystemExit, KeyError, IndexError) as e: return s, None, f'{e!r}'[:300]   # 列が無い＝ValueError
    w = lambda n, h, v, f: open(f'{o}/{n}.tsv', 'w', encoding='utf-8', newline='\n').write('\t'.join(h) + '\n' + ''.join('\t'.join([str(s), *(f % x if isinstance(x, float) else str(x) for x in r)]) + '\n' for r in v))
    for n, h in B.HEAD.items(): w(n, h.split(), R[n], '%.12g')
    for n, h in A.HEAD.items(): w('x_' + n, ('seed', *h), X[n], '%.8g')
    w('hit', ('s', 'q', 'nation', 'formula', 'short', 'up'), J, '%.12g')
    if stamp(D, s) != k: return s, None, '畳む間に生が変わった'
    json.dump({'raw': norm(D), 'files': k}, open(f'{o}/fold.done', 'w', encoding='utf-8')); return s, f'{time.time() - t:.0f} 秒・{R["chk"][0]}・arms52 {X["close"][0]}・数でない値 {nf or 0}', None
if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8'); D, O, a, b = sys.argv[1:5]; bad = 0
    with ProcessPoolExecutor(int(os.environ.get('POST_POOL', '5'))) as p:
        for s, m, e in p.map(one, [(D, O, s) for s in range(int(a), int(b) + 1)]): bad += e is not None; print(f'種 {s}：' + (m or f'★決められない {e}'), flush=True)
    sys.exit(2 if bad else 0)
