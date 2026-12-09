namespace MyTelegram.DataSeeder;

public class MyTelegramDataSeederOptions
{
    public string? SeedDataDirectory { get; set; }
    public bool UploadNewDocumentFiles { get; set; }
    public bool CreateTestUsers { get; set; }
}