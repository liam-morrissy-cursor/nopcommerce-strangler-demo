using System.Security.Cryptography;
using System.Text;
using AwesomeAssertions;
using Nop.Core.Configuration;
using Nop.Core.Domain.Security;
using Nop.Services.Configuration;
using Nop.Services.ScheduleTasks;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.ScheduleTasks;

[TestFixture]
public class ScheduleTaskAuthServiceTests : ServiceTest
{
    private AppSettings _appSettings;
    private ISettingService _settingService;
    private IScheduleTaskAuthService _authService;
    private string _originalConfiguredToken;
    private string _originalEncryptionKey;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _appSettings = GetService<AppSettings>();
        _settingService = GetService<ISettingService>();
        _authService = GetService<IScheduleTaskAuthService>();

        var commonConfig = _appSettings.Get<CommonConfig>();
        _originalConfiguredToken = commonConfig.ScheduleTaskAuthToken;

        var securitySettings = await _settingService.LoadSettingAsync<SecuritySettings>();
        _originalEncryptionKey = securitySettings.EncryptionKey;
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        SetConfiguredToken(_originalConfiguredToken);

        var securitySettings = await _settingService.LoadSettingAsync<SecuritySettings>();
        securitySettings.EncryptionKey = _originalEncryptionKey;
        await _settingService.SaveSettingAsync(securitySettings);
    }

    [Test]
    public async Task ValidateTokenShouldSucceedForConfiguredSecret()
    {
        const string secret = "unit-test-schedule-task-secret";
        SetConfiguredToken(secret);

        (await _authService.ValidateTokenAsync(secret)).Should().BeTrue();
        (await _authService.ValidateTokenAsync("wrong-secret")).Should().BeFalse();
        (await _authService.ValidateTokenAsync(null)).Should().BeFalse();
    }

    [Test]
    public async Task GetSharedSecretShouldDeriveFromEncryptionKeyWhenNotConfigured()
    {
        SetConfiguredToken(string.Empty);

        var securitySettings = await _settingService.LoadSettingAsync<SecuritySettings>();
        securitySettings.EncryptionKey = "273ece6f97dd844d";
        await _settingService.SaveSettingAsync(securitySettings);

        var expected = Convert.ToHexString(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(securitySettings.EncryptionKey),
            Encoding.UTF8.GetBytes(NopTaskDefaults.ScheduleTaskAuthPurpose)));

        var secret = await _authService.GetSharedSecretAsync();
        secret.Should().Be(expected);
        (await _authService.ValidateTokenAsync(expected)).Should().BeTrue();
        (await _authService.ValidateTokenAsync("not-the-derived-secret")).Should().BeFalse();
    }

    private void SetConfiguredToken(string token)
    {
        var commonConfig = _appSettings.Get<CommonConfig>();
        typeof(CommonConfig)
            .GetProperty(nameof(CommonConfig.ScheduleTaskAuthToken))!
            .SetValue(commonConfig, token ?? string.Empty, null);
    }
}
