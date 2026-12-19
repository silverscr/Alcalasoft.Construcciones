using WpfFactory.Sample.Infrastructure.Firebird.Migrations;
using Xunit;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Migrations;

public sealed class EmbeddedFirebirdMigrationScriptProviderTests
{
    [Fact]
    public void GetScripts_ReturnsOrderedMigrationsWithChecksum()
    {
        var provider = new EmbeddedFirebirdMigrationScriptProvider();

        var scripts = provider.GetScripts();

        Assert.True(scripts.Count >= 2);
        Assert.Equal("0001__create_customer.sql", scripts[0].Id);
        Assert.Equal("0002__create_customer_v1.sql", scripts[1].Id);
        Assert.All(scripts, script =>
        {
            Assert.False(string.IsNullOrWhiteSpace(script.Sql));
            Assert.Equal(64, script.ChecksumSha256.Length);
        });
    }
}
