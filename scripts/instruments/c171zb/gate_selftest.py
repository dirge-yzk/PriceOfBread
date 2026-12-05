# (1532) c171zb：ledger_gate.py の門 1b（但し書き 2 つ）と門 1c の試験。合格の行と不合格の行を、使い捨ての git の木に台本の中で置く。
#   python -X utf8 gate_selftest.py <使い捨てのフォルダ（無ければ作る・終わりに消す）> [<試す ledger_gate.py（既定＝隣の台本）>]
# 終了コード＝全て期待どおりなら 0、1 本でも外れたら 1。突然変異の確かめは 2 つ目の引数に変異させた写しを渡す。
# 使い方（(1573) c177zk）：
#   引数 1＝使い捨てのフォルダ（必須・中に repo を作って終わりに消す・D:/… の形で渡す）。引数 2＝試す ledger_gate.py（省略で隣の台本）。台帳や本物の木には触れない＝自前の小さな git の木だけ（数秒）。
#   期待の出力＝11 行が〈緑 Tn 名前 期待 (門1b, 門1c, (見た 1b の印数, 見た 1c の印数)) 実際 … rc 0 か 1〉の形で並び、最後に〈gate_selftest: 11 本・赤 0〉。終了コード 0。
#   外れた行は先頭が〈赤〉になり、終わりの行の赤が 1 以上・終了コード 1。変異させた写しを渡して赤が出れば、その変異は門が拾える。
import sys, os, subprocess, shutil, re, stat
HERE = os.path.dirname(os.path.abspath(__file__))
work = sys.argv[1]
gate = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, 'ledger_gate.py')
NL = chr(10)
def rm(p):
    def on(f, q, e): os.chmod(q, stat.S_IWRITE); f(q)
    if os.path.exists(p): shutil.rmtree(p, onerror=on)
repo = os.path.join(work, 'repo'); rm(repo); os.makedirs(os.path.join(repo, 'Src'))
def git(*a):
    r = subprocess.run(['git', '-C', repo, '-c', 'user.name=selftest', '-c', 'user.email=selftest@example.invalid', '-c', 'core.autocrlf=false', '-c', 'commit.gpgsign=false'] + list(a), capture_output=True)
    if r.returncode != 0: print('git の失敗', a, r.stderr.decode('utf-8', 'replace')[-300:]); sys.exit(2)
    return r.stdout.decode('utf-8').strip()
def put(name, lines):
    open(os.path.join(repo, 'Src', name), 'wb').write((NL.join(lines) + NL).encode('utf-8'))
def commit(msg):
    git('add', 'Src'); git('commit', '-q', '-m', msg); return git('rev-parse', '--short=9', 'HEAD')
git('init', '-q')
A = ['double Foo = 1;   // 宣言', 'use(Foo);', 'a = Quu;', 'if (gate > 0 && drag > 0)', 'keep();']
B = ['string d = "旗 Bar が正のとき";', 'x = Bar + 1;', 'y = Baz;', 'b = Quu;']
C = ['z = Baz;']
put('A.cs', A); put('B.cs', B); put('C.cs', C); c0 = commit('c0')
A = [l for l in A if 'Foo' not in l]; put('A.cs', A); c1 = commit('c1 Foo を消す')
B = [l for l in B if l != 'x = Bar + 1;']; put('B.cs', B); c2 = commit('c2 Bar のコードを消す・文字列は残る')
A = [l for l in A if 'Quu' not in l]; put('A.cs', A); c3 = commit('c3 Quu を A.cs から消す・B.cs のコードに残る')
B = [l for l in B if 'Baz' not in l]; put('B.cs', B); c4 = commit('c4 Baz を B.cs から消す・C.cs に残る')
A = [l for l in A if 'gate > 0' not in l]; put('A.cs', A); c5 = commit('c5 行を消す')
L = '〈if (gate > 0 && drag > 0)〉の行は消えた'
# (名, 印, 門1b の期待, 門1c の期待, 見た印の数〔1b・1c〕)
CASES = [
    ('T1 名を消したコミット', f'—（Foo は消した＝(1)・{c1}）', '通る', '通る', (1, 0)),
    ('T2 別のコミットの SHA', f'—（Foo は消した＝(1)・{c2}）', '落ちる', '通る', (1, 0)),
    ('T3 文字列に名が残る・但し書きなし', f'—（Bar は消した＝(2)・{c2}）', '落ちる', '通る', (1, 0)),
    ('T4 文字列に名が残る 1', f'—（Bar は消した＝文字列に名が残る 1・(2)・{c2}）', '通る', '通る', (1, 0)),
    ('T5 但し書きの数が違う', f'—（Bar は消した＝文字列に名が残る 2・(2)・{c2}）', '落ちる', '通る', (1, 0)),
    ('T6 コードに残るのに文字列と書いた', f'—（Quu は消した＝文字列に名が残る 1・(3)・{c3}）', '落ちる', '通る', (1, 0)),
    ('T7 ファイルの読み手・そのファイルで消えた', f'—（Baz は消した＝B.cs の読み手・(4)・{c4}）', '通る', '通る', (1, 0)),
    ('T8 ファイルの読み手・そのファイルに残る', f'—（Baz は消した＝C.cs の読み手・(4)・{c4}）', '落ちる', '通る', (1, 0)),
    ('T9 行が消えた・正しい SHA', f'—（{L}＝(5)・{c5}）', '通る', '通る', (0, 1)),
    ('T10 行が消えた・別の SHA', f'—（{L}＝(5)・{c4}）', '通る', '落ちる', (0, 1)),
    ('T11 行が消えた・字が親に無い', f'—（〈no_such_line()〉の行は消えた＝(5)・{c5}）', '通る', '落ちる', (0, 1)),
]
env = dict(os.environ, LEDGER_GATE_DIR='Src')
red = 0
for name, stamp, e1b, e1c, seen in CASES:
    md = os.path.join(work, 'case.md')
    open(md, 'wb').write(('| S99-01 | S99 | 試験の行 | 期待 | ' + stamp + ' | A.cs | 読み手 | ' + c0 + ' | 働く | 根拠 | — | — |' + NL).encode('utf-8'))
    r = subprocess.run([sys.executable, '-X', 'utf8', gate, repo, 'HEAD', md, '--only-stamps'], capture_output=True, env=env)
    o = r.stdout.decode('utf-8', 'replace')
    g1b = re.search(r'門1b (通る|落ちる)', o); g1c = re.search(r'門1c (通る|落ちる)', o)
    s = re.findall(r'^見た印 (\d+)', o, re.M)
    got = (g1b.group(1) if g1b else '無', g1c.group(1) if g1c else '無', tuple(int(x) for x in s))
    want = (e1b, e1c, seen)
    okrc = (r.returncode == 0) == (e1b == '通る' and e1c == '通る')
    ok = got == want and okrc
    red += not ok
    print(('緑' if ok else '赤'), name, '期待', want, '実際', got, 'rc', r.returncode)
rm(repo)
if os.path.exists(os.path.join(work, 'case.md')): os.remove(os.path.join(work, 'case.md'))
print(f'gate_selftest: {len(CASES)} 本・赤 {red}')
sys.exit(1 if red else 0)
