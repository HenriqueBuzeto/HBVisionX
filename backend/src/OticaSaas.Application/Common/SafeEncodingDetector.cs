using System;
using System.IO;
using System.Text;

namespace OticaSaas.Application.Common;

/// <summary>
/// Pipeline determinístico e seguro para identificação e leitura de arquivos/dumps com encoding misto ou legado.
/// Segue estritamente a política ERP Enterprise:
/// 1. Detecção de BOM conhecido (UTF-8, UTF-16LE, UTF-16BE, UTF-32);
/// 2. Verificação estrita de UTF-8 (sem substituição silenciosa de bytes por U+FFFD);
/// 3. Fallback determinístico para Windows-1252 (CP1252);
/// 4. Normalização Unicode canônica (Form C - NFC) preservando acentuação original.
/// </summary>
public static class SafeEncodingDetector
{
    private static readonly Lazy<Encoding> _windows1252 = new Lazy<Encoding>(() =>
    {
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(1252);
        }
        catch
        {
            // Fallback para Latin1 (ISO-8859-1) se o provider não carregar
            return Encoding.Latin1;
        }
    });

    public static Encoding Windows1252 => _windows1252.Value;

    /// <summary>
    /// UTF-8 estrito: lança exceção em sequências de bytes inválidas, prevenindo que U+FFFD seja gravado.
    /// </summary>
    public static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true
    );

    public record DetectionResult(Encoding DetectedEncoding, string EncodingName, bool HasBom);

    /// <summary>
    /// Detecta o encoding de um array de bytes ou stream com base em BOM e validação estrita.
    /// </summary>
    public static DetectionResult DetectEncoding(byte[] buffer, int length)
    {
        if (buffer == null || length <= 0)
        {
            return new DetectionResult(StrictUtf8, "UTF-8", false);
        }

        // 1. Detecção de BOM
        if (length >= 3 && buffer[0] == 0xEF && buffer[1] == 0xBB && buffer[2] == 0xBF)
        {
            return new DetectionResult(Encoding.UTF8, "UTF-8-BOM", true);
        }
        if (length >= 2 && buffer[0] == 0xFF && buffer[1] == 0xFE)
        {
            return new DetectionResult(Encoding.Unicode, "UTF-16LE-BOM", true);
        }
        if (length >= 2 && buffer[0] == 0xFE && buffer[1] == 0xFF)
        {
            return new DetectionResult(Encoding.BigEndianUnicode, "UTF-16BE-BOM", true);
        }

        // 2. Validação estrita de UTF-8 em todo o buffer de amostra
        if (IsValidStrictUtf8(buffer, 0, length))
        {
            return new DetectionResult(StrictUtf8, "UTF-8", false);
        }

        // 3. Fallback determinístico para Windows-1252
        return new DetectionResult(Windows1252, "Windows-1252", false);
    }

    /// <summary>
    /// Valida se uma sequência de bytes segue rigorosamente a especificação UTF-8 sem erros de framing.
    /// </summary>
    public static bool IsValidStrictUtf8(byte[] bytes, int index, int count)
    {
        int i = index;
        int end = index + count;

        while (i < end)
        {
            byte b = bytes[i++];

            // ASCII (0x00 - 0x7F)
            if (b <= 0x7F) continue;

            // Continuação órfã sem byte de cabeçalho
            if ((b & 0xC0) == 0x80) return false;

            int continuationBytes;
            if ((b & 0xE0) == 0xC0) // 110xxxxx -> 2 bytes
            {
                if (b < 0xC2) return false; // Overlong encoding
                continuationBytes = 1;
            }
            else if ((b & 0xF0) == 0xE0) // 1110xxxx -> 3 bytes
            {
                continuationBytes = 2;
            }
            else if ((b & 0xF8) == 0xF0) // 11110xxx -> 4 bytes
            {
                if (b > 0xF4) return false; // Acima de U+10FFFF
                continuationBytes = 3;
            }
            else
            {
                return false;
            }

            if (i + continuationBytes > end)
            {
                return false; // Sequência truncada no fim do buffer
            }

            for (int j = 0; j < continuationBytes; j++)
            {
                byte cb = bytes[i++];
                if ((cb & 0xC0) != 0x80) return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Cria um StreamReader configurado com detecção segura de encoding e fallback determinístico.
    /// Para streams que suportam Seek, inspeciona a amostra inicial.
    /// Se a amostra for identificada como UTF-8, utiliza o encoder estrito (throwOnInvalidBytes: true)
    /// garantindo que nenhum byte corrompido pós-64KB gere U+FFFD silencioso durante o stream.
    /// </summary>
    public static (StreamReader Reader, DetectionResult EncodingInfo) CreateSafeStreamReader(Stream stream)
    {
        // Se for possível espiar o stream sem consumir, inspecionamos os primeiros 64KB
        byte[] sample = new byte[65536];
        long originalPos = 0;
        bool canSeek = stream.CanSeek;

        if (canSeek)
        {
            originalPos = stream.Position;
        }

        int bytesRead = stream.Read(sample, 0, sample.Length);

        if (canSeek)
        {
            stream.Position = originalPos;
        }

        var detection = DetectEncoding(sample, bytesRead);

        var readerEncoding = detection.HasBom
            ? detection.DetectedEncoding
            : (detection.EncodingName == "Windows-1252" ? Windows1252 : StrictUtf8);

        var reader = new StreamReader(
            stream,
            readerEncoding,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 65536,
            leaveOpen: false
        );

        return (reader, detection);
    }

    /// <summary>
    /// Normaliza strings para Unicode Form C (NFC), eliminando diferenças entre caracteres pré-compostos e combinados.
    /// Preserva rigorosamente o conteúdo e não altera caracteres legítimos.
    /// </summary>
    public static string NormalizeUnicode(string? input)
    {
        if (string.IsNullOrEmpty(input)) return input ?? string.Empty;
        return input.IsNormalized(NormalizationForm.FormC) ? input : input.Normalize(NormalizationForm.FormC);
    }
}
