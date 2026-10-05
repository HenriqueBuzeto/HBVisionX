using System;
using System.IO;
using System.Text;
using FluentAssertions;
using OticaSaas.Application.Services.Purchases;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class NfeAuthorizationTests
    {
        private readonly NfeParserService _parser;

        public NfeAuthorizationTests()
        {
            var sigValidator = new NfeSignatureValidator();
            _parser = new NfeParserService(sigValidator);
        }

        private string CreateXml(string accessKey, string? protocolCStat = null, string? protocolKey = null)
        {
            var xml = new StringBuilder();
            if (protocolCStat != null)
            {
                xml.Append(@"<nfeProc xmlns=""http://www.portalfiscal.inf.br/nfe"" versao=""4.00"">");
            }
            xml.Append($@"<NFe xmlns=""http://www.portalfiscal.inf.br/nfe"">
  <infNFe Id=""NFe{accessKey}"" versao=""4.00"">
    <ide>
      <nNF>12345</nNF>
      <serie>1</serie>
      <mod>55</mod>
      <finNFe>1</finNFe>
      <natOp>COMPRA</natOp>
      <dhEmi>2026-07-31T12:00:00-03:00</dhEmi>
    </ide>
    <emit>
      <CNPJ>12345678000199</CNPJ>
      <xNome>Fornecedor</xNome>
    </emit>
    <dest>
      <CNPJ>98765432000188</CNPJ>
      <xNome>Destinatario</xNome>
    </dest>
  </infNFe>
</NFe>");
            if (protocolCStat != null)
            {
                xml.Append($@"<protNFe versao=""4.00"">
  <infProt>
    <tpAmb>1</tpAmb>
    <verAplic>SP_NFE_PL_009</verAplic>
    <chNFe>{protocolKey ?? accessKey}</chNFe>
    <dhRecbto>2026-07-31T12:05:00-03:00</dhRecbto>
    <nProt>135260000000001</nProt>
    <digVal>digValDigest</digVal>
    <cStat>{protocolCStat}</cStat>
    <xMotivo>Autorizado o uso da NF-e</xMotivo>
  </infProt>
</protNFe>");
                xml.Append("</nfeProc>");
            }
            return xml.ToString();
        }

        [Fact]
        public void Parse_WithValidProtocolAndStat100_ReturnsAuthorized()
        {
            var key = "35260712345678901234550010000000011000000000";
            var xml = CreateXml(key, protocolCStat: "100");

            var result = _parser.Parse(xml);
            result.AuthorizationStatus.Should().Be("AUTHORIZED");
            result.AccessKey.Should().Be(key);
            result.AuthorizationProtocol.Should().Be("135260000000001");
            result.AuthorizationCode.Should().Be("100");
        }

        [Fact]
        public void Parse_WithoutProtocol_ReturnsPendingSefaz()
        {
            var key = "35260712345678901234550010000000011000000000";
            var xml = CreateXml(key, protocolCStat: null);

            var result = _parser.Parse(xml);
            result.AuthorizationStatus.Should().Be("PENDING_SEFAZ");
            result.AccessKey.Should().Be(key);
        }

        [Fact]
        public void Parse_WithDivergentKeys_ReturnsInvalid()
        {
            var key1 = "35260712345678901234550010000000011000000000";
            var key2 = "35260712345678901234550010000000011000000001";
            var xml = CreateXml(key1, protocolCStat: "100", protocolKey: key2);

            var result = _parser.Parse(xml);
            result.AuthorizationStatus.Should().Be("INVALID");
        }

        [Fact]
        public void Parse_WithNon100StatCode_ReturnsNotAuthorized()
        {
            var key = "35260712345678901234550010000000011000000000";
            var xml = CreateXml(key, protocolCStat: "204"); // Duplicated key or other rejection code

            var result = _parser.Parse(xml);
            result.AuthorizationStatus.Should().Be("NOT_AUTHORIZED");
        }
    }
}
