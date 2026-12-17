# (1918) c269sb 突然変異の台本（使い捨ての木で回す・python -I -X utf8 mut_sb.py <使い捨ての木> <出力の表>）
# 突然変異ごとに 1 か所を書き換えてビルドし、機構の試験を回して赤の試験の名を書く。終わるごとに git checkout で戻す。
import sys, os, subprocess, re

TREE, OUT = sys.argv[1], sys.argv[2]
E = "PriceOfBread.SimCore/EconomyStep.cs"
W = "PriceOfBread.SimCore/World.cs"
SP = "PriceOfBread.SimCore/SelfPlay.cs"
SIM = "PriceOfBread.SimCore/Simulation.cs"
SF = "PriceOfBread.Tests/StateFactoryTests.cs"
FILTER = "FullyQualifiedName~SubsidyMarkupTests|FullyQualifiedName~SubsidyDependenceRemovedTests|FullyQualifiedName~StateFactoryTests.補助金は国営持分の採算を底上げしない"

MUTS = [
    ("none_new_tree", E, "double markup = subEff * producerRevenue;", "double markup = subEff * producerRevenue;"),
    ("mu0_parent_simcore", None, None, None),
    ("mu1_markup_not_in_value_added", E, "producerRevenue += markup; }", "}"),
    ("mu2_markup_on_loss", E, "double markup = subEff * producerRevenue;", "double markup = subEff * Math.Max(0, inputCost[pi] - producerRevenue);"),
    ("mu3_on_rate_one", W, "SubsidyGapRate(f, Regions[regionIndex], Coef, this) : 0.0", "1.0 : 0.0"),
    ("mu4_ai_reads_smoothed_margin", SP, "bool want = atWar && fiscalStress < 0.5, was", "bool want = atWar && fiscalStress < 0.5 && pr.SmoothedMargin < 0, was"),
    ("mu5_state_loss_times_r", E, "+= -valueAdded * stateFrac;", "+= -valueAdded * stateFrac * payRate;"),
    ("mu6_mothball_cap_times_r", E, "FactoryMothballCap.Value * (1.0 - stateFrac)", "FactoryMothballCap.Value * (1.0 - stateFrac * payRate)"),
    ("mu7_claim_subsidy_r_applied", SIM,
     "+ Math.Max(0, r.StateSpent[(int)TreasuryCat.FactoryBuild]) + Math.Max(0, r.StateSpent[(int)TreasuryCat.Subsidy]));",
     "+ Math.Max(0, r.StateSpent[(int)TreasuryCat.FactoryBuild])) + Math.Max(0, r.StateSpent[(int)TreasuryCat.Subsidy]);"),
    ("mu8_margin_without_markup", E, "(clearPrice[gi] * (1.0 + subEff) - mc)", "(clearPrice[gi] - mc)"),
    ("mu9_test_fix_removed", SF, "p.BuiltScale = FactoryEquipment.SeatUnits(p, s.World.Coef, r.SlotsPlaced) ? p.Scale : s.World.Coef.ScaleMax; pinned++;", "pinned++;"),
]


def run(cmd):
    return subprocess.run(cmd, cwd=TREE, capture_output=True, text=True, encoding="utf-8", errors="replace", shell=False)


ONLY = set(sys.argv[3].split(",")) if len(sys.argv) > 3 else None
rows = []
for name, f, a, b in MUTS:
    if ONLY and name not in ONLY:
        continue
    if name == "mu0_parent_simcore":
        run(["git", "checkout", "e1bea9d69", "--", "PriceOfBread.SimCore"])
    else:
        p = os.path.join(TREE, f)
        s = open(p, "rb").read()
        ab, bb = a.encode("utf-8"), b.encode("utf-8")
        if s.count(ab) != 1:
            rows.append(f"{name}\tAPPLY_FAIL\tcount={s.count(ab)}")
            continue
        open(p, "wb").write(s.replace(ab, bb))
    bl = run(["dotnet", "build", "PriceOfBread.Tests/PriceOfBread.Tests.csproj", "-c", "Release"])
    if bl.returncode != 0:
        errs = sorted(set(re.findall(r"error CS\d+[^\r\n]*", bl.stdout)))[:3]
        rows.append(f"{name}\tBUILD_FAIL\t{' | '.join(errs)}")
    else:
        t = run(["dotnet", "test", "PriceOfBread.Tests/PriceOfBread.Tests.csproj", "-c", "Release", "--no-build", "--filter", FILTER])
        fails = sorted(set(re.findall(r"^\s*失敗 PriceOfBread\.Tests\.(\S+)", t.stdout, re.M)))
        summ = re.findall(r"(?:失敗!|成功!)[^\r\n]*", t.stdout)
        rows.append(f"{name}\t{'RED' if fails else 'GREEN'}\t{','.join(fails)}\t{summ[-1] if summ else 'NO_SUMMARY'}")
    run(["git", "checkout", "HEAD", "--", "PriceOfBread.SimCore", "PriceOfBread.Tests"])
    with open(OUT, "w", encoding="utf-8", newline="\n") as o:
        o.write("mutation\tresult\tred_tests\tsummary\n" + "\n".join(rows) + "\n")
