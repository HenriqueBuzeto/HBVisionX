using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using OticaSaas.Application.Services.Purchases;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class NfeParserSecurityTests
    {
        private readonly NfeParserService _parser;

        public NfeParserSecurityTests()
        {
            // Simple mock signature validator
            var signatureValidator = new NfeSignatureValidator();
            _parser = new NfeParserService(signatureValidator);
        }

        [Fact]
        public void Parse_WithNestedDepthExceedingLimit_ThrowsInvalidOperationException()
        {
            // Generate XML with depth 35
            var sb = new StringBuilder();
            sb.Append("<NFe xmlns=\"http://www.portalfiscal.inf.br/nfe\">");
            for (int i = 0; i < 35; i++)
            {
                sb.Append($"<Nested{i}>");
            }
            for (int i = 34; i >= 0; i--)
            {
                sb.Append($"</Nested{i}>");
            }
            sb.Append("</NFe>");

            var options = new NfeImportOptions { MaxXmlDepth = 32 };
            
            Action act = () => _parser.Parse(sb.ToString(), options);
            act.Should().Throw<InvalidOperationException>()
               .WithMessage("*Profundidade máxima*");
        }

        [Fact]
        public void Parse_WithFileLengthExceedingLimit_ThrowsInvalidOperationException()
        {
            var options = new NfeImportOptions { MaxFileSizeBytes = 100 };
            var xml = new string('A', 200);

            Action act = () => _parser.Parse(xml, options);
            act.Should().Throw<InvalidOperationException>()
               .WithMessage("*excede o limite máximo*");
        }

        [Fact]
        public void Parse_WithZipOrMimePreamble_ThrowsArgumentException()
        {
            var options = new NfeImportOptions();
            var pkXml = "PK\x03\x04somezipcontent";
            var mimeXml = "MIME-Version: 1.0...";

            Action actPk = () => _parser.Parse(pkXml, options);
            actPk.Should().Throw<ArgumentException>()
                 .WithMessage("*Mime-type ou compressão*");

            Action actMime = () => _parser.Parse(mimeXml, options);
            actMime.Should().Throw<ArgumentException>()
                   .WithMessage("*Mime-type ou compressão*");
        }

        [Fact]
        public void Parse_WithDtdDeclaration_ThrowsXmlExceptionOrProhibited()
        {
            var options = new NfeImportOptions();
            var xmlWithDtd = @"<?xml version=""1.0"" encoding=""utf-8""?>
<!DOCTYPE NFe [
  <!ENTITY xxe SYSTEM ""file:///etc/passwd"">
]>
<NFe xmlns=""http://www.portalfiscal.inf.br/nfe"">
  <infNFe Id=""NFe35260712345678901234550010000000011000000000"" versao=""4.00"">
    <ide>
      <nNF>1</nNF>
    </ide>
  </infNFe>
</NFe>";

            Action act = () => _parser.Parse(xmlWithDtd, options);
            // EF/XML Parser should prohibit DtdProcessing
            act.Should().Throw<System.Xml.XmlException>();
        }
    }
}
