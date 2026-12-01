src=open('scripts/instruments/r1245/ledger_check.py','rb').read()
def rep(b,old,new):
    old=old.encode('utf-8'); new=new.encode('utf-8')
    assert b.count(old)==1, old.decode('utf-8')
    return b.replace(old,new)
b=src
b=rep(b,"# 使い方: python -X utf8 ledger_check.py <repo> <commit> <台帳 md>\n",
"""#  (1514) c167zl が r1245 を写して門 1 に足した物（他の錨の判定と門 2〜9 は変えない）
#   〈—（〉で始まり〈は消した＝〉か〈は消えた＝〉を含む錨は〈消した印〉＝錨の数と引けない錨に数えず、別に数える
#   印の末尾〈・短い SHA）〉のコミットが repo で引ける（git cat-file -e）ことを見る。SHA が無い・引けない印は引けない錨へ
# 使い方: python -X utf8 ledger_check.py <repo> <commit> <台帳 md>
""")
b=rep(b,"n_anchor = 0; fails = []; no_anchor = 0\n",
"""n_anchor = 0; fails = []; no_anchor = 0; n_stamp = 0
sha_ok = {}
def commit_exists(sha):
    if sha not in sha_ok:
        sha_ok[sha] = subprocess.run(['git', '-C', repo, 'cat-file', '-e', sha + '^{commit}'], capture_output=True).returncode == 0
    return sha_ok[sha]
""")
b=rep(b,"        m = re.match(r'^([^:]+):(\d+):(.+)$', a)\n",
"""        if a.startswith('—（') and ('は消した＝' in a or 'は消えた＝' in a):
            ms = re.search(r'・([0-9a-f]{7,40})）$', a)
            if not ms: fails.append((r['id'], a, '印にコミットが無い'))
            elif not commit_exists(ms.group(1)): fails.append((r['id'], a, '印のコミットが引けない'))
            else: n_stamp += 1
            continue
        m = re.match(r'^([^:]+):(\d+):(.+)$', a)
""")
b=rep(b,"・引けない錨 {len(fails)}')","・引けない錨 {len(fails)}・消した印 {n_stamp}')")
b=rep(b,"# 読むだけ：機能の台帳の門（上側と下側）を確かめる。（(886) c75lg の台本を (893) c76lg が写して下側の門を足した）",
"# 読むだけ：機能の台帳の門（上側と下側）を確かめる。（(886) c75lg の台本を (893) c76lg が写して下側の門を足した・(1514) c167zl が門 1 の消した印を足した）")
open('scripts/instruments/c167zl/ledger_check.py','wb').write(b)
