using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using OticaSaas.Application.Common;
using Xunit;

namespace OticaSaas.Api.Tests.Unit;

public class SafeEncodingDetectorTests
{
    static SafeEncodingDetectorTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    [Fact]
    public void DetectEncoding_WithUtf8Bom_IdentifiesUtf8Bom()
    {
        var text = "ARMAÇÃO ÓCULOS PROTEÇÃO";
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray();

        var result = SafeEncodingDetector.DetectEncoding(bytes, bytes.Length);

        result.HasBom.Should().BeTrue();
        result.EncodingName.Should().Be("UTF-8-BOM");
    }

    [Fact]
    public void DetectEncoding_WithValidUtf8AccentedPortuguese_IdentifiesUtf8()
    {
        var text = "ARMAÇÃO DE GRAU EM ACETATO CRISTAL FOTOSSENSÍVEL — JOÃO SÃO PAULO";
        var bytes = Encoding.UTF8.GetBytes(text);

        var result = SafeEncodingDetector.DetectEncoding(bytes, bytes.Length);

        result.HasBom.Should().BeFalse();
        result.EncodingName.Should().Be("UTF-8");
        result.DetectedEncoding.Should().Be(SafeEncodingDetector.StrictUtf8);
    }

    [Fact]
    public void DetectEncoding_WithPureAscii_IdentifiesStrictUtf8()
    {
        var text = "RAY-BAN AVIATOR 58-14-135 METAL GOLD SKU-12345";
        var bytes = Encoding.ASCII.GetBytes(text);

        var result = SafeEncodingDetector.DetectEncoding(bytes, bytes.Length);

        result.HasBom.Should().BeFalse();
        result.EncodingName.Should().Be("UTF-8");
    }

    [Fact]
    public void DetectEncoding_WithWindows1252AccentedBytes_FailsStrictUtf8AndIdentifiesWindows1252()
    {
        var text = "ARMAÇÃO ÓCULOS VISÃO PROTEÇÃO FOTOSSENSÍVEL";
        var win1252 = Encoding.GetEncoding(1252);
        var bytes = win1252.GetBytes(text);

        // Strict UTF-8 validation must reject these raw CP1252 bytes
        SafeEncodingDetector.IsValidStrictUtf8(bytes, 0, bytes.Length).Should().BeFalse();

        // Detector must deterministically select Windows-1252
        var result = SafeEncodingDetector.DetectEncoding(bytes, bytes.Length);
        result.EncodingName.Should().Be("Windows-1252");
        result.DetectedEncoding.WebName.Should().Be("windows-1252");

        // Reading string using detected encoding produces exact original Portuguese text
        var decoded = result.DetectedEncoding.GetString(bytes);
        decoded.Should().Be(text);
        decoded.Should().NotContain("\uFFFD");
    }

    [Fact]
    public void CreateSafeStreamReader_DecodesWindows1252StreamWithoutCorruptingCharacters()
    {
        var originalContent = "1\tARMAÇÃO TOPAZIO AZUL\t150.00\tactive\n2\tLENTE VISÃO SIMPLES RESINA\t90.00\tactive\n";
        var win1252 = Encoding.GetEncoding(1252);
        var bytes = win1252.GetBytes(originalContent);

        using var memoryStream = new MemoryStream(bytes);
        var (reader, encodingInfo) = SafeEncodingDetector.CreateSafeStreamReader(memoryStream);

        encodingInfo.EncodingName.Should().Be("Windows-1252");

        using (reader)
        {
            var line1 = reader.ReadLine();
            var line2 = reader.ReadLine();

            line1.Should().Be("1\tARMAÇÃO TOPAZIO AZUL\t150.00\tactive");
            line2.Should().Be("2\tLENTE VISÃO SIMPLES RESINA\t90.00\tactive");
            line1.Should().NotContain("\uFFFD");
            line2.Should().NotContain("\uFFFD");
        }
    }

    [Fact]
    public void NormalizeUnicode_FormC_PreservesDiacriticsAndCanonicalForm()
    {
        // "ã" as decomposed "a" + combining tilde U+0303 (NFD)
        string nfd = "Armac\u0327a\u0303o"; // "Armação" in NFD
        string nfc = SafeEncodingDetector.NormalizeUnicode(nfd);

        nfc.Should().Be("Armação");
        nfc.IsNormalized(NormalizationForm.FormC).Should().BeTrue();
    }

    [Fact]
    public void ValidUtf8Prefix_InvalidByteAfterDetectionWindow_DoesNotSilentlyCorruptOrEmitReplacementChar()
    {
        // Cria um prefixo válido de 65536 bytes (ASCII/UTF-8 puro)
        var validPrefix = new string('A', 65536);
        var prefixBytes = Encoding.UTF8.GetBytes(validPrefix);

        // Byte inválido em UTF-8 inserido logo após a janela de 64KB (ex: 0xE7 isolado do CP1252 'ç' que em UTF-8 exige continuação)
        byte[] invalidCp1252Tail = new byte[] { 0xE7, (byte)'A', (byte)'O' }; // "çAO" em Windows-1252

        var fullPayload = prefixBytes.Concat(invalidCp1252Tail).ToArray();

        using var memoryStream = new MemoryStream(fullPayload);
        var (reader, encodingInfo) = SafeEncodingDetector.CreateSafeStreamReader(memoryStream);

        // O leitor seguro utiliza StrictUtf8, portanto ao encontrar o byte inválido após 64KB,
        // ele lança DecoderFallbackException em vez de gravar U+FFFD silenciosamente
        using (reader)
        {
            var action = () => reader.ReadToEnd();
            action.Should().Throw<DecoderFallbackException>();
        }
    }
}

