using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests
{
    [Collection("PostgresCollection")]
    public class SupplierInvoicePipelineTests
    {
        private readonly PostgresTestBase _fixture;
        private readonly AppDbContext _db;
        private readonly Mock<INfeStorageService> _mockStorage;
        private readonly Mock<INfeSignatureValidator> _mockSignature;
        private readonly NfeParserService _parserService;
        private readonly SupplierInvoiceImportService _importService;
        private readonly SupplierInvoiceDuplicateService _duplicateService;
        private readonly SupplierCandidateService _candidateService;
        private readonly SupplierResolutionService _resolutionService;
        private readonly SupplierInvoiceAuditService _auditService;
        private readonly SupplierInvoicePersistenceService _persistenceService;
        private readonly SupplierInvoiceStorageCoordinator _storageCoordinator;
        private readonly SupplierInvoiceImportProcessor _processor;
        private readonly SupplierInvoiceMappingService _mappingService;
        private readonly SupplierInvoiceDivergenceService _divergenceService;
        private readonly PrepareReceiptService _prepareReceiptService;
        private readonly Mock<IPurchaseReceiptNumberGenerator> _mockReceiptGenerator;

        public SupplierInvoicePipelineTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
            _db = _fixture.CreateContext();
            _db.Database.Migrate();

            _mockStorage = new Mock<INfeStorageService>();
            _mockSignature = new Mock<INfeSignatureValidator>();
            _mockReceiptGenerator = new Mock<IPurchaseReceiptNumberGenerator>();

            _mockSignature.Setup(s => s.ValidateSignature(It.IsAny<System.Xml.Linq.XDocument>())).Returns("VALID");
            _mockReceiptGenerator.Setup(g => g.GenerateReceiptNumberAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("PR-2026-0001");

            _parserService = new NfeParserService(_mockSignature.Object);
            _importService = new SupplierInvoiceImportService(_db, _mockStorage.Object, Microsoft.Extensions.Options.Options.Create(new NfeImportOptions()));
            _duplicateService = new SupplierInvoiceDuplicateService(_db);
            _candidateService = new SupplierCandidateService(_db);
            _resolutionService = new SupplierResolutionService(_db, _candidateService);
            _auditService = new SupplierInvoiceAuditService(_db);
            _persistenceService = new SupplierInvoicePersistenceService(_db, _auditService);
            _storageCoordinator = new SupplierInvoiceStorageCoordinator(_db, _mockStorage.Object);

            _processor = new SupplierInvoiceImportProcessor(
                _db,
                _mockStorage.Object,
                _parserService,
                _duplicateService,
                _resolutionService,
                _persistenceService,
                _storageCoordinator);

            _mappingService = new SupplierInvoiceMappingService(_db, _auditService);
            _divergenceService = new SupplierInvoiceDivergenceService(_db, _auditService);
            _prepareReceiptService = new PrepareReceiptService(_db, _mockReceiptGenerator.Object, _auditService);
        }

        private string GetValidNfeXml(string accessKey, string issuerCnpj, string recipientCnpj)
        {
            return $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<nfeProc xmlns=""http://www.portalfiscal.inf.br/nfe"">
  <NFe>
    <infNFe versao=""4.00"" Id=""NFe{accessKey}"">
      <ide>
        <cUF>35</cUF>
        <cNF>00012345</cNF>
        <natOp>COMPRA PARA INDUSTRIALIZACAO</natOp>
        <mod>55</mod>
        <serie>1</serie>
        <nNF>12345</nNF>
        <dhEmi>2026-08-03T12:00:00-03:00</dhEmi>
        <tpNF>1</tpNF>
        <idDest>1</idDest>
        <cMunFG>3550308</cMunFG>
        <tpImp>1</tpImp>
        <tpEmis>1</tpEmis>
        <cDV>2</cDV>
        <tpAmb>2</tpAmb>
        <finNFe>1</finNFe>
        <indFinal>0</indFinal>
        <indPres>0</indPres>
        <procEmi>0</procEmi>
        <verProc>4.0</verProc>
      </ide>
      <emit>
        <CNPJ>{issuerCnpj}</CNPJ>
        <xNome>FORNECEDOR DE OCULOS SA</xNome>
        <enderEmit>
          <xLgr>RUA DOS FORNECEDORES</xLgr>
          <nro>100</nro>
          <xBairro>CENTRO</xBairro>
          <cMun>3550308</cMun>
          <xMun>SAO PAULO</xMun>
          <UF>SP</UF>
          <CEP>01001000</CEP>
          <cPais>1058</cPais>
          <xPais>BRASIL</xPais>
        </enderEmit>
        <IE>111222333444</IE>
        <CRT>3</CRT>
      </emit>
      <dest>
        <CNPJ>{recipientCnpj}</CNPJ>
        <xNome>OTICA SAAS MATRIZ</xNome>
        <enderDest>
          <xLgr>AVENIDA DA FILIAL</xLgr>
          <nro>500</nro>
          <xBairro>JARDINS</xBairro>
          <cMun>3550308</cMun>
          <xMun>SAO PAULO</xMun>
          <UF>SP</UF>
          <CEP>01401000</CEP>
          <cPais>1058</cPais>
          <xPais>BRASIL</xPais>
        </enderDest>
        <indIEDest>1</indIEDest>
        <IE>555666777888</IE>
      </dest>
      <det nItem=""1"">
        <prod>
          <cProd>PROD-100</cProd>
          <cEAN>7891000100200</cEAN>
          <xProd>Armacao de Óculos Modelo Alpha</xProd>
          <NCM>90031100</NCM>
          <CFOP>5102</CFOP>
          <uCom>UN</uCom>
          <qCom>10.0000</qCom>
          <vUnCom>150.0000</vUnCom>
          <vProd>1500.00</vProd>
          <cEANTrib>7891000100200</cEANTrib>
          <uTrib>UN</uTrib>
          <qTrib>10.0000</qTrib>
          <vUnTrib>150.0000</vUnTrib>
          <indTot>1</indTot>
        </prod>
        <imposto>
          <ICMS>
            <ICMS00>
              <orig>0</orig>
              <CST>00</CST>
              <modBC>3</modBC>
              <vBC>1500.00</vBC>
              <pICMS>18.00</pICMS>
              <vICMS>270.00</vICMS>
            </ICMS00>
          </ICMS>
          <IPI>
            <cEnq>999</cEnq>
            <IPITrib>
              <CST>50</CST>
              <vBC>1500.00</vBC>
              <pIPI>5.00</pIPI>
              <vIPI>75.00</vIPI>
            </IPITrib>
          </IPI>
          <PIS>
            <PISAliq>
              <CST>01</CST>
              <vBC>1500.00</vBC>
              <pPIS>1.65</pPIS>
              <vPIS>24.75</vPIS>
            </PISAliq>
          </PIS>
          <COFINS>
            <COFINSAliq>
              <CST>01</CST>
              <vBC>1500.00</vBC>
              <pCOFINS>7.60</pCOFINS>
              <vCOFINS>114.00</vCOFINS>
            </COFINSAliq>
          </COFINS>
        </imposto>
      </det>
      <total>
        <ICMSTot>
          <vBC>1500.00</vBC>
          <vICMS>270.00</vICMS>
          <vICMSDeson>0.00</vICMSDeson>
          <vFCP>0.00</vFCP>
          <vBCST>0.00</vBCST>
          <vST>0.00</vST>
          <vFCPST>0.00</vFCPST>
          <vFCPSTRet>0.00</vFCPSTRet>
          <vProd>1500.00</vProd>
          <vFrete>0.00</vFrete>
          <vSeg>0.00</vSeg>
          <vDesc>0.00</vDesc>
          <vII>0.00</vII>
          <vIPI>75.00</vIPI>
          <vIPIDevol>0.00</vIPIDevol>
          <vPIS>24.75</vPIS>
          <vCOFINS>114.00</vCOFINS>
          <vOutro>0.00</vOutro>
          <vNF>1575.00</vNF>
        </ICMSTot>
      </total>
      <transp>
        <modFrete>9</modFrete>
      </transp>
      <pag>
        <detPag>
          <tPag>15</tPag>
          <vPag>1575.00</vPag>
        </detPag>
      </pag>
    </infNFe>
  </NFe>
</nfeProc>";
        }

        [Fact]
        public async Task ProcessJob_ApprovedSupplierExists_PersistsInvoiceAsPendingMapping()
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var accessKey = "35260812345678901234550010000123451000123456";

            // Seed tenant and branch first
            await PostgresTestBase.SeedRequiredRelationsAsync(_db, tenantId, branchId, null, Guid.NewGuid());

            // 1. Seed Approved Supplier
            var supplier = new Supplier
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "FORNECEDOR DE OCULOS SA",
                Document = "12345678000199",
                
            };
            _db.Suppliers.Add(supplier);

            // 2. Submit Import Job
            var xmlString = GetValidNfeXml(accessKey, "12345678000199", "99999999000100");
            var xmlBytes = Encoding.UTF8.GetBytes(xmlString);
            using var stream = new MemoryStream(xmlBytes);

            var jobId = await _importService.SubmitImportJobAsync(
                tenantId, branchId, userId, "invoice.xml", xmlBytes.Length, stream, "idemp-pipeline-1", CancellationToken.None);

            // Clear tracker so we can attach a fresh entity below without tracking conflict
            _db.ChangeTracker.Clear();

            // 3. Update job keys to emulate storage upload success
            var job = new SupplierInvoiceImportJob
            {
                Id = jobId,
                TenantId = tenantId,
                BranchId = branchId,
                Status = "QUEUED",
                TemporaryStorageKey = "temp/invoice.xml",
                OriginalFileName = "invoice.xml",
                ContentLength = xmlBytes.Length,
                XmlHash = "hash-pip-1"
            };
            _db.SupplierInvoiceImportJobs.Attach(job);
            _db.Entry(job).Property(j => j.TemporaryStorageKey).IsModified = true;
            await _db.SaveChangesAsync();

            // Clear tracker again before calling processor
            _db.ChangeTracker.Clear();

            _mockStorage.Setup(s => s.DownloadAsync(tenantId, "temp/invoice.xml", It.IsAny<CancellationToken>()))
                .ReturnsAsync(xmlBytes);
            _mockStorage.Setup(s => s.PromoteToFinalAsync(tenantId, "temp/invoice.xml", It.IsAny<CancellationToken>()))
                .ReturnsAsync("final/invoice.xml");

            // 4. Process Job
            await _processor.ProcessJobAsync(tenantId, jobId, userId, CancellationToken.None);

            // Clear tracker before loading assertions
            _db.ChangeTracker.Clear();

            // 5. Assertions
            var updatedJob = await _db.SupplierInvoiceImportJobs.FindAsync(jobId);
            updatedJob!.Status.Should().Be("COMPLETED");
            updatedJob.SupplierInvoiceId.Should().NotBeNull();

            var invoice = await _db.SupplierInvoices.FindAsync(updatedJob.SupplierInvoiceId!.Value);
            invoice.Should().NotBeNull();
            invoice!.SupplierId.Should().Be(supplier.Id);
            invoice.Status.Should().Be("PENDING_MAPPING");
        }

        [Fact]
        public async Task ProcessJob_UnknownSupplier_PersistsSupplierCandidateAndInvoiceAsReviewRequired()
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var accessKey = "35260812345678901234550010000123451000123457";

            await PostgresTestBase.SeedRequiredRelationsAsync(_db, tenantId, branchId, null, Guid.NewGuid());

            // Submit Import Job
            var xmlString = GetValidNfeXml(accessKey, "98765432000188", "99999999000100");
            var xmlBytes = Encoding.UTF8.GetBytes(xmlString);
            using var stream = new MemoryStream(xmlBytes);

            var jobId = await _importService.SubmitImportJobAsync(
                tenantId, branchId, userId, "invoice.xml", xmlBytes.Length, stream, "idemp-pipeline-2", CancellationToken.None);

            // Clear tracker so we can attach a fresh entity below without tracking conflict
            _db.ChangeTracker.Clear();

            var job = new SupplierInvoiceImportJob
            {
                Id = jobId,
                TenantId = tenantId,
                BranchId = branchId,
                Status = "QUEUED",
                TemporaryStorageKey = "temp/invoice2.xml",
                OriginalFileName = "invoice.xml",
                ContentLength = xmlBytes.Length,
                XmlHash = "hash-pip-2"
            };
            _db.SupplierInvoiceImportJobs.Attach(job);
            _db.Entry(job).Property(j => j.TemporaryStorageKey).IsModified = true;
            await _db.SaveChangesAsync();

            // Clear tracker again before calling processor
            _db.ChangeTracker.Clear();

            _mockStorage.Setup(s => s.DownloadAsync(tenantId, "temp/invoice2.xml", It.IsAny<CancellationToken>()))
                .ReturnsAsync(xmlBytes);
            _mockStorage.Setup(s => s.PromoteToFinalAsync(tenantId, "temp/invoice2.xml", It.IsAny<CancellationToken>()))
                .ReturnsAsync("final/invoice2.xml");

            // Process Job
            await _processor.ProcessJobAsync(tenantId, jobId, userId, CancellationToken.None);

            // Clear tracker before loading assertions
            _db.ChangeTracker.Clear();

            // Assertions
            var updatedJob = await _db.SupplierInvoiceImportJobs.FindAsync(jobId);
            updatedJob!.Status.Should().Be("COMPLETED");

            var invoice = await _db.SupplierInvoices.FindAsync(updatedJob.SupplierInvoiceId!.Value);
            invoice.Should().NotBeNull();
            invoice!.SupplierId.Should().BeNull();
            invoice.SupplierCandidateId.Should().NotBeNull();

            var candidate = await _db.SupplierCandidates.FindAsync(invoice.SupplierCandidateId!.Value);
            candidate.Should().NotBeNull();
            candidate!.Cnpj.Should().Be("98765432000188");

            invoice.Status.Should().Be("SUPPLIER_REVIEW_REQUIRED");
        }

        [Fact]
        public async Task MappingService_GtinResolved_SuggestsProductVariant()
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            await PostgresTestBase.SeedRequiredRelationsAsync(_db, tenantId, branchId, null, productId);

            // Seed supplier
            var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Supplier S/A", Document = "123",  };
            _db.Suppliers.Add(supplier);

            // Seed invoice
            var invoice = new SupplierInvoice
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplier.Id,
                AccessKey = "35260812345678901234550010000123451000" + Guid.NewGuid().ToString("N").Substring(0, 6),
                InvoiceNumber = "12345",
                Series = "1",
                Model = "55",
                Status = "PENDING_MAPPING"
            };
            _db.SupplierInvoices.Add(invoice);

            var barcode = new ProductBarcode
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProductId = productId,
                Barcode = "7891000100200",
                IsPrimary = true,
                Type = "ean"
            };
            _db.ProductBarcodes.Add(barcode);

            var item = new SupplierInvoiceItem
            {
                Id = Guid.NewGuid(),
                SupplierInvoiceId = invoice.Id,
                ItemNumber = 1,
                SupplierProductCode = "PROD-100",
                Description = "Armacao de Óculos Modelo Alpha",
                Gtin = "7891000100200",
                MappingStatus = "UNMAPPED"
            };
            _db.SupplierInvoiceItems.Add(item);
            await _db.SaveChangesAsync();

            // Clear tracker so the service queries clean database state
            _db.ChangeTracker.Clear();

            // Run Mapping
            await _mappingService.MapInvoiceItemsAsync(tenantId, invoice.Id, CancellationToken.None);

            // Clear tracker before fetching updated state
            _db.ChangeTracker.Clear();

            var updatedItem = await _db.SupplierInvoiceItems.FindAsync(item.Id);
            updatedItem!.ProductId.Should().Be(productId);
            updatedItem.MappingStatus.Should().Be("SUGGESTED"); // GTIN match is a suggestion, not automatically MAPPED without approved mappings
            updatedItem.MappingSourceSnapshot.Should().Be("GTIN_MATCH");
        }

        [Fact]
        public async Task DivergenceService_DiscrepanciesDetected_FlagsDivergentInvoice()
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var poId = Guid.NewGuid();

            await PostgresTestBase.SeedRequiredRelationsAsync(_db, tenantId, branchId, null, productId);

            // Seed supplier
            var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Supplier S/A", Document = "123",  };
            _db.Suppliers.Add(supplier);

            // Seed PO
            var po = new PurchaseOrder
            {
                Id = poId,
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplier.Id,
                Status = PurchaseOrderStatus.Approved,
                TotalAmount = 1400.00m
            };
            _db.PurchaseOrders.Add(po);

            var poItem = new PurchaseOrderItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PurchaseOrderId = poId,
                ProductId = productId,
                QuantityOrdered = 10,
                UnitCost = 140.00m, // PO unit cost is 140.00
                TotalCost = 1400.00m
            };
            _db.PurchaseOrderItems.Add(poItem);

            // Seed Invoice with 150.00 unit cost (discrepancy)
            var invoice = new SupplierInvoice
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplier.Id,
                AccessKey = "35260812345678901234550010000123451000" + Guid.NewGuid().ToString("N").Substring(0, 6),
                InvoiceNumber = "12345",
                Series = "1",
                Model = "55",
                Status = "READY",
                InvoiceTotal = 1500.00m
            };
            _db.SupplierInvoices.Add(invoice);

            var item = new SupplierInvoiceItem
            {
                Id = Guid.NewGuid(),
                SupplierInvoiceId = invoice.Id,
                ItemNumber = 1,
                SupplierProductCode = "PROD-100",
                ProductId = productId,
                CommercialQuantity = 10,
                CommercialUnitValue = 150.00m, // Invoice unit cost is 150.00
                CalculatedStockQuantity = 10,
                MappingStatus = "MAPPED"
            };
            _db.SupplierInvoiceItems.Add(item);
            await _db.SaveChangesAsync();

            // Clear tracker so the service queries clean database state
            _db.ChangeTracker.Clear();

            // Run Divergences
            await _divergenceService.RunBilateralDivergenceEngineAsync(tenantId, invoice.Id, poId, CancellationToken.None);

            // Clear tracker before fetching updated state
            _db.ChangeTracker.Clear();

            var updatedInvoice = await _db.SupplierInvoices.FindAsync(invoice.Id);
            updatedInvoice!.Status.Should().Be("DIVERGENT");

            var divergence = await _db.SupplierInvoiceDivergences
                .FirstOrDefaultAsync(d => d.TenantId == tenantId && d.SupplierInvoiceId == invoice.Id && d.DivergenceType == "UNIT_PRICE_DISCREPANCY");

            divergence.Should().NotBeNull();
            divergence!.Severity.Should().Be("CRITICAL");
            decimal.Parse(divergence.ExpectedValue!).Should().Be(140.00m);
            decimal.Parse(divergence.ActualValue!).Should().Be(150.00m);
        }

        [Fact]
        public async Task PrepareReceipt_ReadyInvoice_GeneratesDraftReceiptWithZeroImpact()
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            await PostgresTestBase.SeedRequiredRelationsAsync(_db, tenantId, branchId, null, productId);

            // Seed supplier
            var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Supplier S/A", Document = "123",  };
            _db.Suppliers.Add(supplier);

            var invoice = new SupplierInvoice
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplier.Id,
                AccessKey = "35260812345678901234550010000123451000" + Guid.NewGuid().ToString("N").Substring(0, 6),
                InvoiceNumber = "12345",
                Series = "1",
                Model = "55",
                Status = "READY"
            };
            _db.SupplierInvoices.Add(invoice);

            var item = new SupplierInvoiceItem
            {
                Id = Guid.NewGuid(),
                SupplierInvoiceId = invoice.Id,
                ItemNumber = 1,
                ProductId = productId,
                CommercialUnit = "UN",
                StockUnit = "UN",
                ConversionFactorSnapshot = 1.0m,
                CommercialQuantity = 10,
                CommercialUnitValue = 150.00m,
                CalculatedStockQuantity = 10,
                MappingStatus = "MAPPED"
            };
            _db.SupplierInvoiceItems.Add(item);
            await _db.SaveChangesAsync();

            // Clear tracker so the service queries clean database state (with relationships loaded fresh from DB)
            _db.ChangeTracker.Clear();

            // Execute PrepareReceipt
            var receipt = await _prepareReceiptService.PrepareReceiptAsync(tenantId, invoice.Id, null, Guid.NewGuid(), CancellationToken.None);

            receipt.Should().NotBeNull();
            receipt.Status.Should().Be(PurchaseReceiptStatus.Draft); // draft status ensures zero physical/financial impact
            receipt.SupplierInvoiceId.Should().Be(invoice.Id);

            // Clear tracker before verification queries
            _db.ChangeTracker.Clear();

            var receiptItems = await _db.PurchaseReceiptItems.Where(ri => ri.PurchaseReceiptId == receipt.Id).ToListAsync();
            receiptItems.Should().HaveCount(1);
            // Verify quantity is physically 0 (awaiting docking conference)
            receiptItems.First().QuantityPhysicallyReceived.Should().Be(0);
            receiptItems.First().QuantityInStockUnit.Should().Be(10);

            var updatedInvoice = await _db.SupplierInvoices.FindAsync(invoice.Id);
            updatedInvoice!.Status.Should().Be("RECEIPT_PREPARED");

            // Idempotency: call again, returns same receipt
            var receipt2 = await _prepareReceiptService.PrepareReceiptAsync(tenantId, invoice.Id, null, Guid.NewGuid(), CancellationToken.None);
            receipt2.Id.Should().Be(receipt.Id);
        }
    }
}
