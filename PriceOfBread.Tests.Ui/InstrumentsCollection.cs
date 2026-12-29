using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2387) c377sm Tests.Ui の「Instruments」の組の宣言。計器の全体の口（<c>Instruments.Configure</c>）を開く試験のクラスは [Collection("Instruments")] を持ち、同じ口を使う試験と並べて走らせない。
/// PriceOfBread.Tests の InstrumentsCollection と同じ形（DisableParallelization）。Tests.Ui は Tests を参照し名前空間が同じ＝型名は InstrumentsCollectionUi（同名だと型の衝突の警告）。xunit の組の定義は自分の組立の中だけで探す。消すと InstrumentsCollectionGuardTests が赤。</summary>
[CollectionDefinition("Instruments", DisableParallelization = true)]
public class InstrumentsCollectionUi { }
