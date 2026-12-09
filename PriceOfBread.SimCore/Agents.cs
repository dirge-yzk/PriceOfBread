namespace PriceOfBread.SimCore;

public interface INationAgent
{
    void DecideQuarter(World world);
}

public sealed class NullAgent : INationAgent
{
    public void DecideQuarter(World world) {  }
}
