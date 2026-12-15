# -*- coding: utf-8 -*-
"""(1905) c266fm 名乗りの候補と戻り：紙の台本（読むだけ・エンジンの関数を呼ばない）。

計器の生（rule_s・dep_s・labeltier_s・nation_s・wars_s・unifwar_s、あれば formhold_s）から
名乗りの条件（Formations.Qualifies と同じ枝）を自分で数え直す。規則は木の Formations.cs と CultureRealms.cs の
データの字を読む（関数は呼ばない）。木に新しい 3 規則が無ければ、事前登録の案（PLANNED）を使う。

呼び方：
  python -I -X utf8 scripts/instruments/c266fm/read_fm.py --tree <木> --dir <生> [--dir <生> ...] [--seeds 1-10]
  （合流は M に --dir <基線の生> --dir <腕の生> --seeds 1-10、S11 に --seeds 11-20 を渡す）

数える物（種ごと・合計）：
  G      名乗った名（名≠元の名・名が規則の名）のまま、その名のどの規則も満たさない国×四半期（四半期の末の盤面）
  Gfree  G のうち、行き先（満たす一番上の規則の名・無ければ元の名）が他の国の名か元の名に取られていない物（=新の規則なら戻れる）
  form   名が元の名か規則の名から別の規則の名へ変わった回数（四半期の末の名の差）
  rev    名が規則の名から元の名へ変わった回数
  down   名が規則の名から段の低い規則の名へ変わった回数
  new3   新しい 3 規則（オーストリア＝ハンガリー・エジプト・ベルギー）を満たす国×四半期と最初の年と国（四半期の末の盤面）
  newnm  新しい 3 規則の名を名乗っていた国×四半期（腕の生で読む）
  uwar   統一の戦争（wars_s の行のうち unifwar_s の engineCode 0 の行と年・攻め手・標的が合う物）
  wars   wars_s の行の数
  fh     formhold_s があれば：heldFlag 0 かつ takenFlag 0 の行の数（計器の数え方の門）
注：四半期の末の盤面で数える＝エンジンの Check（四半期の最初の月）と時刻が違う＝G は戦争の割譲・従属の変化と同じ四半期の分だけ 0 にならない
（紙の数え方の時差＝記録）。門の値は計器 formhold_s（Check の直後の盤面）で読む。
"""
import argparse, csv, os, re, sys
from collections import defaultdict

csv.field_size_limit(10**9)

POLITY = {"Absolutist": 0, "Despotic": 1, "Shogunate": 2, "ConstitutionalMonarchy": 3, "Republic": 4,
          "BourgeoisDictatorship": 5, "ProletarianDictatorship": 6, "MilitaryDictatorship": 7, "Anarchy": 8}

# 事前登録の案（木に無い時だけ使う）。欄は FormationRule と同じ名。
PLANNED = [
    dict(NewName="オーストリア＝ハンガリー", Tier=2, BaseNames=["オーストリア"], CultureIs=None, ReligionIs=None, ExcludeBaseNames=None,
         RequiredAll=["ウィーン", "ブダペスト", "プレスブルク", "クラウゼンブルク", "ザグレブ"], ReligionAnyOf=None, AnyOfSet=None, AnyOfMin=0,
         NewCapital="ウィーン", CultureOrigin=None, PolityAnyOf=[3], CapitalInRange=False),
    dict(NewName="エジプト", Tier=2, BaseNames=None, CultureIs=None, ReligionIs=None, ExcludeBaseNames=["オスマン"],
         RequiredAll=["カイロ", "ダマスカス", "エルサレム"], ReligionAnyOf=["イスラム", "シーア派"], AnyOfSet=None, AnyOfMin=0,
         NewCapital="カイロ", CultureOrigin=None, PolityAnyOf=None, CapitalInRange=True),
    dict(NewName="ベルギー", Tier=1, BaseNames=None, CultureIs=None, ReligionIs=None, ExcludeBaseNames=["オーストリア", "フランス", "ネーデルラント"],
         RequiredAll=["ブリュッセル"], ReligionAnyOf=None, AnyOfSet=None, AnyOfMin=0,
         NewCapital="ブリュッセル", CultureOrigin=None, PolityAnyOf=None, CapitalInRange=True),
]
NEW3 = [r["NewName"] for r in PLANNED]


def strs(s):
    return re.findall(r'"([^"]*)"', s)


def parse_rules(tree):
    src = open(os.path.join(tree, "PriceOfBread.SimCore", "Formations.cs"), encoding="utf-8-sig").read()
    body = src[src.index("Rules =") : src.index("];", src.index("Rules ="))]
    rules = []
    for chunk in body.split("new FormationRule(")[1:]:
        r = dict(NewName=strs(chunk)[0], Tier=int(re.search(r"Tier:\s*(\d+)", chunk).group(1)), BaseNames=None, CultureIs=None,
                 ReligionIs=None, ExcludeBaseNames=None, RequiredAll=[], ReligionAnyOf=None, AnyOfSet=None, AnyOfMin=0,
                 NewCapital=None, CultureOrigin=None, PolityAnyOf=None, CapitalInRange=False)
        for k in ("BaseNames", "ExcludeBaseNames", "RequiredAll", "ReligionAnyOf", "AnyOfSet"):
            m = re.search(k + r":\s*\[([^\]]*)\]", chunk)
            if m: r[k] = strs(m.group(1))
        for k in ("CultureIs", "ReligionIs", "NewCapital", "CultureOrigin"):
            m = re.search(k + r':\s*"([^"]*)"', chunk)
            if m: r[k] = m.group(1)
        m = re.search(r"AnyOfMin:\s*(\d+)", chunk)
        if m: r["AnyOfMin"] = int(m.group(1))
        m = re.search(r"PolityAnyOf:\s*\[([^\]]*)\]", chunk)
        if m: r["PolityAnyOf"] = [POLITY[x] for x in re.findall(r"Polity\.(\w+)", m.group(1))]
        if re.search(r"CapitalInRange:\s*true", chunk): r["CapitalInRange"] = True
        rules.append(r)
    names = {r["NewName"] for r in rules}
    planned_used = []
    for p in PLANNED:
        if p["NewName"] not in names:
            rules.append(dict(p)); planned_used.append(p["NewName"])
    cr = open(os.path.join(tree, "PriceOfBread.SimCore", "CultureRealms.cs"), encoding="utf-8-sig").read()
    realms = {}
    for m in re.finditer(r'new\("([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*\[([^\]]*)\],\s*\[(.*?)\]\)', cr, re.S):
        cul, name, great, cap, cities, held = m.groups()
        cities = strs(cities)
        held = {a: int(b) for a, b in re.findall(r'\("([^"]+)",\s*(\d+)\)', held)}
        realms[cul] = (cities, held)
        base = dict(BaseNames=None, ReligionIs=None, ExcludeBaseNames=None, ReligionAnyOf=None, PolityAnyOf=None, CapitalInRange=False)
        if len(cities) < 2: continue
        n = len(cities)
        rules.append(dict(base, NewName=great, Tier=3, CultureIs=cul, RequiredAll=list(cities), AnyOfSet=None, AnyOfMin=0, NewCapital=cap, CultureOrigin=cul))
        half = n // 2 + 1
        if half < n:
            rules.append(dict(base, NewName=name, Tier=2, CultureIs=cul, RequiredAll=[], AnyOfSet=list(cities), AnyOfMin=half, NewCapital=cap, CultureOrigin=cul))
    return rules, realms, planned_used


def rows(path):
    with open(path, encoding="utf-8", newline="") as f:
        rd = csv.reader(f, delimiter="\t")
        hdr = next(rd)
        ix = {h: i for i, h in enumerate(hdr)}
        for r in rd:
            yield ix, r


def load_seed(d, s):
    p = lambda t: os.path.join(d, f"{t}_s{s}.tsv")
    if not os.path.exists(p("rule")): return None
    own = defaultdict(list)   # q -> [(base, region)]（rule_s は全ての州を毎四半期は書かない＝読み手が前の持ち主を持ち越す）
    cap = defaultdict(list)   # q -> [(base, capital region)]
    for ix, r in rows(p("rule")):
        q = int(r[ix["quarter"]]); b = r[ix["nation"]]; reg = r[ix["region"]]
        own[q].append((b, reg))
        try:
            if float(r[ix["capitalDistanceKm"]]) == 0.0: cap[q].append((b, reg))
        except ValueError:
            pass
    name = defaultdict(dict); pol = defaultdict(dict)
    for ix, r in rows(p("nation")):
        q = int(r[ix["quarter"]]); b = r[ix["nation"]]
        name[q][b] = r[ix["displayName"]]; pol[q][b] = int(r[ix["polityCode"]])
    cul = defaultdict(dict); rel = defaultdict(dict)
    if os.path.exists(p("labeltier")):
        for ix, r in rows(p("labeltier")):
            q = int(r[ix["quarter"]]); b = r[ix["nation"]]
            cul[q][b] = r[ix["powerCulture"]]; rel[q][b] = r[ix["powerReligion"]]
    deps = []
    if os.path.exists(p("dep")):
        for ix, r in rows(p("dep")):
            k = int(r[ix["kindCode"]])
            if k in (1, 3): deps.append((int(r[ix["month"]]), k, r[ix["suzerain"]], r[ix["dependent"]]))
    wars = []
    if os.path.exists(p("wars")):
        for ix, r in rows(p("wars")):
            wars.append((r[ix["startYear"]], r[ix["sideA"]], r[ix["sideB"]], r[ix["civilWarFlag"]]))
    uw = set()
    if os.path.exists(p("unifwar")):
        for ix, r in rows(p("unifwar")):
            if r[ix["engineCode"]] == "0": uw.add((r[ix["year"]], r[ix["attacker"]], r[ix["target"]]))
    fh = None
    if os.path.exists(p("formhold")):
        fh = [0, 0]
        for ix, r in rows(p("formhold")):
            fh[0] += 1
            if r[ix["heldFlag"]] == "0" and r[ix["takenFlag"]] == "0" and r[ix["formedFlag"]] == "1": fh[1] += 1
    return own, cap, name, pol, cul, rel, deps, wars, uw, fh


def count(rules, realms, data):
    own, cap, name, pol, cul, rel, deps, wars, uw, fh = data
    rule_names = {}
    for r in rules: rule_names.setdefault(r["NewName"], []).append(r)
    deps.sort()
    suz = {}   # dependent -> suzerain
    di = 0
    owner = {}; capd = {}
    out = dict(G=0, Gfree=0, form=0, rev=0, down=0, new3=0, newnm=0, uwar=0, wars=len(wars), fh=None if fh is None else fh[1], fhrows=None if fh is None else fh[0])
    first = {}
    prev = {}
    gnat = defaultdict(int)
    for q in sorted(own):
        while di < len(deps) and deps[di][0] < (q + 1) * 3:
            m, k, a, b = deps[di]; di += 1
            if k == 1: suz[b] = a
            elif suz.get(b) == a: del suz[b]
        dependents = defaultdict(list)
        for b, a in suz.items(): dependents[a].append(b)
        for b, reg in own[q]: owner[reg] = b
        for b, reg in cap[q]: capd[b] = reg
        o = defaultdict(set)
        for reg, b in owner.items(): o[b].add(reg)
        alive = set(name[q].keys())
        def owns(b, reg):
            if reg in o.get(b, ()): return True
            return any(reg in o.get(x, ()) for x in dependents.get(b, ()))
        def eligible(b, r):
            if r["ExcludeBaseNames"] and b in r["ExcludeBaseNames"]: return False
            if r["ReligionAnyOf"] is not None and rel[q].get(b) not in r["ReligionAnyOf"]: return False
            e = r["BaseNames"] is None and r["CultureIs"] is None and r["ReligionIs"] is None
            if not e and r["BaseNames"] and b in r["BaseNames"]: e = True
            if not e and r["CultureIs"] is not None and cul[q].get(b) == r["CultureIs"]: e = True
            if not e and r["ReligionIs"] is not None and rel[q].get(b) == r["ReligionIs"]: e = True
            return e
        def qualifies(b, r):
            if not eligible(b, r): return False
            if r["PolityAnyOf"] is not None and pol[q].get(b) not in r["PolityAnyOf"]: return False
            if r["CapitalInRange"]:
                c = capd.get(b)
                if c is None or not (c in r["RequiredAll"] or (r["AnyOfSet"] and c in r["AnyOfSet"])): return False
            if r["CultureOrigin"]:
                cities, held = realms.get(r["CultureOrigin"], ([], {}))
                if sum(1 for c in cities if owns(b, c)) <= held.get(b, 0): return False
            if not all(owns(b, x) for x in r["RequiredAll"]): return False
            if r["AnyOfSet"]:
                if sum(1 for x in r["AnyOfSet"] if owns(b, x)) < r["AnyOfMin"]: return False
            return True
        taken = set(name[q].values()) | set(name[q].keys())
        for b in o:
            if b not in alive: continue
            nm = name[q].get(b, b)
            for r in rules:
                if r["NewName"] in NEW3 and qualifies(b, r):
                    out["new3"] += 1
                    first.setdefault(r["NewName"], (q, b))
            if nm in NEW3 and nm != b: out["newnm"] += 1
            pn = prev.get(b)
            if pn is not None and pn != nm:
                if nm in rule_names and nm != b: out["form"] += 1
                if pn in rule_names and pn != b and nm == b: out["rev"] += 1
                if pn in rule_names and nm in rule_names and nm != b and max(x["Tier"] for x in rule_names[nm]) < max(x["Tier"] for x in rule_names[pn]): out["down"] += 1
            prev[b] = nm
            if nm == b or nm not in rule_names: continue
            if any(qualifies(b, r) for r in rule_names[nm]): continue
            out["G"] += 1; gnat[(b, nm)] += 1
            top = None
            for r in rules:
                if (top is None or r["Tier"] > top["Tier"]) and qualifies(b, r): top = r
            target = top["NewName"] if top else b
            others = taken - {nm, b}
            if target not in others: out["Gfree"] += 1
    ys = set((y, a, t) for (y, a, t) in uw)
    out["uwar"] = sum(1 for (y, a, b, cw) in wars if (y, a, b) in ys)
    out["first"] = {k: (1783 + v[0] // 4, v[1]) for k, v in first.items()}
    out["gnat"] = dict(sorted(gnat.items(), key=lambda kv: -kv[1])[:4])
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--tree", required=True)
    ap.add_argument("--dir", action="append", required=True)
    ap.add_argument("--seeds", default="1-10")
    a = ap.parse_args()
    lo, hi = (int(x) for x in a.seeds.split("-"))
    rules, realms, planned = parse_rules(a.tree)
    print(f"# 規則 {len(rules)}（本表と文化の表）・事前登録の案を使った規則：{','.join(planned) or 'なし'}")
    keys = ["G", "Gfree", "form", "rev", "down", "new3", "newnm", "uwar", "wars", "fh", "fhrows"]
    for d in a.dir:
        tot = defaultdict(int); seen = 0
        print(f"== {d}")
        print("seed\t" + "\t".join(keys) + "\tfirst(new3)\tG の上位（国・名：四半期）")
        for s in range(lo, hi + 1):
            data = load_seed(d, s)
            if data is None: print(f"{s}\t(生なし)"); continue
            o = count(rules, realms, data); seen += 1
            for k in keys:
                if o[k] is not None: tot[k] += o[k]
            print(f"{s}\t" + "\t".join("-" if o[k] is None else str(o[k]) for k in keys) + "\t"
                  + ";".join(f"{k}:{v[0]}:{v[1]}" for k, v in o["first"].items()) + "\t"
                  + ";".join(f"{b}・{n}:{c}" for (b, n), c in o["gnat"].items()))
        print("合計\t" + "\t".join(str(tot[k]) for k in keys) + f"\t種 {seen}")


if __name__ == "__main__":
    main()
