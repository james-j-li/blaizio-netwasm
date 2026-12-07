namespace Site;

/// <summary>
/// The Plot page's data, generated in WebAssembly as the page opens (seeded, so every visit and every
/// benchmark run draws the same thing).
/// </summary>
internal static class PlotDemoData
{
    /// <summary>2026-01-01T00:00:00Z in Unix milliseconds: the time series start here.</summary>
    public const double Start = 1767225600000;

    /// <summary>
    /// A sensor reading once a second: a slow daily cycle, a random walk, bursts of noise and rare
    /// spikes, so zooming in keeps showing new detail.
    /// </summary>
    public static (double[] X, double[] Y) Sensor(int count, int seed, double level, double scale)
    {
        var rng = new Random(seed);
        var x = new double[count];
        var y = new double[count];
        double walk = 0, vol = 1;
        for (var i = 0; i < count; i++)
        {
            x[i] = Start + i * 1000.0;
            var day = i / 86400.0 * Math.PI * 2;
            vol = Math.Max(0.2, Math.Min(4, vol + (rng.NextDouble() - 0.5) * 0.08));
            walk += Gauss(rng) * 0.03 * vol;
            walk *= 0.99995;
            var spike = rng.NextDouble() < 0.00005 ? Gauss(rng) * 12 : 0;
            y[i] = level + scale * (Math.Sin(day) * 4 + Math.Sin(day * 7.3) * 0.6 + walk + Gauss(rng) * 0.15 * vol + spike);
        }

        return (x, y);
    }

    /// <summary>Points in Gaussian clusters, one group per cluster.</summary>
    public static (double[] X, double[] Y, byte[] Groups) Clusters(int count, int seed)
    {
        var rng = new Random(seed);
        (double X, double Y, double Sx, double Sy, double Rot)[] centres =
        [
            (-4, 2, 1.6, 0.6, 0.6), (3, 3.5, 1.0, 1.4, -0.3), (0.5, -2.5, 2.2, 0.7, 0.1), (6, -1, 0.7, 0.7, 0), (-3, -4, 1.2, 1.8, 0.9),
        ];
        var x = new double[count];
        var y = new double[count];
        var g = new byte[count];
        for (var i = 0; i < count; i++)
        {
            var k = rng.Next(centres.Length);
            var c = centres[k];
            var u = Gauss(rng) * c.Sx;
            var v = Gauss(rng) * c.Sy;
            x[i] = c.X + u * Math.Cos(c.Rot) - v * Math.Sin(c.Rot);
            y[i] = c.Y + u * Math.Sin(c.Rot) + v * Math.Cos(c.Rot);
            g[i] = (byte)k;
        }

        return (x, y, g);
    }

    /// <summary>A daily value over many years, for bars: seasonal, trending, noisy.</summary>
    public static (double[] X, double[] Y) Daily(int days, int seed)
    {
        var rng = new Random(seed);
        var x = new double[days];
        var y = new double[days];
        for (var i = 0; i < days; i++)
        {
            x[i] = Start - (days - i) * 86400000.0;
            var season = Math.Sin(i / 365.25 * Math.PI * 2) * 0.25;
            var week = i % 7 is 5 or 6 ? -0.35 : 0;
            y[i] = Math.Max(0, 100 * (1 + i / (double)days) * (1 + season + week + Gauss(rng) * 0.12));
        }

        return (x, y);
    }

    /// <summary>A standard normal value (Box-Muller).</summary>
    public static double Gauss(Random rng)
    {
        var u = 1 - rng.NextDouble();
        var v = rng.NextDouble();
        return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v);
    }
}
