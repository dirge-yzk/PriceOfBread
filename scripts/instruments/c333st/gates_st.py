# (2176) 統計の道具の線の門の台本。使い方（python -I -X utf8）：
#   gates_st.py g2   G2＝statkit が出した m2146 の表の平均・不合格の数を、statkit を通らない読み（.cost と成績表を直に正規表現で読む）と突き合わせる
#   gates_st.py mut  G1・G3・G4 の突然変異＝statkit.py を壊した写しで selftest が終了コード 1 になること（元の写しは 0）
# 出力は measurements/m2176_20261222_statkit_*.txt へ写してコミットする。statkit の関数を呼ばない（独立の読み）。
import sys, os, re, subprocess, tempfile, shutil, math

HERE = os.path.dirname(os.path.abspath(__file__))
R = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
KIT = os.path.join(R, 'scripts', 'instruments', 'tools', 'statkit.py')


def rd(p):
    return open(p, 'rb').read().decode('utf-8')


def g2(statfile, cards):
    ok_all = True
    ex, ne, hk = [], [], 0
    for c in cards:
        cost = rd(os.path.join(R, 'measurements', c + '.cost'))
        card = rd(os.path.join(R, 'measurements', c))
        mm = re.search(r'^揺れ: 10種の平均 exact (\S+?)（.*?near (\S+?)（', cost, re.M)
        ex.append(float(mm.group(1))); ne.append(float(mm.group(2)))
        hk += int(re.search(r'^ハーネス不合格を含む試合: (\d+)/10', card, re.M).group(1))
    want_ex, want_ne = sum(ex) / 2, sum(ne) / 2
    st = rd(statfile)
    def row(name):
        for l in st.split('\n'):
            if l.startswith(name + '\t'): return l.split('\t')
        raise SystemExit('表に %s が無い' % name)
    print('G2（%s）' % ', '.join(cards))
    for name, want in (('exact', want_ex), ('near', want_ne)):
        got = float(row(name)[2]); ok = abs(got - want) <= 0.1 + 1e-9; ok_all &= ok
        print('  %s の 20 種の平均 %.4f と .cost の〈揺れ:〉の平均の平均 %.3f の差 %.4f（≦0.1）：%s' % (name, got, want, abs(got - want), '緑' if ok else '赤'))
    hf = float(row('harness_fail')[2]) * 20
    ok = abs(hf - hk) < 1e-9 and hk == 1; ok_all &= ok
    print('  ハーネス不合格 表の %.0f/20 と成績表の 2 枚の k の和 %d（予言 1/20）：%s' % (hf, hk, '緑' if ok else '赤'))
    print('  標準偏差（記録・門にしない）：exact %s・near %s（設計の試しの値 3.35・2.6）' % (row('exact')[3], row('near')[3]))
    print('G2 %s' % ('緑' if ok_all else '赤'))
    return 0 if ok_all else 1


MUTS = [
    ('G1 M1 mde の自由度を n1+n2-2 から n1+n2-1 へ', 'df = n1 + n2 - 2', 'df = n1 + n2 - 1'),
    ('G1 M2 全数の数え上げの最初の 1 通りを落とす', 'for c in itertools.combinations(range(n), n1):\n            total += 1', 'for c in itertools.islice(itertools.combinations(range(n), n1), 1, None):\n            total += 1'),
    ('G1 M3 稀な事へ回す種の数 m の水準の比べを 3 倍に緩める', "/ math.comb(n_total, h) < alpha:", "/ math.comb(n_total, h) < alpha * 3:"),
    ('G1 M4 0 件の上限の式を壊す（1−を落とす）', 'return 1.0 - ALPHA ** (1.0 / n)', 'return ALPHA ** (1.0 / n)'),
    ('G3 M5 seedtab のハーネス不合格の和の照合を外す', 'if hset != facts[\'harness_k\']:', 'if False:'),
    ('G3 M6 seedtab の種の起点の照合を外す', 'if s0 != int(seed0_arg):', 'if False:'),
    ('G4 M7 cmp の祖先の関係の確かめを外す', "'merge-base', '--is-ancestor', pfull, addc)\n    if rc != 0:", "'merge-base', '--is-ancestor', pfull, addc)\n    if False:"),
    ('G4 M8 cmp の事前登録の書き換えの確かめを外す', "'--quiet', pfull, addc, '--', pp)\n    if rc != 0:", "'--quiet', pfull, addc, '--', pp)\n    if False:"),
]


def run_selftest(path):
    p = subprocess.run([sys.executable, '-I', '-X', 'utf8', path, 'selftest'], capture_output=True)
    out = p.stdout.decode('utf-8', 'replace')
    return p.returncode, [l for l in out.split('\n') if l.startswith('赤')], out.strip().split('\n')[-1] if out.strip() else p.stderr.decode('utf-8', 'replace')[-200:]


def mut():
    tmp = tempfile.mkdtemp(prefix='statkit_mut_')
    bad = 0
    try:
        src = rd(KIT)
        rc, reds, last = run_selftest(KIT)
        print('元の statkit.py selftest：rc=%d・%s' % (rc, last)); bad += (rc != 0)
        for i, (nm, old, new) in enumerate(MUTS):
            if src.count(old) != 1:
                print('%s：置き換えの元の字が %d 件（1 件でない）＝台本の直しが要る' % (nm, src.count(old))); bad += 1; continue
            p = os.path.join(tmp, 'sk_mut%d.py' % i)
            open(p, 'wb').write(src.replace(old, new).encode('utf-8'))
            rc, reds, last = run_selftest(p)
            print('%s：rc=%d（%s）・赤 %d 件：%s' % (nm, rc, '赤で正しい' if rc == 1 else '緑のまま＝穴', len(reds), ' ／ '.join(x[:60] for x in reds[:3])))
            bad += (rc != 1)
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    print('突然変異 %s（取りこぼし %d）' % ('全て赤' if bad == 0 else '穴あり', bad))
    return 0 if bad == 0 else 1


if __name__ == '__main__':
    try: sys.stdout.reconfigure(newline='\n')   # Windows で LF のまま書く（measurements は LF）
    except Exception: pass
    if sys.argv[1] == 'g2': sys.exit(g2(sys.argv[2], sys.argv[3:]))
    if sys.argv[1] == 'mut': sys.exit(mut())
