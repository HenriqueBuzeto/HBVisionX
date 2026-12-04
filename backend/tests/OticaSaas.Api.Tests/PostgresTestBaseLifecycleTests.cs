using FluentAssertions;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class PostgresTestBaseLifecycleTests
{
    private const string ValidTempDbA = "otica_test_0123456789abcdef0123456789abcdef";
    private const string ValidTempDbB = "otica_test_fedcba9876543210fedcba9876543210";

    [Theory]
    [InlineData("otica_dev")]
    [InlineData("postgres")]
    [InlineData("template0")]
    [InlineData("template1")]
    [InlineData("bancootica")]
    [InlineData("hbvx_gate09_e2e")]
    public void Guard_Rejects_Protected_Databases(string protectedDb)
    {
        PostgresTestBase.IsAuthorizedTemporaryDatabaseForDrop(protectedDb, protectedDb, "localhost")
            .Should().BeFalse();
    }

    [Fact]
    public void Guard_Rejects_Database_From_Another_Execution()
    {
        PostgresTestBase.IsAuthorizedTemporaryDatabaseForDrop(ValidTempDbB, ValidTempDbA, "localhost")
            .Should().BeFalse();
    }

    [Theory]
    [InlineData("ep-cool-forest-123456.us-east-2.aws.neon.tech")]
    [InlineData("10.0.0.5")]
    [InlineData("prod-db.internal")]
    [InlineData("")]
    public void Guard_Rejects_Unauthorized_Hosts(string host)
    {
        PostgresTestBase.IsAuthorizedTemporaryDatabaseForDrop(ValidTempDbA, ValidTempDbA, host)
            .Should().BeFalse();
    }

    [Theory]
    [InlineData("otica_test_manual")]
    [InlineData("otica_test_12345")]
    [InlineData("otica_test_0123456789abcdef0123456789abcdef_extra")]
    [InlineData("otica_test_UPPERCASE0123456789ABCDEF012345")]
    public void Guard_Rejects_ValidPrefix_Without_Strict_Guid_Identity(string candidateDb)
    {
        PostgresTestBase.IsAuthorizedTemporaryDatabaseForDrop(candidateDb, candidateDb, "127.0.0.1")
            .Should().BeFalse();
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("127.0.0.1")]
    public void Guard_Allows_Exact_Authorized_TempDb_On_Localhost(string host)
    {
        PostgresTestBase.IsAuthorizedTemporaryDatabaseForDrop(ValidTempDbA, ValidTempDbA, host)
            .Should().BeTrue();
    }
}
