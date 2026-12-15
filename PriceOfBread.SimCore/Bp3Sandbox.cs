namespace PriceOfBread.SimCore;

// 砂場（枝 lx/1215-bandprobe3 だけ・main へは出さない）：環境変数で腕を選ぶ。どちらも既定は切＝既定の道は変わらない。
//   POB_BP3_EDU=1 … 腕 E1：国の教育の欲しい量を予算で縛る（EconomyStep の義務教育の買い）。
//   POB_BP3_S2=1  … 腕 S2：水道局の投入の鋼を鉄に（探りとしてだけ・Simulation の水道局のレシピ）。
internal static class Bp3Sandbox
{
    internal static readonly bool EduBudget = System.Environment.GetEnvironmentVariable("POB_BP3_EDU") == "1";
    internal static readonly bool SewerIron = System.Environment.GetEnvironmentVariable("POB_BP3_S2") == "1";
}
