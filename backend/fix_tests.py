import os
import re

tests_dir = r"c:\Users\HB Studio Dev\Documents\otica system\backend\tests\OticaSaas.Api.Tests"

for root, _, files in os.walk(tests_dir):
    for file in files:
        if not file.endswith(".cs"): continue
        path = os.path.join(root, file)
        with open(path, "r", encoding="utf-8") as f:
            content = f.read()

        if file == "DataMigrationPersistenceTests.cs":
            content = re.sub(r'MigrationJobState\.Draft', '"Draft"', content)
            content = re.sub(r'MigrationJobState\.Completed', '"Completed"', content)
            content = re.sub(r'MigrationJobState\.Running', '"Running"', content)
            content = re.sub(r'MigrationJobState\.Failed', '"Failed"', content)
            content = re.sub(r'MigrationJobState\.Paused', '"Paused"', content)
            content = re.sub(r'MigrationJobState\.ReadyForApproval', '"ReadyForApproval"', content)
            content = re.sub(r'MigrationJobState\.Canceled', '"Canceled"', content)
            
            # Remove duplicate initializers
            content = re.sub(r'^\s*TenantId\s*=\s*tenantId,\s*\n\s*TenantId\s*=\s*tenantId,', '            TenantId = tenantId,', content, flags=re.MULTILINE)
            content = re.sub(r'^\s*MigrationJobId\s*=\s*jobId,\s*\n\s*MigrationJobId\s*=\s*jobId,', '            MigrationJobId = jobId,', content, flags=re.MULTILINE)
            content = re.sub(r'^\s*SourcePrimaryKey\s*=.*?\n\s*SourcePrimaryKey\s*=.*?\n', '            SourcePrimaryKey = "1",\n', content, flags=re.MULTILINE)

            content = content.replace("var context = new OticaSaas.Application.DataMigrations.Abstractions.ValidationContext", "var context = new OticaSaas.Application.DataMigrations.Abstractions.MigrationValidationContext")
            
            # Remove any MigrationTransitionContext
            content = content.replace("OticaSaas.Application.Services.MigrationTransitionContext", "OticaSaas.Application.DataMigrations.Abstractions.MigrationValidationContext")

        if file == "Sprint41BTests.cs":
            content = content.replace("ConsentType.Sms", '"Sms"')
            content = content.replace("ConsentType.Marketing", '"Marketing"')
            content = content.replace("ConsentType.PrivacyPolicy", '"PrivacyPolicy"')
            content = content.replace("ConsentType.TermsOfService", '"TermsOfService"')
            content = re.sub(r'new CustomerPortalController\([^)]+\)', 'new CustomerPortalController(db, consentService, audit, provider)', content)
            
        if file == "SimulatedFiscalSprint2Tests.cs":
            content = re.sub(r'new OticaSaas\.Application\.Modules\.Sales\.Handlers\.CancelSaleCommandHandler\([^)]+\)', 'new OticaSaas.Application.Modules.Sales.Handlers.CancelSaleCommandHandler(currentTenant, currentUser, repository, db, unitOfWork, mockStock.Object, null!, logger)', content)

        if "Moq.Mock" in content and "global::Moq.Mock" not in content:
            content = content.replace("OticaSaas.Api.Security.Moq.Mock", "global::Moq.Mock")
            content = content.replace("Security.Moq.Mock", "global::Moq.Mock")

        with open(path, "w", encoding="utf-8") as f:
            f.write(content)
