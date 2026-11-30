using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;
public sealed class P0StaffMfaTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase fixture;
    public P0StaffMfaTests(PostgresTestBase fixture)=>this.fixture=fixture;
    private static string Code(string secret,long step)
    {
        const string alphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bytes=new List<byte>();int buffer=0,bits=0;
        foreach(var ch in secret){buffer=(buffer<<5)|alphabet.IndexOf(ch);bits+=5;if(bits>=8){bits-=8;bytes.Add((byte)(buffer>>bits));}}
        var challenge=BitConverter.GetBytes(step);if(BitConverter.IsLittleEndian)Array.Reverse(challenge);
        using var hmac=new HMACSHA1(bytes.ToArray());var h=hmac.ComputeHash(challenge);int offset=h[^1]&15;
        var n=((h[offset]&127)<<24)|(h[offset+1]<<16)|(h[offset+2]<<8)|h[offset+3];
        return (n%1000000).ToString("D6");
    }
    [Fact]
    public async Task Enroll_Challenge_Consume_RejectReplay_EncryptSecret()
    {
        using var db=fixture.CreateContext();
        var tenant=Guid.NewGuid();var branch=Guid.NewGuid();
        await PostgresTestBase.SeedRequiredRelationsAsync(db,tenant,branch);
        var user=new User{Id=Guid.NewGuid(),TenantId=tenant,PrimaryBranchId=branch,Email="mfa-"+Guid.NewGuid()+"@example.invalid",Name="MFA test",PasswordHash="test",Status="active"};
        db.Users.Add(user);await db.SaveChangesAsync();
        var configuration=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Security:MfaEncryptionKey",Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))}}).Build();
        var service=new StaffMfaService(db,configuration);
        var secret=await service.BeginEnrollmentAsync(user,default);
        Assert.NotNull(secret);
        var stored=await db.Database.SqlQuery<string>($"SELECT encrypted_secret AS \"Value\" FROM staff_mfa_credentials WHERE tenant_id={tenant} AND user_id={user.Id}").SingleAsync();
        Assert.DoesNotContain(secret!,stored);
        var step=DateTimeOffset.UtcNow.ToUnixTimeSeconds()/30;
        await using(var tx=await db.Database.BeginTransactionAsync()){
            Assert.True(await service.ConfirmEnrollmentAsync(user,Code(secret!,step-1),default));await tx.CommitAsync();
        }
        var challenge=await service.ChallengeAsync(user,default);Assert.NotNull(challenge);
        await using(var tx=await db.Database.BeginTransactionAsync()){
            Assert.NotNull(await service.VerifyChallengeAsync(challenge!,Code(secret!,step),default));await tx.CommitAsync();
        }
        await using(var tx=await db.Database.BeginTransactionAsync()){
            Assert.Null(await service.VerifyChallengeAsync(challenge!,Code(secret!,step),default));await tx.CommitAsync();
        }
        var second=await service.ChallengeAsync(user,default);Assert.NotNull(second);
        await using(var tx=await db.Database.BeginTransactionAsync()){
            Assert.Null(await service.VerifyChallengeAsync(second!,Code(secret!,step),default));await tx.CommitAsync();
        }
    }
    [Fact]
    public void Totp_Rfc6238_SixDigitProjection()
    {
        Assert.Equal(1L,TotpService.MatchStep("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ","287082",DateTimeOffset.FromUnixTimeSeconds(59)));
    }
}
