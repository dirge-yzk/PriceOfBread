# 試験の書き換えの表 measurements/m2105_lb_testedits.tsv を作る（分類は下の手書きの表・塊は hunks.py が diff から出す）
import sys, re
sys.path.insert(0, 'scripts/instruments/c315zw')
import hunks as H
P = '★(749)'; R = '前提の置き換え'; B = '試験のバグ㊴'; X = '名簿の外'; S = '★(764)'  # (2108) 派生の表・静的な件数の写し
IN = '内'; OUT = '外'
# 塊の通し番号（hunks() の順）→ (区分, 名簿, 理由)
M8 = '(2102) 事前登録 8.'
C = {}
def put(ix, k, n, why):
    for i in ix: C[i] = (k, n, why)
put([0], B, OUT, '追記 4 (c)：画面の読み手 ProductionFlow.cs の手で写す式が作った量（Output×LastInputFill）になった＝試験のバグ・Assert の文と閾値は不変')
put([10], B, OUT, '追記 4 (c)：売上の分けの読み手 MadeOutput に合わせ盤の出来高に LastInputFill=1 を置く（D4・Assert 不変）')
put([14], B, IN, '種の選び直し 1792→1794（8. の規則・両方の木で緑の最小・規則の検査は不変）')
put([1,2], R, IN, M8+'：手で写す試験の読み手を作った量 MadeOutput へ（鉱脈の減り・Simulation の読み手と同じ）')
put([3,4,5,6,7,8,9,15,35,50], R, IN, M8+'：手で写す試験の手の式を Output から作った量 MadeOutput へ（発見・職の空き・受け取り・写しの P̂ の読み手と同じ）')
put([11], R, IN, M8+'：前提〈g0 が 2e3 を越える〉を〈g0×1e-11 が 1e-8 を越える〉へ（作った量で数えた国内総生産で起債が下がる）')
put([13,36], R, IN, M8+'：前提〈GovDebt が 2e3 を越える〉を〈起債前後の差が満額の 1 件の額と相対 1e-9〉へ（同じ補助を通る全試験）')
put([12], X, OUT, '廃止済みの値（工業化度・作者 12-09 ③）の読み手を消す向き：Assert〈TotalIndustrialization＞0.3〉を消し史実の桁の番人は記録の注へ（lb2 ab478c368 が main に入れた物・8. の名簿の内容〔台帳の行の数・作った量の読み手・番人の列〕のどれでもない）')
put([16], S, IN, '軌道の値の写し：T2 の徴兵の値 212.3397831150383→213.6907468215899（線の木の実測の取り直し・式は不変）')
put([17], R, IN, '作った量の読み手（lb2 500296ff3・G1G2 の歩きを作った量へ）＝8. の〈作った量の読み手〉')
put([18,40,59], S, IN, '静的な件数の番人★(764)：台帳の最後の行 NonSeatPoolScans→ProduceAtClearingScans（行 49→54・2061 の予言どおり）')
put([19], R, IN, M8+'：TE1 の対照〈不動点が正の国が 45 以上〉を〈正の国の全てで容量が不動点と相対 1e-12〉＋〈0 の国の成約量も 0〉へ')
put([20], R, IN, M8+'：U1 の前提〈ub−ua が 0.03 以上〉を〈L_c が 0.03 以上〉かつ〈ub が ua より大きい〉へ')
put([21,22,23,31], R, IN, '㉜の改め（c303lb 2061）：番人の列の数 18→cN・G3（w1 の列）を列ごと消す＝旧の規則（作った＝計画）の番人')
put([24,25,26,27,28,29,30], R, IN, '㉜の改め（c303lb 2061）：G1 を〈作り過ぎ＝1−√r0〉から〈作った量＝計画×届いた比・作り過ぎ 0〉へ書き換え（保存的な性質＝足りない投入 0）')
put([32,33,34], R, IN, '㉜の改め（c303lb 2061）：G8 を〈足りない投入＞0〉から〈1 回目の配り率で作る・足りない投入 0〉へ書き換え')
put([37,38,39,41,42,43,44,45], R, IN, '㉜の改め（c303lb 2061）：UnionBargaining.Prepare の引数に作った量の配列を足す（Assert は不変）')
put([46,47,48,49], R, IN, '㉜の改め（c303lb 2061）：T3 の望む在庫＝目標×(1−州の傷み)（線 B の B9）・名と注の改め')
put([51,52,53,54,56,57], P, IN, '計算量の宣言の表の値の取り直し')
put([58], P, IN, '計算量の宣言の表：TransportBuyScans の取り直し＋線 B の新しい行 5 つ（c303lb 2061 の 1 種 40 四半期の実測・HouseholdReserveItems は後で d0876d3ad が取り直し）')
put([55], P, IN, '計算量の宣言の表の値の取り直し・c303lb(2061) の 1 種 40 四半期の実測のまま＝(2103) ⑧ の〈線の木の実測へ取り直した 10 名〉の外の 3 名（後の波で 524 四半期の実測と突き合わせる候補）')
def one(s, n=150):
    s = s.replace('\t', ' ').replace('\r', '').strip()
    return s if len(s) <= n else s[:n] + '…'
def ledger_names(h):
    return sorted(set(re.findall(r'CostLedger\.(\w+)', ' '.join(h['minus'] + h['plus']))))
if __name__ == '__main__':
    rng = H.git('log', '--format=%h', f'{H.A}..{H.B}').split()
    hs = H.hunks(); out = []
    assert len(hs) == 60 and set(C) == set(range(60)), (len(hs), set(range(60)) - set(C))
    for i, h in enumerate(hs):
        s, n = h['new'], max(h['nn'], 1); cm = set()
        if h['nn'] > 0:
            for l in H.git('blame', '-l', '-L', f'{s},{s+n-1}', H.B, '--', h['file']).split('\n'):
                c = l[:9].lstrip('^')
                if c and any(r.startswith(c[:8]) for r in rng): cm.add(c[:9])
        k, nm, why = C[i]
        if i in (51,52,53,54,56,57,58): why += '（' + '・'.join(ledger_names(h)) + '）'
        key = f"{h['file'].split('/')[-1]}:{h['new']}"
        out.append([key, H.method_at(h['file'], h['new']), one(' ⏎ '.join(h['minus'])), one(' ⏎ '.join(h['plus'])), k, nm, ','.join(sorted(cm)) or '-', why])
    hdr = ['ファイル:行(新)', '試験名', '前', '後', '区分', '事前登録の名簿', '入れたコミット', '理由']
    with open(sys.argv[1], 'wb') as f:
        f.write(('\n'.join('\t'.join(r) for r in [hdr] + out) + '\n').encode('utf8'))
    print(len(out), 'rows')
