using System.Diagnostics;
using System.Text;
// using System.Reflection;
using OpenccFmmsegLib;

namespace OpenccFmmsegLibTests;

[TestClass]
public sealed class OpenccFmmsegTests
{
    private readonly OpenccFmmseg _opencc = new();

    [TestMethod]
    public void Convert_Test()
    {
        var result = _opencc.Convert("龙马精神", "s2t");
        Assert.AreEqual("龍馬精神", result);
    }

    [TestMethod]
    public void Convert_s2twp_Test()
    {
        var result = _opencc.Convert("这是一项意大利商务项目", "s2twp");
        Assert.AreEqual("這是一項義大利商務專案", result);
    }

    [TestMethod]
    public void ConvertWithPunct_Test()
    {
        var result = _opencc.Convert("“龙马精神”", "s2tw", true);
        Assert.AreEqual("「龍馬精神」", result);
    }

    [TestMethod]
    public void Change_Conversion_Test()
    {
        var result = _opencc.Convert("龙马精神", OpenccConfig.S2T);
        Assert.AreEqual("龍馬精神", result);
        var result1 = _opencc.Convert("龍馬精神", OpenccConfig.T2S);
        Assert.AreEqual("龙马精神", result1);
    }

    [TestMethod]
    public void ZhoCheck_Test()
    {
        var result = _opencc.ZhoCheck("龙马精神");
        Assert.AreEqual(2, result);
    }

    [TestMethod]
    public void last_error_Test()
    {
        var result = OpenccFmmseg.LastError();
        Trace.Assert(result is "No error" or "");
    }

    // ----------------------------
    // NEW TESTS: ConvertCfg
    // ----------------------------

    [TestMethod]
    public void ConvertCfg_s2t_Test()
    {
        // S2T expected numeric = 0 (per your enum)
        var result = _opencc.ConvertCfg("龙马精神", OpenccConfig.S2T);
        Assert.AreEqual("龍馬精神", result);
    }

    [TestMethod]
    public void ConvertCfg_Enum_s2twp_Test()
    {
        var result = _opencc.ConvertCfg("这是一项意大利商务项目", OpenccConfig.S2TWP);
        Assert.AreEqual("這是一項義大利商務專案", result);
    }

    [TestMethod]
    public void ConvertCfg_WithPunct_Test()
    {
        var result = _opencc.ConvertCfg("“龙马精神”", OpenccConfig.S2TWP, punctuation: true);
        Assert.AreEqual("「龍馬精神」", result);
    }

    // Native v0.11.5 stores the last error per calling thread, so this test is safe
    // to run in parallel as long as LastError() is read immediately on the same thread.
    [TestMethod]
    public void ConvertCfg_InvalidConfig_ReturnsErrorString_AndSetsLastError()
    {
        // Intentionally invalid
        const int invalidCfg = 999999;

        var result = _opencc.ConvertCfg("龙马精神", invalidCfg);

        // Contract: should return an allocated error string, not NULL (unless OOM/NULL inputs)
        Assert.IsFalse(string.IsNullOrEmpty(result));

        // Expect format: "Invalid config: <value>"
        // Use Contains instead of strict equals to avoid minor wording differences.
        Assert.Contains("Invalid config", result);
        Assert.Contains(invalidCfg.ToString(), result);

        // Also stored internally and retrievable via opencc_last_error()
        var last = OpenccFmmseg.LastError();
        Assert.Contains("Invalid config", last);
        Assert.Contains(invalidCfg.ToString(), last);
    }

    [TestMethod]
    [DataRow(0, "Invalid config: 0")]
    [DataRow(-1, "Invalid config: 4294967295")]
    [DataRow(9999, "Invalid config: 9999")]
    public void ConvertCfg_InvalidIdRetainsExactDiagnosticAndRecovers(int config, string expected)
    {
        using var converter = new OpenccFmmseg();
        Assert.AreEqual(expected, converter.ConvertCfg("汉字", config));
        Assert.AreEqual(expected, converter.ConvertCfg("汉字", (OpenccConfig)config));
        Assert.AreEqual(expected, OpenccFmmseg.LastError());
        Assert.AreEqual(string.Empty, converter.ConvertCfg(string.Empty, config));
        Assert.AreEqual(expected, OpenccFmmseg.LastError());
        Assert.AreEqual("漢字", converter.ConvertCfg("汉字", OpenccConfig.S2T));
        Assert.AreEqual("No error", OpenccFmmseg.LastError());
    }

    [TestMethod]
    public void ConvertCfg_NullOrEmptyInput_ReturnsEmptyString()
    {
        // Matches existing Convert() early return behavior
        var r1 = _opencc.ConvertCfg("", OpenccConfig.S2T);
        Assert.AreEqual(string.Empty, r1);

        // If allow null inputs in signature, uncomment this:
        var r2 = _opencc.ConvertCfg(null, OpenccConfig.S2T);
        Assert.AreEqual(string.Empty, r2);
    }

    [TestMethod]
    [DataRow(0, DisplayName = "Convert(string, string, bool)")]
    [DataRow(1, DisplayName = "Convert(string, OpenccConfig, bool)")]
    [DataRow(2, DisplayName = "ConvertCfg(string, int, bool)")]
    [DataRow(3, DisplayName = "ConvertCfg(string, OpenccConfig, bool)")]
    public void EmptyInput_AfterDispose_ThrowsObjectDisposedException(int overload)
    {
        var opencc = new OpenccFmmseg();
        opencc.Dispose();

        Assert.ThrowsExactly<ObjectDisposedException>(() =>
        {
            _ = overload switch
            {
                0 => opencc.Convert(string.Empty, "s2t"),
                1 => opencc.Convert(string.Empty, OpenccConfig.S2T),
                2 => opencc.ConvertCfg(string.Empty, (int)OpenccConfig.S2T),
                3 => opencc.ConvertCfg(string.Empty, OpenccConfig.S2T),
                _ => throw new ArgumentOutOfRangeException(nameof(overload))
            };
        });
    }

    [TestMethod]
    public void ToCanonicalName_ReturnsExpectedCanonicalNames()
    {
        Assert.AreEqual("s2t", OpenccConfig.S2T.ToCanonicalName());
        Assert.AreEqual("s2tw", OpenccConfig.S2TW.ToCanonicalName());
        Assert.AreEqual("s2twp", OpenccConfig.S2TWP.ToCanonicalName());
        Assert.AreEqual("s2hk", OpenccConfig.S2HK.ToCanonicalName());

        Assert.AreEqual("t2s", OpenccConfig.T2S.ToCanonicalName());
        Assert.AreEqual("t2tw", OpenccConfig.T2TW.ToCanonicalName());
        Assert.AreEqual("t2twp", OpenccConfig.T2TWP.ToCanonicalName());
        Assert.AreEqual("t2hk", OpenccConfig.T2HK.ToCanonicalName());

        Assert.AreEqual("tw2s", OpenccConfig.TW2S.ToCanonicalName());
        Assert.AreEqual("tw2sp", OpenccConfig.TW2SP.ToCanonicalName());
        Assert.AreEqual("tw2t", OpenccConfig.TW2T.ToCanonicalName());
        Assert.AreEqual("tw2tp", OpenccConfig.TW2TP.ToCanonicalName());

        Assert.AreEqual("hk2s", OpenccConfig.HK2S.ToCanonicalName());
        Assert.AreEqual("hk2t", OpenccConfig.HK2T.ToCanonicalName());

        Assert.AreEqual("jp2t", OpenccConfig.JP2T.ToCanonicalName());
        Assert.AreEqual("t2jp", OpenccConfig.T2JP.ToCanonicalName());
    }

    [TestClass]
    public sealed class OpenccNativeConfigTests
    {
        [TestMethod]
        public void NativeConfigNameToId_ConfigNameToIdNative_Works_And_IsCaseInsensitive()
        {
            var ok = OpenccFmmseg.ConfigNameToIdNative("S2TWP", out var config);
            Assert.IsTrue(ok, "ConfigNameToIdNative should succeed for valid canonical name.");
            Assert.AreEqual(OpenccConfig.S2TWP, config);

            ok = OpenccFmmseg.ConfigNameToIdNative("S2HKP", out config);
            Assert.IsTrue(ok, "Native v0.11.1 should support s2hkp.");
            Assert.AreEqual(OpenccConfig.S2HKP, config);

            ok = OpenccFmmseg.ConfigNameToIdNative("hk2sp", out config);
            Assert.IsTrue(ok, "Native v0.11.1 should support hk2sp.");
            Assert.AreEqual(OpenccConfig.HK2SP, config);

            // whitespace / invalid
            ok = OpenccFmmseg.ConfigNameToIdNative("   ", out config);
            Assert.IsFalse(ok);

            ok = OpenccFmmseg.ConfigNameToIdNative("not-a-config", out config);
            Assert.IsFalse(ok);
        }

        [TestMethod]
        public void NativeConfigIdToName_ConfigIdToNameNative_Works_And_RoundTrips()
        {
            // id -> name
            var ok = OpenccFmmseg.ConfigIdToNameNative(OpenccConfig.T2HK, out var name);

            Assert.IsTrue(ok, "ConfigIdToNameNative should succeed for valid configId.");
            Assert.IsFalse(string.IsNullOrEmpty(name));
            Assert.AreEqual("t2hk", name, "Native should return canonical lowercase name.");

            // name -> id roundtrip
            ok = OpenccFmmseg.ConfigNameToIdNative(name, out var round);

            Assert.IsTrue(ok, "ConfigNameToIdNative should succeed for name returned by native.");
            Assert.AreEqual(OpenccConfig.T2HK, round);

            // invalid id (cast) should fail
            ok = OpenccFmmseg.ConfigIdToNameNative((OpenccConfig)999999, out name);
            Assert.IsFalse(ok, "ConfigIdToNameNative should fail for invalid enum value.");
            Assert.AreEqual(string.Empty, name);
        }

        [TestMethod]
        public void AbiNoAndVersionStringTest()
        {
            var abiNum = OpenccFmmseg.GetNativeAbiNumber();
            var abiVersion = OpenccFmmseg.GetNativeVersionString();

            Assert.AreEqual(1, abiNum, "AbiNum should be 1.");

            Assert.IsFalse(string.IsNullOrWhiteSpace(abiVersion), "Version string should not be empty.");

            var parts = abiVersion.Split('.');
            Assert.HasCount(4, parts, "Version should have format x.y.z.rev.");

            foreach (var part in parts)
            {
                Assert.IsTrue(
                    int.TryParse(part, out var value) && value >= 0,
                    $"Version component '{part}' must be a non-negative integer."
                );
            }

            Assert.IsTrue(
                Version.TryParse(abiVersion, out var nativeVersion) &&
                nativeVersion >= new Version(0, 11, 0),
                $"Native library version {abiVersion} must be 0.11.0 or later."
            );
        }
    }

    [TestClass]
    public class OpenccFmmsegUtf8MemTests
    {
        private const string Input = "春眠不觉晓，处处闻啼鸟";
        private const string Expected = "春眠不覺曉，處處聞啼鳥";

        private static OpenccFmmseg CreateOpencc()
        {
            return new OpenccFmmseg();
        }

        [TestMethod]
        public void ConvertCfgToUtf8Z_S2T_ReturnsUtf8Z_WithExpectedText()
        {
            using var opencc = CreateOpencc();
            const int cfg = (int)OpenccConfig.S2T;

            var utf8Z = opencc.ConvertCfgToUtf8Z(Input, cfg, punctuation: false);

            Assert.IsNotNull(utf8Z);
            Assert.IsGreaterThanOrEqualTo(1, utf8Z.Length, "UTF-8Z output must have at least a trailing NUL byte.");
            Assert.AreEqual(0, utf8Z[^1], "UTF-8Z output must be NUL-terminated.");

            // Decode excluding trailing '\0'
            var s = Encoding.UTF8.GetString(utf8Z, 0, utf8Z.Length - 1);
            Assert.AreEqual(Expected, s, "Converted string mismatch (S2T).");

            // Punctuation should remain the fullwidth comma for S2T.
            Assert.Contains("，", s, "Expected punctuation '，' to remain unchanged for this test case.");
        }

        [TestMethod]
        public void TryConvertCfgToUtf8_S2T_SizeQuery_ExactWrite_AndTooSmallBuffer()
        {
            using var opencc = CreateOpencc();
            const int cfg = (int)OpenccConfig.S2T;

            // 1) Size-query via empty destination: should return false (too small),
            // but must still report requiredBytes.
            var empty = Span<byte>.Empty;
            var okQuery = opencc.TryConvertCfgToUtf8(
                Input,
                cfg,
                punctuation: false,
                destination: empty,
                out var requiredBytes);

            Assert.IsFalse(okQuery, "Empty destination should fail (too small), but still provide requiredBytes.");
            Assert.IsGreaterThan(0, requiredBytes, "requiredBytes must be > 0.");
            Assert.IsGreaterThanOrEqualTo(1, requiredBytes, "requiredBytes must include trailing NUL.");

            // 2) Too-small buffer (requiredBytes - 1) should fail and keep requiredBytes stable
            if (requiredBytes > 1)
            {
                var tooSmall = new byte[requiredBytes - 1];
                var okTooSmall = opencc.TryConvertCfgToUtf8(
                    Input,
                    cfg,
                    punctuation: false,
                    destination: tooSmall,
                    out var requiredBytes2);

                Assert.IsFalse(okTooSmall, "Buffer smaller than required must fail.");
                Assert.AreEqual(requiredBytes, requiredBytes2,
                    "requiredBytes should remain consistent across calls.");
            }

            // 3) Exact-sized buffer should succeed
            var dst = new byte[requiredBytes];
            var okWrite = opencc.TryConvertCfgToUtf8(
                Input,
                cfg,
                punctuation: false,
                destination: dst,
                out var requiredBytes3);

            Assert.IsTrue(okWrite, "Exact-sized buffer should succeed.");
            Assert.AreEqual(requiredBytes, requiredBytes3,
                "requiredBytes should match the exact buffer size used.");

            // Must be NUL-terminated
            Assert.AreEqual(0, dst[^1], "Destination must end with NUL byte.");

            // Decode excluding trailing '\0'
            var converted = Encoding.UTF8.GetString(dst, 0, dst.Length - 1);
            Assert.AreEqual(Expected, converted, "Converted string mismatch (S2T).");

            // Sanity: should differ from input due to 覺曉 conversion
            Assert.AreNotEqual(Input, converted, "S2T conversion should modify the string for this input.");
            Assert.Contains("覺曉", converted, "Expected substring '覺曉' not found in conversion output.");
        }

        [TestMethod]
        public void TryConvertCfgToUtf8_EmptyInput_WritesSingleNul()
        {
            using var opencc = CreateOpencc();
            var cfg = (int)OpenccConfig.S2T;

            var dst = new byte[1];
            var ok = opencc.TryConvertCfgToUtf8(
                input: "",
                configId: cfg,
                punctuation: false,
                destination: dst,
                out var requiredBytes);

            Assert.IsTrue(ok, "Empty input should succeed when destination has at least 1 byte.");
            Assert.AreEqual(1, requiredBytes, "Empty input requires exactly 1 byte (NUL).");
            Assert.AreEqual(0, dst[0], "Empty input output must be a single NUL byte.");
        }

        [TestMethod]
        public void InvalidConfigId_ShouldFail_AndSetLastError()
        {
            using var opencc = CreateOpencc();
            const int invalidCfg = 9999;

            // --- (A) ConvertCfgToUtf8Z: wrapper throws on invalid config

            InvalidOperationException? ex = null;

            try
            {
                _ = opencc.ConvertCfgToUtf8Z(Input, invalidCfg, punctuation: false);
                Assert.Fail("Expected InvalidOperationException for invalid configId.");
            }
            catch (InvalidOperationException e)
            {
                ex = e;
            }

            Assert.IsNotNull(ex);
            Assert.Contains("invalid config", ex.Message.ToLowerInvariant());
            Assert.Contains(invalidCfg.ToString(), ex.Message);

            // Read immediately on the same calling thread as required by the native contract.
            var err = OpenccFmmseg.LastError();
            Assert.IsFalse(string.IsNullOrWhiteSpace(err), "LastError should be set after invalid config failure.");
            Assert.Contains("invalid config", err.ToLowerInvariant());
            Assert.Contains(invalidCfg.ToString(), err);

            // --- (B) TryConvertCfgToUtf8: should report required bytes and fail
            var empty = Span<byte>.Empty;
            var okQuery = opencc.TryConvertCfgToUtf8(
                Input,
                invalidCfg,
                punctuation: false,
                destination: empty,
                out var requiredBytes);

            Assert.IsFalse(okQuery, "Invalid config should fail TryConvertCfgToUtf8.");
            Assert.IsGreaterThanOrEqualTo(0, requiredBytes,
                "requiredBytes should be set (may be 0 depending on native behavior).");

            var err2 = OpenccFmmseg.LastError();
            Assert.IsFalse(string.IsNullOrWhiteSpace(err2));
            Assert.Contains("invalid config", err2.ToLowerInvariant());
            Assert.Contains(invalidCfg.ToString(), err2);
        }
    }

    [TestClass]
    public class OpenccFmmsegConversionTests
    {
        private const string Input =
            "意大利罗浮宫里收藏的“蒙娜丽莎的微笑”画像是旷世之作。";

        private const string Expected =
            "義大利羅浮宮裡收藏的「蒙娜麗莎的微笑」畫像是曠世之作。";

        [TestMethod]
        public void ConvertCfg_WithOpenccConfigEnum_ReturnsExpectedText()
        {
            using var opencc = new OpenccFmmseg();

            var result = opencc.ConvertCfg(
                Input,
                OpenccConfig.S2TWP,
                punctuation: true);

            Assert.AreEqual(Expected, result);
        }

        [TestMethod]
        public void ConvertCfg_WithEnumVariable_ReturnsExpectedText()
        {
            using var opencc = new OpenccFmmseg();
            const OpenccConfig config = OpenccConfig.S2TWP;

            var result = opencc.ConvertCfg(
                Input,
                config,
                punctuation: true);

            Assert.AreEqual(Expected, result);
        }

        [TestMethod]
        public void ConvertCfg_WithNumericConfigId_ReturnsExpectedText()
        {
            using var opencc = new OpenccFmmseg();
            const int configId = (int)OpenccConfig.S2TWP;

            var result = opencc.ConvertCfg(
                Input,
                configId,
                punctuation: true);

            Assert.AreEqual(Expected, result);
        }

        [TestMethod]
        public void ConvertCfgToUtf8Z_ReturnsExpectedBytes()
        {
            using var opencc = new OpenccFmmseg();

            var bytes = opencc.ConvertCfgToUtf8Z(
                Input,
                (int)OpenccConfig.S2TWP,
                punctuation: true);

            Assert.IsGreaterThanOrEqualTo(1, bytes.Length);
            Assert.AreEqual(0, bytes[^1], "Returned buffer must be NUL-terminated.");

            var actual = new UTF8Encoding(false, true).GetString(bytes, 0, bytes.Length - 1);

            Assert.AreEqual(Expected, actual);
        }

        [TestMethod]
        public void DeprecatedConversionAliases_StillForwardCorrectly()
        {
            using var opencc = new OpenccFmmseg();

#pragma warning disable CS0618 // Intentionally exercise deprecated compatibility aliases.
            var result = opencc.ConvertCfgMemLen(
                Input,
                (int)OpenccConfig.S2TWP,
                punctuation: true);

            var bytes = opencc.ConvertCfgMemLenToUtf8Z(
                Input,
                (int)OpenccConfig.S2TWP,
                punctuation: true);
#pragma warning restore CS0618

            Assert.AreEqual(Expected, result);
            Assert.IsGreaterThanOrEqualTo(1, bytes.Length);
            Assert.AreEqual(0, bytes[^1], "Returned buffer must be NUL-terminated.");

            var actual = new UTF8Encoding(false, true).GetString(bytes, 0, bytes.Length - 1);
            Assert.AreEqual(Expected, actual);
        }
    }
}