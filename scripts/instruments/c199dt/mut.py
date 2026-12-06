# (1669) c199dt の突然変異（使い捨ての木に当てる）。呼び方：python -I -X utf8 mut.py <木> <μ の名>
# 木は git checkout で元に戻してから当てる（mut.sh が戻す）。置き換えはバイトで読み書きし、1 か所だけ当たることを確かめる（Diplomacy.cs は CRLF）。
import sys

T = sys.argv[1]; M = sys.argv[2]
DIP = 'PriceOfBread.SimCore/Diplomacy.cs'
P08 = 'PriceOfBread.SimCore/Coefficients.p08_audit_soldiers.cs'
ROS = 'PriceOfBread.Tests/RetiredNameRosterTests.cs'
GET = 'Power? a = byId.GetValueOrDefault(hi), b = byId.GetValueOrDefault(lo);'

MUTS = {
    # 何も当てない（対照＝全て緑）
    'none': [],
    # μ1 表を引き違える（b を hi で引く）
    'mu1': [(DIP, GET, 'Power? a = byId.GetValueOrDefault(hi), b = byId.GetValueOrDefault(hi);')],
    # μ1s a と b の入れ替え（InDependency が両向きを見る＝等価の突然変異・緑の見込み＝記録だけ）
    'mu1s': [(DIP, GET, 'Power? a = byId.GetValueOrDefault(lo), b = byId.GetValueOrDefault(hi);')],
    # μ1b 遺恨の風化の Repl を鍵の上の番号だけで引く
    'mu1b': [(DIP, 'Repl((int)(gk >> 32)) + Repl((int)(uint)gk)', 'Repl((int)(gk >> 32)) + Repl((int)(gk >> 32))')],
    # μ2 消した名を SimCore へ 1 つ戻す（名簿の番人が赤になる見込み）
    'mu2': [(P08, '    public double NoblePrivilegeWeight = 2.0;', '    public double ProjectionUsesLand = 0.0;\n    public double NoblePrivilegeWeight = 2.0;')],
    # μ2s 名簿から 1 行（DeletedDt1669）を抜く（名簿は〈無いこと〉だけを見る＝緑の見込み＝記録だけ）
    'mu2s': [(ROS, r'        ("DeletedDt1669", new Regex(@"\b(ProjectionRuleMin|ProjectionUsesLand|OriginNations)\b"', r'        ("DeletedDt1669x", new Regex(@"\b(NoSuchNameDt1669)\b"')],
    # μ3 無い番号で例外（Repl を添字で引く）
    'mu3': [(DIP, 'var pw = byId.GetValueOrDefault(id);', 'var pw = byId[id];')],
    # μ3b 無い番号で例外（CannotDeclareWar を添字で引く）
    'mu3b': [(DIP, GET, 'Power? a = byId[hi], b = byId[lo];')],
    # μ4 後勝ち（TryAdd を代入へ）
    'mu4': [(DIP, 'foreach (var p in Powers) byId.TryAdd(p.Id, p);', 'foreach (var p in Powers) byId[p.Id] = p;')],
}

for f, old, new in MUTS[M]:
    p = T + '/' + f
    b = open(p, 'rb').read()
    crlf = b'\r\n' in b
    o = old.encode(); n = new.encode()
    if crlf: n = n.replace(b'\n', b'\r\n')
    assert b.count(o) == 1, (M, f, b.count(o))
    open(p, 'wb').write(b.replace(o, n))
print('applied', M)
