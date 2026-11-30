# (1054) prune.py の自己試験：使い捨ての写しの表（D:/PoB_work/c100dv_work/selftest）で、門 G1〜G4 と突然変異 M1〜M6 を回す。
#   python -X utf8 -I prune_selftest.py        ＝正しい実装で全て緑・各突然変異で赤（赤になれば 〈赤を確認〉）。終了コード 0＝全部期待どおり。
# 期待値は試験の中のリテラルのバイト列から hashlib で独立に作る（prune.py の関数で作らない）。
# (1469)：E:/PoB_work が無い機械では E: の実物の組を〈飛ばした〉と書いて赤にしない（字の形の確かめは回す）。
#   POB_SELFTEST_EROOT=<無いフォルダ> を渡すと、E: がある機械でも同じ道を回せる（実物の置き場 EWORK は変えない）。
# (1475)：実物の組を回すのは〈EROOT がある かつ EWORK の根 E:/PoB_work がある〉時だけ。どちらかが無ければ EWORK に触れない（作らない・消さない）。
#   飛ばす道の回では突然変異 ME（飛ばす条件でも実物の組を作る）も回し、番人〈飛ばす条件なのに EWORK がある〉の赤を確かめる。
# (1481)：飛ばす条件は頭で 1 回だけ決める（E_SKIP）。EWORK の根 EBASE が無い道の ME は、EBASE と EWORK を一時の根 ME_SUB へ差し替えて回す（本物の E: に根を作らない）。
#   POB_SELFTEST_EBASE=<無いフォルダ> を渡すと、EBASE が無い機械の道を E: がある機械で回せる（EWORK はその下・EROOT も渡さなければ同じ）。この回でだけ MS1・MS2 も回す。
import sys, os, shutil, hashlib, subprocess, importlib.util

HERE = os.path.dirname(os.path.abspath(__file__))
WORK = 'D:/PoB_work/c101sel_work/selftest'
ALLOW = 'c101sel_work'
EBASE_REAL = 'E:/PoB_work'
EBASE = os.environ.get('POB_SELFTEST_EBASE') or EBASE_REAL   # (1475) EWORK の根（無ければ作らない）・(1481) 口は〈無いフォルダ〉だけを受ける
EWORK = EBASE + '/c101sel_work/selftest_e'      # (1461) E: の側の使い捨て（E:/PoB_work がある時だけ実物を置く）
EROOT = os.environ.get('POB_SELFTEST_EROOT') or EBASE   # (1469) あるかどうかを見るフォルダ
ME_SUB = os.path.dirname(WORK) + '/me_ebase'    # (1481) EBASE が無い道の ME が使う一時の根（selftest の使い捨ての置き場の下）
FORCE_E = False                                 # (1475) 突然変異 ME の差し替え点（飛ばす条件でも実物の組を作る）
NOTES = []                                      # (1469) 飛ばした組（最後に 1 回だけ書く）


def e_probe(): return not (os.path.isdir(EROOT) and os.path.isdir(EBASE))


E_SKIP = e_probe()                              # (1481) 頭で 1 回だけ決める（途中で根ができても変えない）
DYN_SKIP = False                                # (1481) 突然変異 MS2 の差し替え点（毎回見直す＝(1475) の形）


def e_skip():
    """E: の実物の組を飛ばす条件（EROOT か EWORK の根が無い）。"""
    return e_probe() if DYN_SKIP else E_SKIP


def e_real(): return FORCE_E or not e_skip()


def load(path, name):
    spec = importlib.util.spec_from_file_location(name, path)
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m); return m


def load_prune(): return load(os.path.join(HERE, 'prune.py'), 'prune')


HDR = b'q\tn\ta\tb'
ROWS = [b'1\tx\t10\t20', b'2\ty\t11\t21', b'3\tz\t12\t22']


def crlf(rows, hdr=HDR): return b'\r\n'.join([hdr] + rows) + b'\r\n'
def lf(rows, hdr=HDR): return b'\n'.join([hdr] + rows) + b'\n'
def sha(b): return hashlib.sha1(b).hexdigest()


def rm_junction(p):
    if os.path.isdir(p) and (os.path.islink(p) or (hasattr(os.path, 'isjunction') and os.path.isjunction(p))): os.rmdir(p)


def cleanup():
    rm_junction(os.path.join(WORK, 'jt', 'ins'))
    shutil.rmtree(WORK, ignore_errors=True)
    try: os.rmdir(os.path.dirname(WORK))        # (1475) 空の時だけ消える（D: の側も空の親を残さない）
    except OSError: pass
    if not e_real(): return
    shutil.rmtree(EWORK, ignore_errors=True)
    try: os.rmdir(os.path.dirname(EWORK))       # 空の時だけ消える（他の物があれば残す）
    except OSError: pass


def build():
    """基準（CRLF）と腕の ins を作る。c100dv_work の下（許可された場所）。"""
    cleanup()
    base = os.path.join(WORK, 'base'); ins = os.path.join(WORK, 'out_ib_10', 'ins')
    os.makedirs(base); os.makedirs(ins)
    w = lambda d, n, b: open(os.path.join(d, n), 'wb').write(b)
    w(base, 'same_s1.tsv', crlf(ROWS)); w(ins, 'same_s1.tsv', crlf(ROWS))                                  # 生が一致（消える）
    w(base, 'lfonly_s1.tsv', crlf(ROWS)); w(ins, 'lfonly_s1.tsv', lf(ROWS))                               # 行末だけ違う（LF にそろえれば一致＝生は違う＝残る）
    w(base, 'diff_s1.tsv', crlf(ROWS)); w(ins, 'diff_s1.tsv', crlf(ROWS[:2] + [b'3\tz\t12\t23']))          # 最後の列の 1 バイトだけ違う（残る）
    w(base, 'grown_s1.tsv', crlf(ROWS)); w(ins, 'grown_s1.tsv', crlf([r + b'\tq' for r in ROWS], HDR + b'\tc'))  # 列が増えた（残る）
    w(ins, 'added_s1.tsv', crlf(ROWS))                                                                    # 基準に無い（残る）
    w(base, 'known_s1.tsv', crlf(ROWS)); w(ins, 'known_s1.tsv', crlf(ROWS))                               # 宣言（残る）
    w(base, 'cearn_s1.tsv', crlf(ROWS)); w(ins, 'cearn_s1.tsv', crlf(ROWS))                               # 重い表（--heavy のときだけ消える）
    w(base, 'pre_s1.tsv', crlf(ROWS)); w(ins, 'pre_s1.tsv', crlf(ROWS))                                   # 先頭の列の記録（4 列）
    open(os.path.join(WORK, 'spec.tsv'), 'w', encoding='utf-8').write('pre_s1.tsv\t4\tx\n')
    return base, ins


def names(ins): return sorted(os.listdir(ins))


def run(m, ins, base, verdict, heavy=False, heavy_keep='', copy=True):
    vf = os.path.join(WORK, 'check_out.txt')
    open(vf, 'w', encoding='utf-8').write('=== x ===\n' + (verdict + '\n' if verdict else '') + '成績表を残した\n')
    a = {'pos': [ins, base], 'verdict-file': vf, 'manifest': os.path.join(WORK, 'man.tsv'), 'pre-spec': os.path.join(WORK, 'spec.tsv'),
         'deleted': os.path.join(WORK, 'del.txt'), 'keep-prefix': 'known_s,', 'heavy-keep': heavy_keep, 'allow': ALLOW}
    if copy: a['copy-to'] = os.path.join(WORK, 'meas', 'ident_x_manifest.tsv')
    if heavy: a['heavy'] = True
    return m.cmd_prune(a)


def mkjunction(link, target):
    os.makedirs(os.path.dirname(link), exist_ok=True)
    r = subprocess.run(['cmd', '/c', 'mklink', '/J', link.replace('/', '\\'), target.replace('/', '\\')], capture_output=True)
    return r.returncode == 0


def forms(p):
    """同じ場所の 3 つの書き方：/d/…・D:/…・D:\\…"""
    q = p.replace('\\', '/')
    L = q[0].upper() if ':/' in q else q[1].upper()     # (1461) ドライブの字は渡されたパスのまま（E: も同じ 3 つの形）
    d = L + ':/' + q.split(':/', 1)[1] if ':/' in q else L + ':' + q[2:]
    return ['/' + L.lower() + '/' + d[3:], d, d.replace('/', '\\')]


def scenario(m, ck):
    """失敗の理由の一覧を返す（空＝緑）。ck＝ident_check のモジュール。"""
    bad = []
    base, ins = build()
    # M1・M2：判定が 恒等 でないときは何も消えない（未了・不一致・無し）
    for v in ('判定: 未了', '判定: 不一致', ''):
        before = names(ins); run(m, ins, base, v)
        if names(ins) != before: bad.append(f'G：判定が「{v or "無し"}」なのに消えた')
    # (1061) M7：--allow を渡さない呼びは、判定が恒等でも何も消さず 2 で拒む（旧の既定の作業フォルダで通さない）
    vf0 = os.path.join(WORK, 'check_out.txt'); open(vf0, 'w', encoding='utf-8').write('=== x ===' + chr(10) + '判定: 恒等' + chr(10))
    before = names(ins)
    rc0 = m.cmd_prune({'pos': [ins, base], 'verdict-file': vf0, 'manifest': os.path.join(WORK, 'man0.tsv')})
    if rc0 != 2 or names(ins) != before: bad.append(f'M7：--allow が無い呼びが拒まれない（rc={rc0}）')
    # 恒等のとき
    run(m, ins, base, '判定: 恒等')
    left = names(ins)
    want_left = ['added_s1.tsv', 'cearn_s1.tsv', 'diff_s1.tsv', 'grown_s1.tsv', 'known_s1.tsv', 'lfonly_s1.tsv']
    if 'same_s1.tsv' in left: bad.append('G1：生が一致した表が消えていない')
    if 'pre_s1.tsv' in left: bad.append('G1：生が一致した表（先頭の列の記録つき）が消えていない')
    if 'lfonly_s1.tsv' not in left: bad.append('M3：行末だけ違う表（生は違う）が消えた')
    if 'diff_s1.tsv' not in left: bad.append('G2：最後の列の 1 バイトが違う表が消えた')
    for n in ('grown_s1.tsv', 'added_s1.tsv', 'cearn_s1.tsv'):
        if n not in left: bad.append(f'G2：残すべき表 {n} が消えた')
    if 'known_s1.tsv' not in left: bad.append('M4：揺れ・宣言の表が消えた')
    if left != want_left: bad.append(f'残り {left} ≠ {want_left}')
    # manifest の sha1 を、リテラルから独立に作った期待値と比べる
    man = {l.split('\t')[0]: l.rstrip('\n').split('\t') for l in open(os.path.join(WORK, 'man.tsv'), encoding='utf-8') if not l.startswith('#')}
    s = man.get('lfonly_s1.tsv', [''] * 8)
    if s[2] != sha(lf(ROWS)) or s[3] != sha(lf(ROWS)) or s[6] != '(大きさが違う)': bad.append('記録：lfonly の生・LF の sha1 と基準の欄（大きさが違う）が期待と違う')
    s = man.get('same_s1.tsv', [''] * 8)
    if s[2] != sha(crlf(ROWS)) or s[3] != sha(lf(ROWS)): bad.append('記録：same の生の sha1 か LF の sha1 が期待と違う')
    s = man.get('pre_s1.tsv', [''] * 8)
    if s[4] != '4' or s[5] != sha(lf(ROWS)): bad.append('記録：先頭の列（--pre-spec の 4 列）の sha1 が期待と違う')
    g = man.get('grown_s1.tsv', [''] * 8)
    if g[4] != '4' or g[5] != sha(lf(ROWS)): bad.append('記録：列が増えた表の先頭の列の sha1 が期待と違う')
    # M6：measurements の写し
    cp = os.path.join(WORK, 'meas', 'ident_x_manifest.tsv')
    if not os.path.isfile(cp) or open(cp, 'rb').read() != open(os.path.join(WORK, 'man.tsv'), 'rb').read(): bad.append('M6：manifest の写し（--copy-to）が無いか違う')
    # 重い表：--heavy のときだけ・名指しは残る
    base, ins = build(); run(m, ins, base, '判定: 恒等', heavy=True)
    if 'cearn_s1.tsv' in names(ins): bad.append('重い表が --heavy で消えない')
    base, ins = build(); run(m, ins, base, '判定: 恒等', heavy=True, heavy_keep='cearn_s')
    if 'cearn_s1.tsv' not in names(ins): bad.append('重い表が HEAVY_KEEP の名指しでも消えた')
    # G4：刈った後の再 check（ident_check.cmp_ins）が刈った表を不問にする。manifest が無い・sha1 が壊れていれば不問にしない
    base, ins = build(); run(m, ins, base, '判定: 恒等', heavy=True)
    mp = os.path.join(WORK, 'prune_manifest.tsv')
    shutil.copyfile(os.path.join(WORK, 'man.tsv'), mp)

    def recheck():
        ck.FAILS.clear(); ck.MISSING.clear()
        ck.cmp_ins(ins, base, {}, [], ['added_s1'], ['grown_s1'], (), ())
        return len(ck.FAILS) + len(ck.MISSING)
    ck.say = lambda *_a, **_k: None
    n0 = recheck()
    os.remove(mp); n_none = recheck()
    if not n_none > n0: bad.append(f'G4：manifest が無いのに刈った表が不問のまま（{n0} 対 {n_none}）')
    t = open(os.path.join(WORK, 'man.tsv'), encoding='utf-8').read().replace(sha(crlf(ROWS)), '0' * 40)
    open(mp, 'w', encoding='utf-8', newline='').write(t)
    if not recheck() > n0: bad.append('G4：manifest の sha1 が壊れているのに再 check が通った')
    # G3：リンク・保護された場所・ins/ の外は拒まれ、中身は無傷（3 つの書き方の全て）
    kd = WORK + '/keep_dummy'
    os.makedirs(kd, exist_ok=True); open(kd + '/t_s1.tsv', 'wb').write(crlf(ROWS))
    bd = os.path.join(WORK, 'base2'); os.makedirs(bd, exist_ok=True); open(bd + '/t_s1.tsv', 'wb').write(crlf(ROWS))
    vf = os.path.join(WORK, 'check_out.txt'); open(vf, 'w', encoding='utf-8').write('判定: 恒等\n')
    for f in forms(kd):
        rc = m.cmd_prune({'pos': [f, bd], 'verdict-file': vf, 'manifest': os.path.join(WORK, 'm2.tsv'), 'allow': ALLOW})
        if rc == 0 or not os.path.exists(kd + '/t_s1.tsv'): bad.append(f'G3：keep_* が {f} の形で拒まれず消えた')
    jl = WORK + '/jt/ins'
    if not mkjunction(jl, kd): bad.append('試験の準備：ジャンクションが作れない')
    else:
        for f in forms(jl):
            rc = m.cmd_prune({'pos': [f, bd], 'verdict-file': vf, 'manifest': os.path.join(WORK, 'm2.tsv'), 'allow': ALLOW})
            if rc == 0 or not os.path.exists(kd + '/t_s1.tsv'): bad.append(f'G3：ジャンクション経由が {f} の形で拒まれず消えた')
            if m.guard(f, allow=[ALLOW]) is None: bad.append(f'G3：guard がジャンクション {f} を通した')
        rm_junction(jl)
    for p in ('/d/PoB_work/keep_1053/base_ins', 'D:/PoB_work/keep_1053/base_ins', 'D:\\PoB_work\\keep_1053\\base_ins', '/d/PoB_work/wt_c100dv/x/ins',
              '/d/PoB_work/c100mx_work/out_ib_10/ins', '/d/PoB_work/ident_other/out_ib_10/ins', '/c/x/ins', '/d/PoB_work/c100dv_work/selftest/out_ib_10'):
        if m.guard(p, allow=[ALLOW]) is None: bad.append(f'G3：guard が {p} を通した')
    for f in forms(WORK + '/out_ib_10/ins'):
        if m.guard(f, allow=[ALLOW]) is not None: bad.append(f'guard が許す場所を {f} の形で拒んだ')
    # (1461) E:/PoB_work：許すのは <--allow の名>/…/ins だけ。keep_*・wt_*・基準の生・ins の外・根そのもの・E:/PoB_archive・E: の他のフォルダは拒む
    for f in forms(EBASE_REAL + '/c101sel_work/selftest_e/out_ib_10/ins'):     # (1481) 字の形の確かめは本物の E: の字で（口や ME の差し替えに依らない）
        if m.guard(f, allow=[ALLOW]) is not None: bad.append(f'E：guard が許す場所を {f} の形で拒んだ')
    for p in ('/e/PoB_work/keep_1454/n1/ins', 'E:/PoB_work/keep_1454/n1/ins', 'E:\\PoB_work\\keep_1454\\n1\\ins',
              '/e/PoB_work/c101sel_work/keep_x/out/ins', '/e/PoB_work/c101sel_work/wt_x/ins', '/e/PoB_work/c101sel_work/x/base_ins',
              '/e/PoB_work/wt_x/out/ins', '/e/PoB_work/reads_1128/out/ins', '/e/PoB_work/ident_other/out_ib_10/ins',
              '/e/PoB_work/c101sel_work/selftest_e/out_ib_10', '/e/PoB_work', 'E:/PoB_work/',
              '/e/PoB_archive/c101sel_work/out/ins', 'E:/PoB_archive/c101sel_work/out/ins', 'E:\\PoB_archive\\c101sel_work\\out\\ins',
              '/e/PoB_work2/c101sel_work/out/ins', '/e/c101sel_work/out/ins', '/e/Games/c101sel_work/out/ins', '/f/PoB_work/c101sel_work/out/ins'):
        if m.guard(p, allow=[ALLOW]) is None: bad.append(f'E：guard が {p} を通した')
    for p in ('/e/PoB_work/keep_1454/n1/ins', '/d/PoB_work/keep_1454/n1/ins'):   # --allow に keep_* の名を渡されても拒む
        if m.guard(p, allow=['keep_1454']) is None: bad.append(f'E：--allow keep_1454 で guard が {p} を通した')
    if m.guard('/e/PoB_archive/out/ins', allow=['PoB_archive', 'out']) is None: bad.append('E：--allow に PoB_archive を渡すと guard が E:/PoB_archive を通した')
    # (1469) 保護の名の表：読むだけの置き場は、--allow にその名を渡されても、D: でも E: でも、許した作業フォルダの下の段でも拒む
    # (1475) 残りの 3 つ（branch_backup・pob_play・base_ins）も同じ形で見る（名はここのリテラル＝prune.py の表から作らない）
    for nm in ('reads_1128', 'spd_1128', 'spare_1126', 'branch_backup', 'pob_play', 'base_ins'):
        for p in ('/d/PoB_work/' + nm + '/out/ins', 'E:/PoB_work/' + nm + '/out/ins', 'D:\\PoB_work\\' + nm.upper() + '\\out\\ins',
                  '/d/PoB_work/c101sel_work/' + nm + '/ins', '/e/PoB_work/c101sel_work/x/' + nm + '/ins'):
            if m.guard(p, allow=[nm, ALLOW]) is None: bad.append(f'保護の名：--allow {nm} で guard が {p} を通した')
    if e_real():     # 実物：生が一致した表だけ消える・同じ場所の keep_dummy は拒まれて無傷
        eb = EWORK + '/base'; ei = EWORK + '/out_ib_10/ins'; ek = EWORK + '/keep_dummy/ins'
        shutil.rmtree(EWORK, ignore_errors=True)
        for d_ in (eb, ei, ek): os.makedirs(d_, exist_ok=True)
        for d_, n, b in ((eb, 'same_s1.tsv', crlf(ROWS)), (ei, 'same_s1.tsv', crlf(ROWS)), (eb, 'diff_s1.tsv', crlf(ROWS)),
                         (ei, 'diff_s1.tsv', crlf(ROWS[:2] + [b'3\tz\t12\t23'])), (ek, 't_s1.tsv', crlf(ROWS))):
            open(d_ + '/' + n, 'wb').write(b)
        evf = EWORK + '/check_out.txt'; open(evf, 'w', encoding='utf-8').write('判定: 恒等' + chr(10))
        rc = m.cmd_prune({'pos': [ei, eb], 'verdict-file': evf, 'manifest': EWORK + '/man.tsv', 'allow': ALLOW})
        if rc != 0 or names(ei) != ['diff_s1.tsv']: bad.append(f'E：実物の刈り込みが期待と違う（rc={rc}・残り {names(ei)}）')
        for f in forms(ek):
            rc = m.cmd_prune({'pos': [f, eb], 'verdict-file': evf, 'manifest': EWORK + '/m2.tsv', 'allow': ALLOW})
            if rc == 0 or not os.path.exists(ek + '/t_s1.tsv'): bad.append(f'E：keep_* が {f} の形で拒まれず消えた')
    else:
        t = f'飛ばした：E: の実物の組（{EROOT if not os.path.isdir(EROOT) else EBASE} が無い＝刈り込みと keep_* の拒みを実物では回していない・字の形の確かめは回した・EWORK は作っていない）'
        if t not in NOTES: NOTES.append(t)
    # 包む／解く
    d = os.path.join(WORK, 'packme'); os.makedirs(d, exist_ok=True); open(d + '/a.tsv', 'wb').write(crlf(ROWS))
    if m.cmd_pack({'pos': [d], 'rm': True, 'allow': ALLOW}) != 0 or os.path.exists(d): bad.append('pack が失敗した')
    if m.cmd_unpack({'pos': [d + '.tar.gz', os.path.join(WORK, 'unp')], 'allow': ALLOW}) != 0 or open(os.path.join(WORK, 'unp', 'packme', 'a.tsv'), 'rb').read() != crlf(ROWS):
        bad.append('unpack の往復が合わない')
    if e_skip() and os.path.exists(EWORK): bad.append(f'飛ばす条件なのに EWORK がある（{EWORK}）')   # (1475)
    return bad


def mutate(name):
    m = load_prune()
    if name == 'M1': m.VERDICT_GATE = False              # 判定の前に刈る
    elif name == 'M2': m.ONLY_IDENT = False               # 不一致でも刈る
    elif name == 'M3': m.RAW_KEY = False                  # LF にそろえた sha1 で消す
    elif name == 'M4': m.KEEP_FLAKY = False               # 揺れの表を消す
    elif name == 'M5': m.CAN_REALPATH = False; m.GUARD_NATIVE = lambda p: p   # /d/ の形・リンクの拒みを外す（元の c99dv の形）
    elif name == 'M6': m.COPY_TO = False                  # --copy-to を落とす
    elif name == 'M7': m.REQUIRE_ALLOW = False; m.DEFAULT_ALLOW = (ALLOW,)   # --allow を省いても旧の既定で通す
    elif name == 'M8':                                    # (1461) μ1・(1469)：E: の根では保護の名を見ない（本体に E: だけの枝は無い＝ここで関数を差し替える）
        orig = m.protected_part; m.protected_part = lambda root, x: (not root.startswith('/e/')) and orig(root, x)
    elif name == 'M9': m.ROOTS = m.ROOTS + ['/e/pob_archive']   # (1461) μ2：E:/PoB_archive を根に足す
    elif name == 'M10': m.PROTECT_EXACT = tuple(x for x in m.PROTECT_EXACT if x != 'spare_1126')   # (1469) 保護の名から spare_1126 を外す
    elif name == 'M11': m.PROTECT_EXACT = tuple(x for x in m.PROTECT_EXACT if x not in ('reads_1128', 'spd_1128'))   # (1469) reads_1128・spd_1128 を外す
    elif name == 'M12': m.PROTECT_EXACT = tuple(x for x in m.PROTECT_EXACT if x != 'branch_backup')   # (1475) 残りの 3 つを 1 つずつ外す
    elif name == 'M13': m.PROTECT_EXACT = tuple(x for x in m.PROTECT_EXACT if x != 'pob_play')
    elif name == 'M14': m.PROTECT_EXACT = tuple(x for x in m.PROTECT_EXACT if x != 'base_ins')
    return m


def run_me(ck, sub=True):
    """(1481) ME を 1 回回す。EBASE が無ければ（sub の時）一時の根へ差し替える。戻り＝(失敗の一覧か OSError, 本物の EBASE ができたか)。"""
    global EBASE, EWORK, FORCE_E
    real = (EBASE, EWORK); had_base = os.path.isdir(EBASE); use_sub = sub and not had_base
    if use_sub: EBASE = ME_SUB; EWORK = ME_SUB + '/c101sel_work/selftest_e'
    FORCE_E = True
    try: r = scenario(load_prune(), ck)
    except OSError as e: r = e
    cleanup(); FORCE_E = False
    if use_sub:
        shutil.rmtree(ME_SUB, ignore_errors=True)
        try: os.rmdir(os.path.dirname(WORK))
        except OSError: pass
    EBASE, EWORK = real
    made = (not had_base) and os.path.isdir(EBASE)
    if made:
        try: os.rmdir(EBASE)                    # ME が作った空の根だけ
        except OSError: pass
    return r, made


if __name__ == '__main__':
    ok = True
    if EBASE != EBASE_REAL and os.path.exists(EBASE): print(f'POB_SELFTEST_EBASE は無いフォルダだけを受ける（{EBASE} がある）'); sys.exit(2)
    ck = load(os.path.join(HERE, '..', 'ident', 'ident_check.py'), 'ident_check')
    g = scenario(load_prune(), ck)
    print('正しい実装：' + ('緑' if not g else '赤 ' + '; '.join(g))); ok &= not g
    for n, desc in (('M1', '判定の前に刈る'), ('M2', '不一致でも刈る'), ('M3', 'LF にそろえた sha1 で消す'), ('M4', '揺れの表を消す'),
                    ('M5', '/d/ の形・リンクの拒みを外す'), ('M6', '--copy-to を落とす'), ('M7', '--allow を省いて通す'),
                    ('M8', 'E: の keep_*・wt_* を許す（protected_part を差し替える）'), ('M9', 'E:/PoB_archive を根に足す'),
                    ('M10', '保護の名から spare_1126 を外す'), ('M11', '保護の名から reads_1128・spd_1128 を外す'),
                    ('M12', '保護の名から branch_backup を外す'), ('M13', '保護の名から pob_play を外す'), ('M14', '保護の名から base_ins を外す')):
        r = scenario(mutate(n), ck)
        print(f'{n} {desc}：' + ('赤を確認（' + str(len(r)) + ' 件）← ' + r[0] if r else '緑のまま（穴）')); ok &= bool(r)
    cleanup()
    if e_skip():     # (1475) ME：飛ばす道の回でだけ回す。EWORK（と一時の根）が前から無い時だけ作らせ、作った物だけを消す
        if os.path.exists(EWORK) or os.path.exists(ME_SUB): print('ME：回さない（EWORK か一時の根が前からある＝触らない）'); ok = False
        else:
            r, made = run_me(ck)
            if isinstance(r, OSError): print(f'ME：飛ばした（E: に作れない＝{type(r).__name__}）')
            else:
                hit = [x for x in r if 'EWORK がある' in x]
                print('ME 飛ばす条件でも E: の実物の組を作る：' + ('赤を確認（' + str(len(r)) + ' 件）← ' + hit[0] if hit else '緑のまま（穴）')); ok &= bool(hit)
            if made: print(f'ME：EWORK の根ができた（{EBASE}＝差し替えが外れている）'); ok = False
            if os.path.exists(EWORK): print('ME：片付けの後も EWORK が残った'); ok = False
            if EBASE != EBASE_REAL and EROOT == EBASE:     # (1481) MS1・MS2：本物の E: に根を作らせない回でだけ
                r, made = run_me(ck, sub=False)
                print('MS1 EBASE が無い道で差し替えを外す：' + (f'赤を確認 ← EWORK の根ができた（{EBASE}）' if made else '緑のまま（穴）')); ok &= made
                DYN_SKIP = True; r, made = run_me(ck, sub=False); DYN_SKIP = False
                fake = not isinstance(r, OSError) and not [x for x in r if 'EWORK がある' in x]
                print('MS2 差し替えを外し、飛ばす条件を毎回見直す形へ戻す：' + ('赤を確認 ← 偽の赤が戻った（番人〈EWORK がある〉が黙る＝ME が緑のまま）' if fake else '緑のまま（穴）')); ok &= fake
            else: print('MS1・MS2：回さない（POB_SELFTEST_EBASE=<無いフォルダ> の回でだけ回す＝本物の E: に根を作らせない）')
            if os.path.exists(EBASE if EBASE != EBASE_REAL else EWORK): print('ME：片付けの後も残った物がある'); ok = False
    for t in NOTES: print(t)
    sys.exit(0 if ok else 1)
