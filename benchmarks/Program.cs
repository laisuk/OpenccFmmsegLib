using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using OpenccFmmsegLib;

Console.WriteLine($"{RuntimeInformation.FrameworkDescription}, {RuntimeInformation.ProcessArchitecture}");
Console.WriteLine("Method,Corpus,Input UTF-8 bytes,Median us/op,Managed bytes/op");

using var converter = new OpenccFmmseg();
foreach (var (corpus, sample) in new[] { ("Mixed", "汉字转换和软件发展。OpenCC 😀 "), ("ASCII", "OpenCC plain text 123 ") })
{
    foreach (var (repeats, iterations) in new[] { (1, 5000), (32, 2000), (4096, 20) })
    {
        var input = string.Concat(Enumerable.Repeat(sample, repeats));
        var expected = Encoding.UTF8.GetBytes(converter.ConvertCfg(input, OpenccConfig.S2T) + "\0");
        if (!expected.AsSpan().SequenceEqual(converter.ConvertCfgToUtf8Z(input, (int)OpenccConfig.S2T)))
            throw new InvalidOperationException("String and byte array results differ.");

        var bytes = Encoding.UTF8.GetByteCount(input);
        Measure("Convert", corpus, bytes, iterations, () => converter.Convert(input, "s2t"));
        Measure("ConvertCfg", corpus, bytes, iterations, () => converter.ConvertCfg(input, OpenccConfig.S2T));
        Measure("ConvertCfgToUtf8Z", corpus, bytes, iterations,
            () => converter.ConvertCfgToUtf8Z(input, (int)OpenccConfig.S2T));
    }
}

static void Measure(string name, string corpus, int bytes, int iterations, Func<object> convert)
{
    const int rounds = 7;
    for (var i = 0; i < iterations; i++)
        GC.KeepAlive(convert());

    var elapsed = new double[rounds];
    var allocated = new double[rounds];
    for (var round = 0; round < rounds; round++)
    {
        var startBytes = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var i = 0; i < iterations; i++)
            GC.KeepAlive(convert());
        elapsed[round] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / iterations;
        allocated[round] = (GC.GetAllocatedBytesForCurrentThread() - startBytes) / (double)iterations;
    }

    Array.Sort(elapsed);
    Array.Sort(allocated);
    Console.WriteLine(FormattableString.Invariant(
        $"{name},{corpus},{bytes},{elapsed[rounds / 2]:F3},{allocated[rounds / 2]:F0}"));
}
