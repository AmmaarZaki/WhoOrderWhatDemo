namespace WhoOrderWhat.Shared.Helpers;

public static class PromptLoader
{
    public static string LoadPrompt(string resourceName)
    {
        var assembly = typeof(PromptLoader).Assembly;

        using var stream = assembly.GetManifestResourceStream(resourceName);
        using var reader = new StreamReader(stream!);

        return reader.ReadToEnd();
    }
}
