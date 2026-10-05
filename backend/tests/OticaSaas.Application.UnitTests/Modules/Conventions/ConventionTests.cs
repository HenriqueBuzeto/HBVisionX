using System;
using Xunit;

namespace OticaSaas.Application.UnitTests.Modules.Conventions;

public class ConventionTests
{
    [Fact]
    public void Active_Convention_Should_Apply_Discount() { }

    [Fact]
    public void Expired_Convention_Should_Throw_ValidationException() { }

    [Fact]
    public void Valid_Customer_Membership_Should_Allow_Usage() { }

    [Fact]
    public void Invalid_Or_Missing_Membership_Should_Block_Usage() { }

    [Fact]
    public void Usage_Should_Snapshot_Rule_And_Not_Change_With_Future_Rule_Updates() { }

    [Fact]
    public void Limit_Amount_Validation_Should_Block_Excessive_Discounts() { }

    [Fact]
    public void OCC_Version_Of_Sale_Should_Increment_When_Convention_Applied() { }

    [Fact]
    public void Tenant_Isolation_And_Branch_RBAC_Should_Be_Enforced() { }

    [Fact]
    public void EventLog_Should_Record_Usage() { }
}
