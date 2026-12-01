using System.Text.Json;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Images;

namespace Showcase.Support;

public sealed record ImageProfile(
    string Name,
    string SqlServer,
    string Ryuk,
    string DotnetSdk,
    string AspNetRuntime)
{
    public string ApiImage => $"testcontainers-showcase-api:{Name}";
}

public static class DemoImages
{
    public static ImageProfile Configure()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "demo-images.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        var name = Environment.GetEnvironmentVariable("SHOWCASE_IMAGE_PROFILE");

        if (string.IsNullOrWhiteSpace(name))
        {
            name = root.GetProperty("defaultProfile").GetString();
        }

        if (name is not "public"
            || !root.GetProperty("profiles").TryGetProperty(name, out var profile))
        {
            throw new InvalidOperationException(
                $"Unknown image profile '{name}'. Choose public in SHOWCASE_IMAGE_PROFILE.");
        }

        var images = new ImageProfile(
            name,
            ReadImage("sqlServer"),
            ReadImage("ryuk"),
            ReadImage("dotnetSdk"),
            ReadImage("aspNetRuntime"));

        TestcontainersSettings.ResourceReaperImage = new DockerImage(images.Ryuk);
        return images;

        string ReadImage(string key)
        {
            var image = profile.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;

            if (string.IsNullOrWhiteSpace(image))
            {
                throw new InvalidOperationException(
                    $"Image profile '{name}' is missing '{key}' in {path}.");
            }

            return image;
        }
    }
}
