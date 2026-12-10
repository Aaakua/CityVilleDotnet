using AwesomeAssertions;
using CityVilleDotnet.Api.Middleware;

namespace CityVilleDotnet.Test.Integration;

public class AssetCaseRecoveryTest
{
    [Fact]
    public void FindCaseInsensitiveAsset_RecoversDifferentCasing()
    {
        var root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var folder = Directory.CreateDirectory(Path.Combine(root, "assets", "Buildings"));
            var file = Path.Combine(folder.FullName, "Roof.PNG");
            File.WriteAllText(file, "test");
            FallbackAssetMiddleware.FindCaseInsensitiveAsset(root, "/assets/buildings/roof.png").Should().Be(file);
            FallbackAssetMiddleware.FindCaseInsensitiveAsset(root, "/assets/buildings/missing.png").Should().BeNull();
            FallbackAssetMiddleware.FindCaseInsensitiveAsset(root, "/assets/../secret.png").Should().BeNull();
            FallbackAssetMiddleware.FindCaseInsensitiveAsset(root, "/other/roof.png").Should().BeNull();
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void FindCaseInsensitiveAsset_RejectsAmbiguousNames()
    {
        if (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()) return;
        var root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var folder = Directory.CreateDirectory(Path.Combine(root, "assets"));
            File.WriteAllText(Path.Combine(folder.FullName, "Roof.png"), "one");
            File.WriteAllText(Path.Combine(folder.FullName, "ROOF.PNG"), "two");
            FallbackAssetMiddleware.FindCaseInsensitiveAsset(root, "/assets/roof.png").Should().BeNull();
        }
        finally { Directory.Delete(root, true); }
    }
}
