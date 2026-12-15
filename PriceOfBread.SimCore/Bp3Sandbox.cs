namespace PriceOfBread.SimCore;

// 砂場（枝 lx/1215-bandprobe3 だけ・main へは出さない）：環境変数で腕を選ぶ。どちらも既定は切＝既定の道は変わらない。
//   POB_BP3_EDU=1 … 腕 E1：国の教育の欲しい量を予算で縛る（EconomyStep の義務教育の買い）。
//   POB_BP3_S2=1  … 腕 S2：水道局の投入の鋼を鉄に（探りとしてだけ・Simulation の水道局のレシピ）。
internal static class Bp3Sandbox
{
    internal static readonly bool EduBudget = System.Environment.GetEnvironmentVariable("POB_BP3_EDU") == "1";
    internal static readonly bool SewerIron = System.Environment.GetEnvironmentVariable("POB_BP3_S2") == "1";
    // 枝 lx/1216-sewer：POB_SEWER=1 … W1（セメント 0.4・鉄 0.2）／2 … W2（粘土 0.2・石炭 0.1・セメント 0.2・鉄 0.2）／
    //   3 … W3（W1＋鋼 0.2 の製法を転炉鋼の発見で 2 本目に開く）。未設定・0 は main と同じ製法（W4 は 1 と POB_COEF の InfraBudgetScale で作る）。
    internal static readonly int SewerRecipe = int.TryParse(System.Environment.GetEnvironmentVariable("POB_SEWER"), out int sr) ? sr : 0;
}
