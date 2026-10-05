using System;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Security.Cryptography.Xml;

namespace OticaSaas.Application.Services.Purchases
{
    public class NfeSignatureValidator : INfeSignatureValidator
    {
        public string ValidateSignature(XDocument doc)
        {
            if (doc == null) return "MISSING";

            var xmlDoc = new XmlDocument { PreserveWhitespace = true };
            using (var reader = doc.CreateReader())
            {
                xmlDoc.Load(reader);
            }

            var nsmgr = new XmlNamespaceManager(xmlDoc.NameTable);
            nsmgr.AddNamespace("nfe", "http://www.portalfiscal.inf.br/nfe");
            nsmgr.AddNamespace("ds", "http://www.w3.org/2000/09/xmldsig#");

            // 1. Ensure exactly one signature node exists
            var signatureNodes = xmlDoc.SelectNodes("//ds:Signature", nsmgr);
            if (signatureNodes == null || signatureNodes.Count == 0)
            {
                return "MISSING";
            }
            if (signatureNodes.Count > 1)
            {
                return "INVALID"; // Multiple signatures are ambiguous and blocked
            }

            var signatureNode = signatureNodes[0] as XmlElement;
            if (signatureNode == null)
            {
                return "INVALID";
            }

            // 2. Validate reference matches infNFe ID exactly and anti-wrapping constraints
            try
            {
                var signedXml = new SignedXml(xmlDoc);
                signedXml.LoadXml(signatureNode);

                // Check signature references
                if (signedXml.Signature?.SignedInfo?.References?.Count != 1)
                {
                    return "INVALID"; // Must reference exactly one node (the infNFe)
                }

                var reference = signedXml.Signature?.SignedInfo?.References?.Cast<Reference>().FirstOrDefault();
                if (reference == null) return "INVALID";
                var uri = reference.Uri;

                if (string.IsNullOrEmpty(uri) || !uri.StartsWith("#"))
                {
                    return "INVALID"; // Must be local reference (anti-external reference)
                }

                var targetId = uri.Substring(1);

                // 3. Prevent duplicate ID collision attacks (Signature Wrapping check)
                var elementsWithId = xmlDoc.SelectNodes($"//*[@Id='{targetId}']");
                if (elementsWithId == null || elementsWithId.Count != 1)
                {
                    return "INVALID"; // Duplicate IDs or ID not found is blocked
                }

                var signedElement = elementsWithId[0] as XmlElement;
                if (signedElement == null || signedElement.LocalName != "infNFe" || signedElement.NamespaceURI != "http://www.portalfiscal.inf.br/nfe")
                {
                    return "INVALID"; // Must target infNFe in correct namespace
                }

                // 4. Validate signed element is within the NFe node hierarchy
                var parentNfe = signedElement.ParentNode as XmlElement;
                if (parentNfe == null || parentNfe.LocalName != "NFe" || parentNfe.NamespaceURI != "http://www.portalfiscal.inf.br/nfe")
                {
                    return "INVALID";
                }

                // 5. Algorithm restrictions (block MD5 and weak algorithms)
                var digestMethod = reference.DigestMethod;
                if (string.IsNullOrEmpty(digestMethod) || digestMethod.Contains("md5") || digestMethod.Contains("MD5") || digestMethod.Contains("sha1") || digestMethod.Contains("SHA1"))
                {
                    return "UNSUPPORTED_ALGORITHM";
                }

                var signatureMethod = signedXml.Signature.SignedInfo.SignatureMethod;
                if (string.IsNullOrEmpty(signatureMethod) || signatureMethod.Contains("md5") || signatureMethod.Contains("MD5") || signatureMethod.Contains("sha1") || signatureMethod.Contains("SHA1"))
                {
                    return "UNSUPPORTED_ALGORITHM";
                }

                // Recalculate digest and verify signature
                bool isValid = signedXml.CheckSignature();
                return isValid ? "VALID" : "INVALID";
            }
            catch (Exception)
            {
                return "INVALID";
            }
        }
    }
}
