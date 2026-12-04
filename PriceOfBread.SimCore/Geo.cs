namespace PriceOfBread.SimCore;

public static class Geo
{
    private const double DegToRadDivisor = 180.0;

    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        double dLat = (lat2 - lat1) * System.Math.PI / DegToRadDivisor;
        double dLon = (lon2 - lon1) * System.Math.PI / DegToRadDivisor;
        double a = DetMath.Sin(dLat / 2) * DetMath.Sin(dLat / 2)
                 + DetMath.Cos(lat1 * System.Math.PI / DegToRadDivisor) * DetMath.Cos(lat2 * System.Math.PI / DegToRadDivisor) * DetMath.Sin(dLon / 2) * DetMath.Sin(dLon / 2);
        a = PoliticalQuantities.Clamp01(a);
        return R * 2 * DetMath.Atan2(System.Math.Sqrt(a), System.Math.Sqrt(1 - a));
    }


    public static double SeaDistanceKm(double lat1, double lon1, double lat2, double lon2, bool suezOpen, bool panamaOpen)
        => SeaGraph.SeaDistanceKm(lat1, lon1, lat2, lon2, suezOpen, panamaOpen);


    public static (double Lat, double Lon) ColonyCoord(string name) => Places.Coord(name);
}
