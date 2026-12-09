namespace MyTelegram.DataSeeder.DataSeeders;

public interface IDataSeederHelper
{
    string GetSeedDataRootPath();
    string GetSeedDataPath(params string[] paths);
    Task<DataSeederConfig> LoadDataSeederConfigAsync();
    Task SaveDataSeederConfigAsync();
    Task<string?> GetJsonTextAsync(string jsonFileName);
    Task<T?> ReadDataFromFileAsync<T>(string jsonFileName);
    Task ResetDataSeederConfigAsync();
}