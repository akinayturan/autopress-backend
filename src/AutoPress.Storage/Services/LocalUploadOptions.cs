namespace AutoPress.Storage;

public sealed class LocalUploadOptions
{
    public const string SectionName = "Uploads";

    public string RootPath { get; set; } = "../uploads";
    public string RequestPath { get; set; } = "/uploads";
}
