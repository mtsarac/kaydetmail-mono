using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace MailClient.Tests;

public sealed class DataProtectionCompatibilityTests
{
    [Fact]
    public void KeyRingWrittenByDataProtection11_IsReadableByCurrentVersion()
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");
        var keyRing = Path.Combine(fixtures, "TestOnlyDataProtectionKeyRingFrom11");
        var values = JsonSerializer.Deserialize<Dictionary<string, string>>(
            File.ReadAllText(Path.Combine(fixtures, "TestOnlyDataProtectionValuesFrom11.json")))!;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(keyRing))
            .SetApplicationName("MailClient.Api");
        using var provider = services.BuildServiceProvider();
        var dataProtection = provider.GetRequiredService<IDataProtectionProvider>();

        Assert.Equal("domatesli tarif", dataProtection.CreateProtector("MailClient.MailContent.v1").Unprotect(values["content"]));
        Assert.Equal("app-password-1234", dataProtection.CreateProtector("MailClient.MailCredential.v2").Unprotect(values["credential"]));
        var oauthState = dataProtection.CreateProtector("MailClient.OAuthState.v1").ToTimeLimitedDataProtector();
        Assert.Equal("{\"Nonce\":\"n-1\"}", oauthState.Unprotect(values["oauth"], out _));
    }
}
