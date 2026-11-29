# (1458) c157sl 腕 B の記録の読み手（門にしない）：移民制限法の段の動きと越境の移民の和を、腕と基線で同じ数え方で並べる。
# 読む表：lawstep_s（axis=ImmigrationRestriction の行・0 Open・1 Selective・2 Closed）と xmig_s（越境の組×四半期）。エンジンの関数は呼ばない。
# 数える物：上げと下げの数（書き手の別 writerCode ごと）・国ごとに Selective と Closed へ初めて進んだ年・Selective へ入って 2 四半期以内に Closed の件数・
#   Closed から開いた件（道＝writerCode）・米の 1850〜1913 年の越境の受け入れ（千人・他国から）と米の法が Open 以外になった種・越境の移民の和。
# 使い方：python sl_read.py <腕の生> <基線の生> [種の数=10]
import sys, os, collections

AX = "ImmigrationRestriction"
US = "アメリカ"

def read_side(d, nseed):
    res = {}
    for s in range(1, nseed + 1):
        ls = os.path.join(d, f"lawstep_s{s}.tsv"); xm = os.path.join(d, f"xmig_s{s}.tsv")
        r = {"up": collections.Counter(), "down": collections.Counter(), "firstSel": {}, "firstClo": {},
             "selToClo2": 0, "openFromClo": collections.Counter(), "usNonOpen": False, "usIn": None, "xmigSum": None, "ok": True}
        if not os.path.exists(ls): r["ok"] = False; res[s] = r; continue
        lastEnterSel = {}
        with open(ls, encoding="utf-8") as f:
            h = f.readline().rstrip("\n").split("\t"); ix = {k: i for i, k in enumerate(h)}
            for line in f:
                c = line.rstrip("\n").split("\t")
                if c[ix["axis"]] != AX: continue
                q = int(c[ix["quarter"]]); y = int(c[ix["year"]]); n = c[ix["nation"]]
                a = int(c[ix["fromStage"]]); b = int(c[ix["toStage"]]); w = c[ix["writerCode"]]
                if b > a:
                    r["up"][w] += 1
                    if b == 1: r["firstSel"].setdefault(n, y); lastEnterSel[n] = q
                    if b == 2:
                        r["firstClo"].setdefault(n, y)
                        if a == 1 and n in lastEnterSel and q - lastEnterSel[n] <= 2: r["selToClo2"] += 1
                    if n == US and b >= 1 and 1850 <= y <= 1913: r["usNonOpen"] = True
                else:
                    r["down"][w] += 1
                    if a == 2: r["openFromClo"][w] += 1
        if os.path.exists(xm):
            us = 0.0; tot = 0.0
            with open(xm, encoding="utf-8") as f:
                h = f.readline().rstrip("\n").split("\t"); ix = {k: i for i, k in enumerate(h)}
                for line in f:
                    c = line.rstrip("\n").split("\t")
                    v = float(c[ix["movedKPerQuarter"]]); tot += v
                    q = int(c[ix["quarter"]]); y = 1783 + q // 4
                    if c[ix["toNation"]] == US and c[ix["fromNation"]] != US and 1850 <= y <= 1913: us += v
            r["usIn"] = us; r["xmigSum"] = tot
        res[s] = r
    return res

def summ(name, res):
    out = []
    up = collections.Counter(); dn = collections.Counter(); oc = collections.Counter()
    nsel = ncl = s2 = 0; usno = 0; usz = 0; usv = []; xs = []
    for s, r in sorted(res.items()):
        if not r["ok"]: out.append(f"  {name} s{s} 表が無い"); continue
        up += r["up"]; dn += r["down"]; oc += r["openFromClo"]
        nsel += len(r["firstSel"]); ncl += len(r["firstClo"]); s2 += r["selToClo2"]; usno += r["usNonOpen"]
        if r["usIn"] is not None:
            usv.append(r["usIn"]); xs.append(r["xmigSum"]); usz += (r["usIn"] <= 0)
        out.append(f"  {name} s{s}：上げ {sum(r['up'].values())}・下げ {sum(r['down'].values())}・Selective へ {len(r['firstSel'])} 国・Closed へ {len(r['firstClo'])} 国・"
                   f"Selective から 2 四半期以内に Closed {r['selToClo2']}・Closed から開いた {sum(r['openFromClo'].values())}"
                   f"{'（道 ' + dict(r['openFromClo']).__repr__() + '）' if r['openFromClo'] else ''}・"
                   f"米の法が Open 以外(1850〜1913) {'有' if r['usNonOpen'] else '無'}・米の受け入れ(1850〜1913・千人) {r['usIn'] if r['usIn'] is None else round(r['usIn'], 1)}")
        out.append(f"     Closed へ初めて：{', '.join(f'{k} {v}' for k, v in sorted(r['firstClo'].items(), key=lambda t: t[1]))}")
    out.insert(0, f"■ {name}：上げ {sum(up.values())}（書き手 {dict(up)}）・下げ {sum(dn.values())}（書き手 {dict(dn)}）・Selective へ のべ {nsel} 国・Closed へ のべ {ncl} 国・"
                  f"Selective から 2 四半期以内に Closed {s2}・Closed から開いた {sum(oc.values())}（道 {dict(oc)}）・米の法が Open 以外の種 {usno}・"
                  f"米の受け入れ 0 の種 {usz}/{len(usv)}・米の受け入れの最大 {round(max(usv), 1) if usv else None} 千人・越境の和の中央 {round(sorted(xs)[len(xs)//2], 1) if xs else None} 千人")
    return out

if __name__ == "__main__":
    arm, base = sys.argv[1], sys.argv[2]; n = int(sys.argv[3]) if len(sys.argv) > 3 else 10
    print("書き手の別 writerCode：1 AI の目標・2 蜂起の要求・3 派閥の危機・4 派閥の譲歩・5 政体の戻し・6 その他")
    for l in summ("腕", read_side(arm, n)): print(l)
    for l in summ("基線", read_side(base, n)): print(l)
