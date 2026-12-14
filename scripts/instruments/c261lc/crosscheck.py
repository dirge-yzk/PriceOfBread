# (1887) c261lc：台帳の 13 列目〈使う側〉の区分を、classify の流し直しの出力（uses）と突き合わせる（門 10 が呼ぶ・読むだけ）。
# 使い方（門から）：sys.path に このフォルダを足し、crosscheck.check(repo, ref, md) → (落ちる行の文の表, 印字の行の表)
# 区分の作り方は c260lu/mk_col13.py の area_of と同じ（世界・世界（操作）・画面・計器（測る道具）・無し・未判定（錨なし））に、
#   世界で classify の注に〈打ち切り〉か〈先を追わず〉がある行だけ 世界（先を追っていない）（印〈4 段で打ち切り〉は読む所の後に付く）を足した。
# 落とす行：13 列目の区分が classify と違い、13 列目に手の印（［…手で…］）が無い行。
#   許す 1 つ＝判定が〈消した〉で始まり 13 列目が〈無し：消した（錨の印のとおり）〉の行（名と機構が木に無いと台帳の印で読んだ行）。許した件数は印字する。
import csv, os, re, subprocess, sys, tempfile
HERE = os.path.dirname(os.path.abspath(__file__))
CAT = {'世界': '世界', '画面': '画面', '計器だけ': '計器（測る道具）', '無し': '無し', '判定できず': '未判定（錨なし）', '錨の名が木に無い': '未判定（錨なし）'}
CUT_AREA = '世界（先を追っていない）'
HAND = re.compile(r'［[^］]*手で[^］]*］')
GONE_USE = '無し：消した（錨の印のとおり）'

def derive(r):
    cat = CAT.get(r[3], '未判定（錨なし）')
    if r[3] == '世界' and '画面の操作の口から呼ぶ' in r[7]: return '世界（操作）'
    if r[3] == '世界' and ('打ち切り' in r[7] or '先を追わず' in r[7]): return CUT_AREA
    return cat

def check(repo, ref, md):
    tmp = tempfile.mkdtemp(prefix='crosscheck_', dir=os.environ.get('CROSSCHECK_TMP') or None)
    out = os.path.join(tmp, 'uses.tsv')
    p = subprocess.run([sys.executable, '-I', '-X', 'utf8', os.path.join(HERE, 'classify.py'), repo, out, ref, md], capture_output=True)
    if p.returncode != 0 or not os.path.exists(out):
        return [f'門10: classify の流し直しが失敗（{p.stderr.decode("utf-8", "replace")[-200:]}）'], []
    U = {r[0]: r for r in list(csv.reader(open(out, encoding='utf-8'), delimiter='\t'))[1:]}
    fails = []; n_rows = 0; n_hand = 0; n_gone = 0; n_diff = 0
    for l in open(md, 'rb').read().decode('utf-8').split('\n'):
        if not re.match(r'^\| S\d\d-', l): continue
        c = [x.strip() for x in l.strip().strip('|').split('|')]
        if len(c) != 13: continue
        n_rows += 1
        rid, judge, use = c[0], c[8], c[12]
        area = use.split('：')[0]
        d = derive(U[rid]) if rid in U else '（流し直しに無い）'
        if d == area: continue
        n_diff += 1
        if HAND.search(use): n_hand += 1; continue
        if judge.startswith('消した') and use.startswith(GONE_USE): n_gone += 1; continue
        fails.append(f'門10: {rid} の使う側〈{area}〉が classify の流し直し〈{d}〉と違う（［手で］の印が無い）')
    info = [f'門10: classify の流し直しとの突き合わせ 行 {n_rows}・区分が違う {n_diff}（手の印で許す {n_hand}・消した行を名指しで許す {n_gone}・落とす {len(fails)}）']
    return fails, info
