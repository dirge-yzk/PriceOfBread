# (2419) dp_read.py の畳みの使い回しの両側の確かめ：偽の生で、同じ表なら使い回す・表を測り直したら（時刻か大きさが替われば）畳み直す・印の無い古い畳みは畳み直す。通れば 0・違えば 1。
#   python -I -X utf8 check_stamp.py <作業フォルダ（空でよい）>
import importlib.util, json, os, shutil, sys
H = os.path.dirname(os.path.abspath(__file__)); sp = importlib.util.spec_from_file_location('dp_read', f'{H}/dp_read.py'); M = importlib.util.module_from_spec(sp); sp.loader.exec_module(M)
W = os.path.abspath(sys.argv[1]); T = f'{W}/check_stamp'; shutil.rmtree(T, ignore_errors=True); R = f'{T}/raw'; C = f'{T}/cache'; os.makedirs(R); os.makedirs(C)
def put(t, h, rows): open(f'{R}/{t}_s1.tsv', 'w', encoding='utf-8', newline='\n').write('\t'.join(h) + '\n' + ''.join('\t'.join(map(str, r)) + '\n' for r in rows))
put('nation', 'quarter nation populationK soldierK realGdpPerYear nominalGdpPerYear payRateBelowOneMonths'.split(), [(0, 'A', 1, 0, 1, 1, 0)])
put('popyear', 'year nation deathsFamineK'.split(), [(1783, 'A', 0)]); put('engineer', 'kind year nation row knownFlag'.split(), [])
put('mbilln', 'year nation quarters popK doctorK doctorCareQ healthcareQ capacityQ'.split(), [])
P = f'{C}/' + M.re.sub(r'[^A-Za-z0-9]+', '_', R) + '_s1.json'; OK = 0
def chk(n, got, want):
    global OK
    if got == want: print('通る ' + n)
    else: print(f'赤 {n}（{got}・期待 {want}）'); OK = 1
def sentinel(): o = json.load(open(P, encoding='utf-8')); o['last'] = -77; json.dump(o, open(P, 'w', encoding='utf-8'))
chk('1 度目は畳む', M.fold((R, 1, C))[1]['last'], 0)
sentinel(); chk('同じ表なら使い回す', M.fold((R, 1, C))[1]['last'], -77)
os.utime(f'{R}/nation_s1.tsv', (1900000000, 1900000000)); chk('表を測り直して時刻が替われば畳み直す', M.fold((R, 1, C))[1]['last'], 0)
sentinel(); put('popyear', 'year nation deathsFamineK'.split(), [(1783, 'A', 0), (1784, 'A', 0)]); chk('大きさが替われば畳み直す', M.fold((R, 1, C))[1]['last'], 0)
o = json.load(open(P, encoding='utf-8')); del o['stamp']; o['last'] = -77; json.dump(o, open(P, 'w', encoding='utf-8')); chk('印の無い古い畳みは畳み直す', M.fold((R, 1, C))[1]['last'], 0)
sys.exit(OK)
