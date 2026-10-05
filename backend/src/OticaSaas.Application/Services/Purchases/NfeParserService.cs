using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace OticaSaas.Application.Services.Purchases
{
    public class NfeParserService : INfeParserService
    {
        private static readonly XNamespace NfeNs = "http://www.portalfiscal.inf.br/nfe";
        private readonly INfeSignatureValidator _signatureValidator;

        public NfeParserService(INfeSignatureValidator signatureValidator)
        {
            _signatureValidator = signatureValidator;
        }

        public ParsedNfe Parse(string xmlContent, NfeImportOptions? options = null)
        {
            options ??= new NfeImportOptions();

            // 1. Streaming validation for security limits
            ValidateXmlLimitsAndSecurity(xmlContent, options);

            // 2. Parse using LINQ to XML
            var doc = XDocument.Parse(xmlContent);
            var root = doc.Root;
            if (root == null)
            {
                throw new ArgumentException("XML vazio ou malformado.");
            }

            // Enforce strict root element name and namespace
            var allowedRoots = new[] { "nfeProc", "NFe", "procEventoNFe", "evento" };
            if (!allowedRoots.Contains(root.Name.LocalName))
            {
                throw new ArgumentException($"Elemento raiz '{root.Name.LocalName}' não é permitido.");
            }

            if (root.Name.Namespace != NfeNs && root.Descendants(NfeNs + "infNFe").FirstOrDefault() == null)
            {
                throw new ArgumentException("Namespace oficial da NF-e não localizado ou incorreto.");
            }

            // Enforce Layout Version 4.00 Check
            var infNfeNode = doc.Descendants(NfeNs + "infNFe").FirstOrDefault();
            var layoutVersao = infNfeNode?.Attribute("versao")?.Value;
            if (layoutVersao != "4.00")
            {
                throw new ArgumentException($"Versão do layout '{layoutVersao}' não é suportada. Somente versão 4.00 é permitida.");
            }

            var parsed = new ParsedNfe
            {
                SchemaValidationStatus = "VALIDATED"
            };

            // 3. Cryptographic Signature Validation via injected validator
            parsed.SignatureStatus = _signatureValidator.ValidateSignature(doc);

            // 4. Extract Header
            var ide = doc.Descendants(NfeNs + "ide").FirstOrDefault();
            if (ide == null)
            {
                throw new ArgumentException("Nó <ide> não encontrado no XML.");
            }

            parsed.InvoiceNumber = ide.Element(NfeNs + "nNF")?.Value ?? throw new ArgumentException("Número da NF não encontrado.");
            parsed.Series = ide.Element(NfeNs + "serie")?.Value ?? "1";
            parsed.Model = ide.Element(NfeNs + "mod")?.Value ?? "55";
            parsed.Purpose = ide.Element(NfeNs + "finNFe")?.Value ?? "1";
            parsed.OperationNature = ide.Element(NfeNs + "natOp")?.Value ?? "COMPRA";

            var issueDateStr = ide.Element(NfeNs + "dhEmi")?.Value ?? ide.Element(NfeNs + "dEmi")?.Value;
            if (issueDateStr == null)
            {
                throw new ArgumentException("Data de emissão não encontrada.");
            }
            parsed.IssueDate = DateTime.Parse(issueDateStr);

            var opDateStr = ide.Element(NfeNs + "dhSaiEnt")?.Value ?? ide.Element(NfeNs + "dSaiEnt")?.Value;
            if (opDateStr != null)
            {
                parsed.OperationDate = DateTime.Parse(opDateStr);
            }

            // 5. Extract Emitente (Fornecedor)
            var emit = doc.Descendants(NfeNs + "emit").FirstOrDefault();
            if (emit == null)
            {
                throw new ArgumentException("Nó <emit> não encontrado.");
            }
            parsed.IssuerCnpj = emit.Element(NfeNs + "CNPJ")?.Value ?? throw new ArgumentException("CNPJ do emissor não encontrado.");
            parsed.IssuerName = emit.Element(NfeNs + "xNome")?.Value ?? "Fornecedor";
            parsed.IssuerStateRegistration = emit.Element(NfeNs + "IE")?.Value;
            parsed.IssuerAddress = emit.Element(NfeNs + "enderEmit")?.Element(NfeNs + "xLgr")?.Value;

            // 6. Extract Destinatário
            var dest = doc.Descendants(NfeNs + "dest").FirstOrDefault();
            if (dest == null)
            {
                throw new ArgumentException("Nó <dest> não encontrado.");
            }
            parsed.RecipientCnpj = dest.Element(NfeNs + "CNPJ")?.Value ?? throw new ArgumentException("CNPJ do destinatário não encontrado.");
            parsed.RecipientName = dest.Element(NfeNs + "xNome")?.Value ?? string.Empty;

            // 7. Extract Totais
            var total = doc.Descendants(NfeNs + "total").FirstOrDefault();
            var icmsTot = total?.Element(NfeNs + "ICMSTot");
            if (icmsTot != null)
            {
                parsed.TotalProducts = decimal.Parse(icmsTot.Element(NfeNs + "vProd")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture);
                parsed.FreightAmount = decimal.Parse(icmsTot.Element(NfeNs + "vFrete")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture);
                parsed.InsuranceAmount = decimal.Parse(icmsTot.Element(NfeNs + "vSeg")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture);
                parsed.DiscountAmount = decimal.Parse(icmsTot.Element(NfeNs + "vDesc")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture);
                parsed.OtherExpensesAmount = decimal.Parse(icmsTot.Element(NfeNs + "vOutro")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture);
                parsed.TotalTaxes = decimal.Parse(icmsTot.Element(NfeNs + "vTotTrib")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture);
                parsed.InvoiceTotal = decimal.Parse(icmsTot.Element(NfeNs + "vNF")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture);
            }

            // Extract primary access key from infNFe attribute Id (starts with NFe followed by 44 digits)
            var infNfeId = infNfeNode?.Attribute("Id")?.Value;
            string extractedNfeKey = string.Empty;
            if (infNfeId != null && infNfeId.Length == 47 && infNfeId.StartsWith("NFe"))
            {
                extractedNfeKey = infNfeId.Substring(3);
            }

            // 8. Extract Protocol and handle SEFAZ state machine
            var protNfe = doc.Descendants(NfeNs + "protNFe").FirstOrDefault();
            if (protNfe != null)
            {
                var infProt = protNfe.Element(NfeNs + "infProt");
                if (infProt != null)
                {
                    parsed.AuthorizationProtocol = infProt.Element(NfeNs + "nProt")?.Value;
                    parsed.AuthorizationCode = infProt.Element(NfeNs + "cStat")?.Value;
                    parsed.AccessKey = infProt.Element(NfeNs + "chNFe")?.Value ?? string.Empty;

                    var authDateStr = infProt.Element(NfeNs + "dhRecbto")?.Value;
                    if (authDateStr != null)
                    {
                        parsed.AuthorizationDate = DateTime.Parse(authDateStr);
                    }

                    // Key validation checks
                    if (!string.IsNullOrEmpty(extractedNfeKey) && parsed.AccessKey != extractedNfeKey)
                    {
                        parsed.AuthorizationStatus = "INVALID"; // Chave divergente entre protocolo e nota
                    }
                    else if (parsed.AuthorizationCode == "100")
                    {
                        parsed.AuthorizationStatus = "AUTHORIZED";
                    }
                    else
                    {
                        parsed.AuthorizationStatus = "NOT_AUTHORIZED";
                    }
                }
                else
                {
                    parsed.AuthorizationStatus = "INVALID";
                }
            }
            else
            {
                // If it is just NFe node without protNFe
                parsed.AccessKey = extractedNfeKey;
                parsed.AuthorizationStatus = "PENDING_SEFAZ";
            }

            // Enforce key structure length
            if (string.IsNullOrEmpty(parsed.AccessKey) || parsed.AccessKey.Length != 44 || !Regex.IsMatch(parsed.AccessKey, @"^\d{44}$"))
            {
                throw new ArgumentException("Chave de acesso inválida ou ausente.");
            }

            // 9. Extract Items & Taxes
            var detList = doc.Descendants(NfeNs + "det").ToList();
            if (detList.Count > options.MaxItems)
            {
                throw new InvalidOperationException($"Quantidade de itens excede o limite máximo de {options.MaxItems}.");
            }

            foreach (var det in detList)
            {
                var nItemStr = det.Attribute("nItem")?.Value;
                int itemNumber = int.TryParse(nItemStr, out var num) ? num : 1;

                var prod = det.Element(NfeNs + "prod");
                if (prod == null)
                {
                    throw new ArgumentException($"Nó <prod> não encontrado para o item {itemNumber}.");
                }

                var item = new ParsedNfeItem
                {
                    ItemNumber = itemNumber,
                    SupplierProductCode = prod.Element(NfeNs + "cProd")?.Value ?? string.Empty,
                    Description = prod.Element(NfeNs + "xProd")?.Value ?? string.Empty,
                    Ncm = prod.Element(NfeNs + "NCM")?.Value ?? string.Empty,
                    Cest = prod.Element(NfeNs + "CEST")?.Value,
                    Cfop = prod.Element(NfeNs + "CFOP")?.Value ?? string.Empty,
                    CommercialUnit = prod.Element(NfeNs + "uCom")?.Value ?? string.Empty,
                    CommercialQuantity = decimal.Parse(prod.Element(NfeNs + "qCom")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    CommercialUnitValue = decimal.Parse(prod.Element(NfeNs + "vUnCom")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    TaxableUnit = prod.Element(NfeNs + "uTrib")?.Value ?? string.Empty,
                    TaxableQuantity = decimal.Parse(prod.Element(NfeNs + "qTrib")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    TaxableUnitValue = decimal.Parse(prod.Element(NfeNs + "vUnTrib")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    Gtin = prod.Element(NfeNs + "cEAN")?.Value,
                    TaxableGtin = prod.Element(NfeNs + "cEANTrib")?.Value,
                    ProductTotal = decimal.Parse(prod.Element(NfeNs + "vProd")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    Discount = decimal.Parse(prod.Element(NfeNs + "vDesc")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    Freight = decimal.Parse(prod.Element(NfeNs + "vFrete")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    Insurance = decimal.Parse(prod.Element(NfeNs + "vSeg")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    OtherExpenses = decimal.Parse(prod.Element(NfeNs + "vOutro")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture)
                };

                // Tax extraction (e.g. ICMS00, ICMS10, etc.)
                var imps = det.Element(NfeNs + "imposto");
                if (imps != null)
                {
                    foreach (var taxEl in imps.Elements())
                    {
                        var taxType = taxEl.Name.LocalName; // ICMS, IPI, PIS, COFINS
                        var taxDetail = taxEl.Elements().FirstOrDefault();
                        if (taxDetail != null)
                        {
                            var tax = new ParsedNfeTax
                            {
                                TaxType = taxType,
                                Cst = taxDetail.Element(NfeNs + "CST")?.Value,
                                Csosn = taxDetail.Element(NfeNs + "CSOSN")?.Value,
                                BaseAmount = decimal.Parse(taxDetail.Element(NfeNs + "vBC")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                                Rate = decimal.Parse(taxDetail.Element(NfeNs + "pICMS")?.Value ?? taxDetail.Element(NfeNs + "pIPI")?.Value ?? taxDetail.Element(NfeNs + "pPIS")?.Value ?? taxDetail.Element(NfeNs + "pCOFINS")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                                TaxAmount = decimal.Parse(taxDetail.Element(NfeNs + "vICMS")?.Value ?? taxDetail.Element(NfeNs + "vIPI")?.Value ?? taxDetail.Element(NfeNs + "vPIS")?.Value ?? taxDetail.Element(NfeNs + "vCOFINS")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                                StBaseAmount = decimal.Parse(taxDetail.Element(NfeNs + "vBCST")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                                StRate = decimal.Parse(taxDetail.Element(NfeNs + "pICMSST")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                                StAmount = decimal.Parse(taxDetail.Element(NfeNs + "vICMSST")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                                AdditionalDataJson = taxEl.ToString()
                            };

                            var origStr = taxDetail.Element(NfeNs + "orig")?.Value;
                            if (int.TryParse(origStr, out var origVal))
                            {
                                tax.TaxOrigin = origVal;
                                item.Origin = origVal;
                            }

                            item.Taxes.Add(tax);
                        }
                    }
                }

                parsed.Items.Add(item);
            }

            return parsed;
        }

        private static void ValidateXmlLimitsAndSecurity(string xmlContent, NfeImportOptions options)
        {
            if (string.IsNullOrEmpty(xmlContent))
            {
                throw new ArgumentException("Conteúdo XML nulo ou vazio.");
            }

            if (xmlContent.Length > options.MaxFileSizeBytes)
            {
                throw new InvalidOperationException($"Tamanho do XML excede o limite máximo de {options.MaxFileSizeBytes} bytes.");
            }

            if (xmlContent.StartsWith("PK") || xmlContent.StartsWith("MIME") || xmlContent.StartsWith("Content-Type"))
            {
                throw new ArgumentException("Mime-type ou compressão não autorizada para o arquivo XML.");
            }

            var readerSettings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersFromEntities = 0
            };

            using var stringReader = new StringReader(xmlContent);
            using var reader = XmlReader.Create(stringReader, readerSettings);

            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (reader.Read())
            {
                if (timer.ElapsedMilliseconds > options.ValidationTimeoutMs)
                {
                    throw new TimeoutException("Tempo esgotado na validação do documento XML.");
                }

                if (reader.Depth > options.MaxXmlDepth)
                {
                    throw new InvalidOperationException($"Profundidade máxima de XML excede o limite de {options.MaxXmlDepth}.");
                }
            }
        }
    }
}
