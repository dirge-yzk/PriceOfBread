# 読むだけ：機能の台帳の門（上側と下側）を確かめる。（(886) c75lg の台本を (893) c76lg が写して下側の門を足した・(1514) c167zl が門 1 の消した印を足した）
#  上側の門
#   門1＝全ての錨（file:line:名）が、木 <commit> のそのファイルのその行に名を含む（引けない錨 0）
#   門2＝判定を埋めた行（未確かめ・この波の線が埋める 以外）は判定の型と根拠を持ち、根拠が 9-26 の記号だけではない
#   門3＝確かめた系統（最後に確かめたコミットのある行の系統）の行の数を並べる（表示だけ）
#  下側の門（(893)・README ★(892)〈台帳の門は下側の門を足すまで上側だけと名乗る〉）
#   門4＝台帳に行が 1 本以上あり、§1 の系統の表の状態が〈で確かめた〉の系統が 1 つ以上ある
#   門5＝§1 で〈で確かめた〉の系統ごとに、その系統の行が 1 本以上あり、その系統の全ての行に〈最後に確かめたコミット〉がある
#        （＝仮の行〔見出し 1 件＝1 行・最後に確かめた〈—〉〕が残っていない＝確かめた系統の行の数と、その系統の確かめた行の数が一致）
#   門6＝判定を埋めた行（働く・一部だけ働く・働かない・文書が古い）は〈最後に確かめたコミット〉がある。§1 で確かめた系統の行は錨も〈—〉でない
#        （他の線が §4 に写した確かめた系統の外の行で錨の無い物は〈記録〉と印字する＝門にしない）
#  (900) c77lg が写して足した門（(893) の門 1〜6 の判定は変えない）
#   門7＝台帳の表（見出しが〈| 行 | 系統 |〉の表）の全ての見出しと全ての行（| Sxx- の行）が 13 列（12 列目＝直す／消す／残す・13 列目＝使う側＝(1882) c260lu が 12 から 13 へ）
#   門8＝§3（## 3. から ## 4. の前まで）の ### 見出しで、同じ系統（Sxx）が 2 つ以上ない。§2 の系統の節（## 2x. Sxx）も系統ごとに 1 つ
#   門9＝12 列目が〈消す〉で始まる行は、読み手の数（〈読み手〉の後に数字）を持つ
#   (1882) c260lu 門10＝判定〈働く〉〈一部だけ働く〉の行の使う側は世界・画面・世界（操作）のどれか（計器は S29 と名指した保存則の番人だけ・持ち越しは名指し）
#   門ごとに 通る／落ちる を 1 行ずつ印字する（自己試験で どの門が落ちたかを読むため）
#  (1514) c167zl が r1245 を写して門 1 に足した物（他の錨の判定と門 2〜9 は変えない）
#   〈—（〉で始まり〈は消した＝〉か〈は消えた＝〉を含む錨は〈消した印〉＝錨の数と引けない錨に数えず、別に数える
#   印の末尾〈・短い SHA）〉のコミットが repo で引ける（git cat-file -e）ことを見る。SHA が無い・引けない印は引けない錨へ
# 使い方: python -X utf8 ledger_check.py <repo> <commit> <台帳 md>
import sys, subprocess, re, collections
repo, commit, md = sys.argv[1:4]
tracked = [p for p in subprocess.run(['git', '-C', repo, 'ls-tree', '-r', '--name-only', commit], capture_output=True, text=True).stdout.split('\n') if p]
byname = collections.defaultdict(list)
for p in tracked: byname[p.split('/')[-1]].append(p)
cache = {}
def lines_of(path):
    if path not in cache:
        cache[path] = subprocess.run(['git', '-C', repo, 'show', f'{commit}:{path}'], capture_output=True).stdout.decode('utf-8-sig', errors='replace').split('\n')
    return cache[path]
def resolve(fn):
    c = [p for p in byname.get(fn, []) if p.startswith('PriceOfBread.SimCore/')] or byname.get(fn, [])
    return c[0] if len(c) >= 1 else None
text = open(md, 'rb').read().decode('utf-8')
rows = []; systab = {}
for l in text.split('\n'):
    if re.match(r'^\| S\d\d \|', l):
        cells = [c.strip() for c in l.strip().strip('|').split('|')]
        systab[cells[0]] = cells[-1]
        continue
    if not re.match(r'^\| S\d\d-', l): continue
    cells = [c.strip() for c in l.strip().strip('|').split('|')]
    if len(cells) not in (11, 12, 13): rows.append(dict(bad=l)); continue
    rows.append(dict(id=cells[0], sys=cells[1], anchor=cells[4], kind=cells[6], last=cells[7], judge=cells[8], basis=cells[9], ncol=len(cells), fix=cells[11] if len(cells) >= 12 else None, use=cells[12] if len(cells) == 13 else None))
bad_shape = [r for r in rows if 'bad' in r]
rows = [r for r in rows if 'bad' not in r]
n_anchor = 0; fails = []; no_anchor = 0; n_stamp = 0
sha_ok = {}
def commit_exists(sha):
    if sha not in sha_ok:
        sha_ok[sha] = subprocess.run(['git', '-C', repo, 'cat-file', '-e', sha + '^{commit}'], capture_output=True).returncode == 0
    return sha_ok[sha]
for r in rows:
    if r['anchor'] in ('—', ''): no_anchor += 1; continue
    for a in r['anchor'].split(';'):
        a = a.strip()
        if not a: continue
        if a.startswith('—（') and ('は消した＝' in a or 'は消えた＝' in a):
            ms = re.search(r'・([0-9a-f]{7,40})）$', a)
            if not ms: fails.append((r['id'], a, '印にコミットが無い'))
            elif not commit_exists(ms.group(1)): fails.append((r['id'], a, '印のコミットが引けない'))
            else: n_stamp += 1
            continue
        m = re.match(r'^([^:]+):(\d+):(.+)$', a)
        if not m: fails.append((r['id'], a, '形が違う')); continue
        fn, ln, tok = m.group(1), int(m.group(2)), m.group(3)
        path = resolve(fn) if '/' not in fn else fn
        n_anchor += 1
        if path is None: fails.append((r['id'], a, 'ファイルが木に無い')); continue
        ls = lines_of(path)
        if ln < 1 or ln > len(ls) or tok not in ls[ln - 1]: fails.append((r['id'], a, '行に名が無い')); continue
judged = [r for r in rows if not (r['judge'] == '未確かめ' or r['judge'].startswith('この波の線が埋める'))]
def rest(s): return re.sub(r'；?消えた係数 [^；]*', '', re.sub(r'文書の記号 .（9-26・写さない）', '', s)).strip(' ；')
weak = [r for r in judged if r['kind'] in ('—', '') or not r['basis'] or r['basis'] in ('—',) or not rest(r['basis'])]
checked = [r for r in rows if r['last'] not in ('—', '')]
sys_checked = collections.Counter(r['sys'] for r in checked)
judge_count = collections.Counter(r['judge'] for r in checked)
print(f'行 {len(rows)}・形の崩れた行 {len(bad_shape)}・錨のある行 {len(rows) - no_anchor}・錨の無い行 {no_anchor}・錨 {n_anchor}・引けない錨 {len(fails)}・消した印 {n_stamp}')
for f in fails: print('  引けない:', *f)
print(f'判定を埋めた行 {len(judged)}・型か根拠の欠けた行（9-26 の記号だけの根拠を含む） {len(weak)}')
for r in weak: print('  欠け:', r['id'])
print('確かめた行（最後に確かめたコミットあり）', dict(sys_checked), dict(judge_count))
upper_ok = not fails and not weak and not bad_shape
print('門', '通る' if upper_ok else '落ちる')
G = {}
G['門1'] = not fails and not bad_shape
G['門2'] = not weak
# ---- 下側の門 ----
low = []
verified_sys = sorted(s for s, st in systab.items() if 'で確かめた' in st)
if not rows: low.append('門4: 行が 0')
if not verified_sys: low.append('門4: §1 で〈で確かめた〉の系統が 0（§1 の系統の表が無いか、確かめた系統が無い）')
all_by = collections.Counter(r['sys'] for r in rows)
for s in verified_sys:
    na, nc = all_by.get(s, 0), sys_checked.get(s, 0)
    print(f'  確かめた系統 {s}：行 {na}・最後に確かめたコミットのある行 {nc}')
    if na == 0: low.append(f'門5: {s} は §1 で確かめたのに行が 0')
    elif na != nc: low.append(f'門5: {s} の行 {na} のうち最後に確かめたコミットの無い行 {na - nc}（仮の行が残る）')
FILLED = ('働く', '一部だけ働く', '働かない', '文書が古い')
note = []
for r in rows:
    if r['judge'] in FILLED:
        if r['anchor'] in ('—', ''):
            # 錨の要求は §1 で確かめた系統の行だけ＝他の線が §4 に写した行（二度確かめない）は記録として名乗る
            (low if r['sys'] in verified_sys else note).append(f'門6: {r["id"]} は判定を埋めたのに錨が無い')
        if r['last'] in ('—', ''): low.append(f'門6: {r["id"]} は判定を埋めたのに最後に確かめたコミットが無い')
G['門4'] = not any(x.startswith('門4') for x in low)
G['門5'] = not any(x.startswith('門5') for x in low)
G['門6'] = not any(x.startswith('門6') for x in low)
# ---- (900) 門7・門8・門9 ----
g7 = []
HDRP = '| 行 | 系統 |'
NL = chr(10)
for ln, l in enumerate(text.split(NL), 1):
    if l.startswith(HDRP):
        n = len([c for c in l.strip().strip('|').split('|')])
        if n != 13: g7.append(f'門7: {ln} 行目の表の見出しが {n} 列')
for r in rows:
    if r['ncol'] != 13: g7.append(f'門7: {r["id"]} が {r["ncol"]} 列')
for r in bad_shape: g7.append('門7: 形の崩れた行 ' + r['bad'][:40])
if not rows: g7.append('門7: 行が 0')
g8 = []
if NL + '## 3. ' in text and NL + '## 4.' in text:
    i3 = text.index(NL + '## 3. ')
    s3 = text[i3:text.index(NL + '## 4.', i3)]
    hc = collections.Counter(m.group(1) for m in re.finditer(r'\n### (S\d\d) ', s3))
    for k, n in sorted(hc.items()):
        if n > 1: g8.append(f'門8: §3 の {k} の見出しが {n} 個')
else:
    g8.append('門8: §3 か §4 の見出しが無い')
sc = collections.Counter(m.group(1) for m in re.finditer(r'\n## 2[a-z]?\. (S\d\d) ', text))
for k, n in sorted(sc.items()):
    if n > 1: g8.append(f'門8: §2 の {k} の節が {n} 個')
idc = collections.Counter(r['id'] for r in rows)
for k, n in sorted(idc.items()):
    if n > 1: g8.append(f'門8: 行 {k} が {n} 本（重複）')
g9 = [f'門9: {r["id"]} は〈消す〉なのに読み手の数が無い' for r in rows if r['fix'] and r['fix'].startswith('消す') and not re.search(r'読み手[^0-9０-９]{0,12}[0-9]', r['fix'])]
low += g7 + g8 + g9
# ---- (1882) c260lu 門 10：判定〈働く〉〈一部だけ働く〉の行は、13 列目〈使う側〉が世界・画面・世界（操作）のどれか ----
# 計器（測る道具）を許すのは、系統 S29（測る道具）と、保存則の番人の行（G10_INSTR_OK に名指す）だけ。
# 未判定・無しの働く行は、G10_CARRY に名指した持ち越しだけ（次の波で手で読む＝新しい行は入れない）。
G10_INSTR_OK = {'S26-35', 'S27-P05'}
G10_CARRY = set(['S15-17', 'S15-22', 'S12-H016a', 'S27-H006', 'S27-H021', 'S22-H005', 'S24-H020', 'S07-P01'])
# (1887) c261lc：使う側 世界（先を追っていない）＝読み手は世界のコードで見つかったが先の追いが 4 段で切れた行。働く系に許す（件数は下で印字する）。
g10 = []; carry_seen = []; cut_seen = []
for r in rows:
    j = r['judge']
    if not (j.startswith('働く') or j.startswith('一部だけ働く')): continue
    use = r.get('use') or ''
    area = use.split('：')[0] if use else ''
    if area == '世界（先を追っていない）': cut_seen.append(r['id']); continue
    if area in ('世界', '画面', '世界（操作）'): continue
    if area == '計器（測る道具）' and (r['sys'] == 'S29' or r['id'] in G10_INSTR_OK): continue
    if r['id'] in G10_CARRY: carry_seen.append(r['id']); continue
    g10.append(f'門10: {r["id"]} は判定〈{j[:12]}〉なのに使う側が〈{area or "空"}〉')
print(f'門10: 働く系で使う側が世界・画面・世界（操作）以外の持ち越し {len(carry_seen)} 行（G10_CARRY の名指し）')
print(f'門10: 働く系で使う側が〈世界（先を追っていない）〉（許す・手で読み直していない） {len(cut_seen)} 行')
# (1887) c261lc：13 列目を、検査の木で流し直した classify の区分と突き合わせる（［手で］の印が無い行の食い違いで落とす）
import os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'c261lc'))
import crosscheck
_cf, _ci = crosscheck.check(repo, commit, md)
for x in _ci: print(x)
g10 += _cf
low += g10
G['門10'] = not g10
G['門7'] = not g7; G['門8'] = not g8; G['門9'] = not g9
for x in low: print('  下側:', x)
print('門ごと', '・'.join(f'{k} {"通る" if v else "落ちる"}' for k, v in sorted(G.items(), key=lambda kv: int(kv[0][1:]))))
for x in note: print('  記録（確かめた系統の外・門にしない）:', x)
print(f'下側の門（確かめた系統 {len(verified_sys)}：{" ".join(verified_sys) or "なし"}）', '通る' if not low else '落ちる')
ok = upper_ok and not low
print('門（上側と下側）', '通る' if ok else '落ちる')
sys.exit(0 if ok else 1)
