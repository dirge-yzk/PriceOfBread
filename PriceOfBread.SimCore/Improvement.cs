namespace PriceOfBread.SimCore;

internal static class Improvement
{
    internal const string ArtisanRecipeName = "工房";

    internal static int ColumnOf(Producer p)
    {
        int g = p.GoodId;
        if (g < 0 || g >= Catalog.Goods.Length) return -1;
        if (g == Catalog.LaborId || g == Catalog.FarmLaborId || Catalog.Goods[g].Tier == GoodTier.Service) return -1;
        if (p.RecipeName == Simulation.HouseholdRecipeName || p.RecipeName == ArtisanRecipeName) return -1;
        int row = p.DiscoveryRow;
        return row >= 0 ? row : Catalog.Discoveries.Length + g;
    }

}
