using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using AwesomeAssertions;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Security;

/// <summary>
/// Guards against reintroducing vulnerable transitive dependencies of Nop.Services
/// </summary>
[TestFixture]
public class DependencySecurityTests
{
    private const string IMAGE_SHARP = "SixLabors.ImageSharp";

    //CVE-2026-106118 and related ImageSharp advisories affect versions below 3.2.0 on the 3.x line.
    //3.2.1 is the current patched 3.x release (includes additional fixes beyond 3.2.0).
    //ImageSharp keeps AssemblyVersion at 3.0.0.0 across 3.x, so package/file version is authoritative.
    private static readonly Version _minImageSharpPackageVersion = new(3, 2, 0);

    [Test]
    public void ImageSharpResolvedPackageIsPatched()
    {
        var depsFile = Path.Combine(AppContext.BaseDirectory, $"{typeof(DependencySecurityTests).Assembly.GetName().Name}.deps.json");
        File.Exists(depsFile).Should().BeTrue($"'{depsFile}' is required to inspect resolved package versions");

        using var document = JsonDocument.Parse(File.ReadAllText(depsFile));

        var versions = document.RootElement
            .GetProperty("libraries")
            .EnumerateObject()
            .Select(library => library.Name.Split('/'))
            .Where(parts => parts.Length == 2 && parts[0].Equals(IMAGE_SHARP, StringComparison.OrdinalIgnoreCase))
            .Select(parts => Version.Parse(parts[1].Split('-')[0]))
            .ToList();

        versions.Should().NotBeEmpty();
        versions.Should().OnlyContain(version => version >= _minImageSharpPackageVersion,
            $"{IMAGE_SHARP} below {_minImageSharpPackageVersion} is affected by CVE-2026-106118 and related advisories");
    }

    [Test]
    public void ImageSharpLoadedAssemblyFileVersionIsPatched()
    {
        var assembly = Assembly.Load(IMAGE_SHARP);
        var fileVersion = Version.Parse(FileVersionInfo.GetVersionInfo(assembly.Location).FileVersion!);

        assembly.GetName().Name.Should().Be(IMAGE_SHARP);
        fileVersion.Should().BeGreaterThanOrEqualTo(_minImageSharpPackageVersion,
            $"{IMAGE_SHARP} below {_minImageSharpPackageVersion} is affected by CVE-2026-106118 and related advisories");
    }
}
