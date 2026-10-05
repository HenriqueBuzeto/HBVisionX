using System;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Xml;
using System.Xml.Linq;
using System.Linq;
using FluentAssertions;
using OticaSaas.Application.Services.Purchases;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class NfeParserSignatureTests
    {
        private readonly NfeSignatureValidator _validator;

        public NfeParserSignatureTests()
        {
            _validator = new NfeSignatureValidator();
        }

        private XmlDocument CreateBaseDocument(string id = "NFe35260712345678901234550010000000011000000000")
        {
            var doc = new XmlDocument();
            doc.LoadXml($@"<NFe xmlns=""http://www.portalfiscal.inf.br/nfe"">
  <infNFe Id=""{id}"" versao=""4.00"">
    <ide>
      <nNF>1</nNF>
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
            return doc;
        }

        private XDocument SignDocument(XmlDocument doc, RSA rsa, string referenceUri, string digestMethod = "http://www.w3.org/2001/04/xmlenc#sha256", string sigMethod = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256")
        {
            var signedXml = new SignedXml(doc)
            {
                SigningKey = rsa
            };

            var keyInfo = new KeyInfo();
            keyInfo.AddClause(new RSAKeyValue(rsa));
            signedXml.KeyInfo = keyInfo;

            var reference = new Reference
            {
                Uri = referenceUri,
                DigestMethod = digestMethod
            };
            reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
            reference.AddTransform(new XmlDsigExcC14NTransform());
            
            signedXml.AddReference(reference);
            signedXml.Signature.SignedInfo.SignatureMethod = sigMethod;
            
            signedXml.ComputeSignature();
            var xmlSignature = signedXml.GetXml();
            doc.DocumentElement.AppendChild(doc.ImportNode(xmlSignature, true));

            return XDocument.Parse(doc.OuterXml);
        }

        [Fact]
        public void ValidateSignature_WithValidSignedDocument_ReturnsValid()
        {
            using var rsa = RSA.Create(2048);
            var doc = CreateBaseDocument();
            var xdoc = SignDocument(doc, rsa, "#NFe35260712345678901234550010000000011000000000");

            var status = _validator.ValidateSignature(xdoc);
            status.Should().Be("VALID");
        }

        [Fact]
        public void ValidateSignature_WithAlteredContentPostSignature_ReturnsInvalid()
        {
            using var rsa = RSA.Create(2048);
            var doc = CreateBaseDocument();
            var xdoc = SignDocument(doc, rsa, "#NFe35260712345678901234550010000000011000000000");

            // Alter invoice number
            var nNf = xdoc.Descendants(XNamespace.Get("http://www.portalfiscal.inf.br/nfe") + "nNF").First();
            nNf.Value = "2";

            var status = _validator.ValidateSignature(xdoc);
            status.Should().Be("INVALID");
        }

        [Fact]
        public void ValidateSignature_WithExternalReference_ReturnsInvalid()
        {
            using var rsa = RSA.Create(2048);
            var doc = CreateBaseDocument();
            // Sign with valid local reference first
            var xdoc = SignDocument(doc, rsa, "#NFe35260712345678901234550010000000011000000000");

            // Manipulate the URI to target an external site
            var xmlStr = xdoc.ToString();
            xmlStr = xmlStr.Replace("URI=\"#NFe35260712345678901234550010000000011000000000\"", "URI=\"http://external.site/malicious.xml\"");
            var manipulatedDoc = XDocument.Parse(xmlStr);

            var status = _validator.ValidateSignature(manipulatedDoc);
            status.Should().Be("INVALID");
        }

        [Fact]
        public void ValidateSignature_WithDuplicateIdElements_ReturnsInvalid()
        {
            using var rsa = RSA.Create(2048);
            var doc = CreateBaseDocument();
            var xdoc = SignDocument(doc, rsa, "#NFe35260712345678901234550010000000011000000000");

            // Inject a duplicate infNFe node with the same ID (XML Signature Wrapping attempt)
            var nfeNs = XNamespace.Get("http://www.portalfiscal.inf.br/nfe");
            var duplicateNode = new XElement(nfeNs + "infNFe",
                new XAttribute("Id", "NFe35260712345678901234550010000000011000000000"),
                new XElement(nfeNs + "ide", new XElement(nfeNs + "nNF", "999"))
            );
            xdoc.Root?.Add(duplicateNode);

            var status = _validator.ValidateSignature(xdoc);
            status.Should().Be("INVALID");
        }

        [Fact]
        public void ValidateSignature_WithWeakDigestMethodMD5_ReturnsUnsupportedAlgorithm()
        {
            using var rsa = RSA.Create(2048);
            var doc = CreateBaseDocument();
            var xdoc = SignDocument(doc, rsa, "#NFe35260712345678901234550010000000011000000000", 
                digestMethod: "http://www.w3.org/2001/04/xmldsig-more#md5");

            var status = _validator.ValidateSignature(xdoc);
            status.Should().Be("UNSUPPORTED_ALGORITHM");
        }
    }
}
