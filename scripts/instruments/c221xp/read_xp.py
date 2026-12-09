# (1743) c221xp 紙の台本：外圧 World.ExternalPressure を消す挙動の線の読み手（合流の M と S11 にそのまま掛ける）。
# 呼び方：python -I -X utf8 scripts/instruments/c221xp/read_xp.py <基線の生> <腕の生> <種の起点 1|11> [--drop 表:列,列;表:列] [--out 出力]
#   ①予言〈全行一致〉の検算：基線と腕の同じ名の表をバイトで比べる。腕に無い列（既定＝scalars_s の externalPressure・
#     合流では ac の born と effCorruption も --drop で渡す）は基線の側からだけ落として比べる。CR を保つ（バイトのまま）。
#   --only 表,表＝比べる表を絞る（紙の台本の確かめだけ）。
#   ②同じ数え方の 2 本（基線・腕・記録だけ）：外圧＞0 の行（基線の scalars_s）・政体の転換の数（scalars_s の polityCode が
#     国ごとに前の行と違う行の数＝挙げた国は毎四半期・全ての国は年末だけ書く表）・国民主義の思想の割合の平均（ideology_s）・
#     改革派の力の和（center_s の mRefOutIndex＝全ての国×毎四半期）・戦争の 4 つの数（wars_s の行・内戦の行・月の和・死者の和）。
import sys, os, re, glob, filecmp
only = set()   # --only 表,表（紙の台本の確かめだけ＝合流は付けない＝全ての表）

def args():
    a = sys.argv[1:]
    if len(a) < 3: sys.exit(__doc__ or "引数：基線 腕 種の起点")
    base, arm, s0 = a[0], a[1], int(a[2])
    drop = {"scalars_s": {"externalPressure"}}
    out = None
    global only
    i = 3
    while i < len(a):
        if a[i] == "--drop":
            for part in a[i + 1].split(";"):
                if not part: continue
                t, cols = part.split(":")
                drop.setdefault(t, set()).update(c for c in cols.split(",") if c)
            i += 2
        elif a[i] == "--out": out = a[i + 1]; i += 2
        elif a[i] == "--only": only.update(a[i + 1].split(",")); i += 2
        else: sys.exit("不明な引数 " + a[i])
    return base, arm, s0, drop, out

def table_of(name):
    m = re.match(r"^(.*?_s)\d+\.tsv$", name)
    return m.group(1) if m else re.sub(r"\d+\.tsv$", "", name)

def read_lines(p):
    with open(p, "rb") as f: return f.read().split(b"\n")

def cmp_drop(pb, pa, cols):
    lb, la = read_lines(pb), read_lines(pa)
    hb = lb[0].rstrip(b"\r").split(b"\t"); ha = la[0].rstrip(b"\r").split(b"\t")
    idx = [i for i, h in enumerate(hb) if h.decode("utf-8") in cols and h not in ha]
    if not idx: return lb == la, 0
    if len(lb) != len(la): return False, len(idx)
    for x, y in zip(lb, la):
        cr = x.endswith(b"\r")
        f = (x[:-1] if cr else x).split(b"\t")
        if len(f) > 1: f = [v for i, v in enumerate(f) if i not in idx]
        z = b"\t".join(f) + (b"\r" if cr else b"")
        if z != y: return False, len(idx)
    return True, len(idx)

def tsv(p):
    with open(p, "rb") as f: data = f.read().decode("utf-8").replace("\r", "")
    rows = [r.split("\t") for r in data.split("\n") if r]
    return rows[0], rows[1:]

def stats(d, s0):
    st = {"ep_pos": 0, "sc_rows": 0, "polity_changes": 0, "nat_share_sum": 0.0, "nat_rows": 0,
          "mrefout_sum": 0.0, "center_rows": 0, "wars": 0, "civil": 0, "months": 0.0, "deadK": 0.0, "seeds": 0}
    for s in range(s0, s0 + 10):
        p = os.path.join(d, f"scalars_s{s}.tsv")
        if not os.path.exists(p): continue
        st["seeds"] += 1
        h, rows = tsv(p)
        iep = h.index("externalPressure") if "externalPressure" in h else -1
        ipc, inat = h.index("polityCode"), h.index("nation")
        last = {}
        for r in rows:
            st["sc_rows"] += 1
            if iep >= 0 and float(r[iep]) > 0: st["ep_pos"] += 1
            n = r[inat]
            if n in last and last[n] != r[ipc]: st["polity_changes"] += 1
            last[n] = r[ipc]
        p = os.path.join(d, f"ideology_s{s}.tsv")
        if os.path.exists(p):
            h, rows = tsv(p); j = h.index("ideoNationalNationalismShare")
            for r in rows: st["nat_share_sum"] += float(r[j]); st["nat_rows"] += 1
        p = os.path.join(d, f"center_s{s}.tsv")
        if os.path.exists(p):
            h, rows = tsv(p); j = h.index("mRefOutIndex")
            for r in rows:
                v = float(r[j])
                if v == v: st["mrefout_sum"] += v
                st["center_rows"] += 1
        p = os.path.join(d, f"wars_s{s}.tsv")
        if os.path.exists(p):
            h, rows = tsv(p); ic, im, idd = h.index("civilWarFlag"), h.index("months"), h.index("deadK")
            for r in rows:
                st["wars"] += 1; st["civil"] += r[ic] == "1"; st["months"] += float(r[im]); st["deadK"] += float(r[idd])
    return st

def main():
    base, arm, s0, drop, out = args()
    lines = []
    seeds = set(range(s0, s0 + 10))
    def in_seeds(n):
        m = re.search(r"(\d+)\.tsv$", n)
        return m is not None and int(m.group(1)) in seeds
    keep = lambda n: n.endswith(".tsv") and in_seeds(n) and (not only or table_of(n) in only)
    fb = sorted(n for n in os.listdir(base) if keep(n))
    fa = sorted(n for n in os.listdir(arm) if keep(n))
    only_b = [n for n in fb if n not in set(fa)]; only_a = [n for n in fa if n not in set(fb)]
    same = diff = dropped = 0; diffs = []
    for n in fb:
        if n not in set(fa): continue
        pb, pa = os.path.join(base, n), os.path.join(arm, n)
        t = table_of(n)
        if t in drop:
            ok, k = cmp_drop(pb, pa, drop[t]); dropped += k > 0
        else:
            ok = filecmp.cmp(pb, pa, shallow=False)
        if ok: same += 1
        else: diff += 1; diffs.append(n)
    lines.append(f"files base={len(fb)} arm={len(fa)} common_same={same} common_diff={diff} col_dropped_files={dropped} only_base={len(only_b)} only_arm={len(only_a)}")
    if only_b: lines.append("only_base " + " ".join(only_b[:20]))
    if only_a: lines.append("only_arm " + " ".join(only_a[:20]))
    if diffs:
        tabs = sorted({table_of(n) for n in diffs})
        lines.append(f"diff_tables {len(tabs)} " + " ".join(tabs[:40]))
    verdict = "全行一致" if diff == 0 and not only_b and not only_a and same > 0 else "不一致"
    lines.append(f"予言の検算（全行一致）: {verdict}")
    sb, sa = stats(base, s0), stats(arm, s0)
    for k in sb:
        lines.append(f"{k}\tbase={sb[k]:.6g}\tarm={sa[k]:.6g}" if isinstance(sb[k], float) else f"{k}\tbase={sb[k]}\tarm={sa[k]}")
    txt = "\n".join(lines) + "\n"
    sys.stdout.write(txt)
    if out:
        with open(out, "wb") as f: f.write(txt.encode("utf-8"))
    return 0 if verdict == "全行一致" else 1

if __name__ == "__main__":
    sys.exit(main())
