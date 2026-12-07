using System.Text;
using OpenccFmmsegLib;

namespace OpenccFmmsegLibTests;

[TestClass]
public sealed class Utf8ArrayConversionTests
{
    [TestMethod]
    [DataRow("汉字转换", "漢字轉換", false)]
    [DataRow("汉字𠀀😀转换", "漢字𠀀😀轉換", false)]
    [DataRow("“汉字”", "「漢字」", true)]
    public void SuccessReturnsExactUtf8BytesAndOneTerminator(string input, string expected, bool punctuation)
    {
        using var converter = new OpenccFmmseg();
        var result = converter.ConvertCfgToUtf8Z(input, (int)OpenccConfig.S2T, punctuation);
        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(expected + "\0"), result);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public void EmptyInputReturnsOwnedSingleNulAndPreservesPriorError(string? input)
    {
        using var converter = new OpenccFmmseg();
        Assert.ThrowsExactly<InvalidOperationException>(() => converter.ConvertCfgToUtf8Z("汉", 9999));
        var priorError = OpenccFmmseg.LastError();
        var first = converter.ConvertCfgToUtf8Z(input!, 9999);
        var second = converter.ConvertCfgToUtf8Z(input!, (int)OpenccConfig.S2T);
        Assert.AreEqual(priorError, OpenccFmmseg.LastError());
        CollectionAssert.AreEqual(new byte[] { 0 }, first);
        CollectionAssert.AreEqual(new byte[] { 0 }, second);
        Assert.AreNotSame(first, second);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("汉字")]
    public void DisposedInstanceStillThrows(string? input)
    {
        var converter = new OpenccFmmseg();
        converter.Dispose();
        Assert.ThrowsExactly<ObjectDisposedException>(() => converter.ConvertCfgToUtf8Z(input!, 1));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(9999)]
    public void InvalidConfigPreservesNativeFailureAndAllowsRecovery(int config)
    {
        using var converter = new OpenccFmmseg();
        Assert.IsFalse(converter.TryConvertCfgToUtf8("汉字", config, false, Span<byte>.Empty, out _));
        var expectedError = OpenccFmmseg.LastError();
        var error = Assert.ThrowsExactly<InvalidOperationException>(
            () => converter.ConvertCfgToUtf8Z("汉字", config));
        Assert.AreEqual(expectedError, error.Message);
        Assert.AreEqual(expectedError, OpenccFmmseg.LastError());
        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("漢字\0"), converter.ConvertCfgToUtf8Z("汉字", 1));
    }

    [TestMethod]
    [DataRow("\0汉字", "\0漢字")]
    [DataRow("汉\0字", "漢\0字")]
    [DataRow("汉字\0", "漢字\0")]
    [DataRow("\0\0", "\0\0")]
    public void AllocatedResultsPreserveNulWhileCallerBufferRejectsIt(string input, string expected)
    {
        using var converter = new OpenccFmmseg();
        var destination = new byte[64];
        Array.Fill(destination, (byte)0xFF);
        Assert.IsFalse(converter.TryConvertCfgToUtf8(input, 1, false, destination, out var required));
        const string diagnostic = "Output contains NUL byte";
        Assert.AreEqual(diagnostic, OpenccFmmseg.LastError());
        Assert.AreEqual(Encoding.UTF8.GetByteCount(diagnostic) + 1, required);
        Assert.IsTrue(destination.All(value => value == 0xFF));

        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(expected + "\0"), converter.ConvertCfgToUtf8Z(input, 1));
        Assert.AreEqual("No error", OpenccFmmseg.LastError());
        Assert.AreEqual(expected, converter.Convert(input, "S2t"));
        Assert.AreEqual(expected, converter.Convert(input, OpenccConfig.S2T));
        Assert.AreEqual(expected, converter.ConvertCfg(input, 1));
        Assert.AreEqual(expected, converter.ConvertCfg(input, OpenccConfig.S2T));
    }

    [TestMethod]
    public void InvalidUtf16RetainsReplacementEncoding()
    {
        using var converter = new OpenccFmmseg();
        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("漢\uFFFD字\uFFFD\0"),
            converter.ConvertCfgToUtf8Z("汉\uD800字\uDC00", 1));
        Assert.AreEqual("漢\uFFFD字\uFFFD", converter.Convert("汉\uD800字\uDC00", OpenccConfig.S2T));
    }

    [TestMethod]
    [DataRow("很長的自訂字串𠀀😀")]
    [DataRow("短")]
    public void CustomOutputHasExactSizeAndReturnedArrayIsIndependent(string target)
    {
        var spec = new CustomDictSpec(DictSlot.STPhrases, CustomDictMode.Append,
            new[] { KeyValuePair.Create("汉字转换", target) });
        using var converter = new OpenccFmmseg(new[] { spec });
        var first = converter.ConvertCfgToUtf8Z("汉字转换", 1);
        var expected = Encoding.UTF8.GetBytes(target + "\0");
        CollectionAssert.AreEqual(expected, first);
        Assert.AreEqual(target, converter.Convert("汉字转换", "s2t"));
        Assert.AreEqual(target, converter.ConvertCfg("汉字转换", OpenccConfig.S2T));
        first[0] = 0;
        CollectionAssert.AreEqual(expected, converter.ConvertCfgToUtf8Z("汉字转换", 1));
    }
}
