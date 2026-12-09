using JsonSerializer = System.Text.Json.JsonSerializer;

namespace MyTelegram.DataSeeder.DataSeeders;

public class DataSeederHelper(
    ILogger<DataSeederHelper> logger,
    IOptionsMonitor<MyTelegramDataSeederOptions> options) : IDataSeederHelper, ISingletonDependency
{
    private DataSeederConfig? _config;

    public string GetSeedDataRootPath()
    {
        return Path.Combine(GetBaseDirectory(), DataSeederConsts.RootFolder);
    }

    public string GetSeedDataPath(params string[] paths)
    {
        var rootPath = GetSeedDataRootPath();
        if (paths.Length == 0)
        {
            return rootPath;
        }

        var combined = Path.Combine(paths);
        return Path.IsPathRooted(combined) ? combined : Path.Combine(rootPath, combined);
    }

    private string GetBaseDirectory()
    {
        var configuredDir = options.CurrentValue.SeedDataDirectory;
        if (string.IsNullOrWhiteSpace(configuredDir))
        {
            return AppContext.BaseDirectory;
        }

        return Path.IsPathRooted(configuredDir)
            ? configuredDir
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configuredDir));
    }

    public async Task SaveDataSeederConfigAsync()
    {
        var config = await LoadDataSeederConfigAsync();
        var json = JsonSerializer.Serialize(config);
        var fullName = GetSeedDataPath(DataSeederConsts.DataSeederFileName);
        var dir = Path.GetDirectoryName(fullName);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        await File.WriteAllTextAsync(fullName, json);
    }

    public Task ResetDataSeederConfigAsync()
    {
        _config = null;
        var fullName = GetSeedDataPath(DataSeederConsts.DataSeederFileName);
        if (File.Exists(fullName))
        {
            File.Delete(fullName);
        }

        return Task.CompletedTask;
    }

    public async Task<string?> GetJsonTextAsync(string jsonFileName)
    {
        var fullName = GetSeedDataPath(jsonFileName);

        if (!File.Exists(fullName))
        {
            logger.LogWarning("{FileName} not exists", fullName);
            return null;
        }

        return await File.ReadAllTextAsync(fullName);
    }

    public async Task<T?> ReadDataFromFileAsync<T>(string jsonFileName)
    {
        var jsonText = await GetJsonTextAsync(jsonFileName);
        if (string.IsNullOrEmpty(jsonText))
        {
            logger.LogWarning("Read data from json file failed, fileName: {JsonFile}", jsonFileName);
            return default;
        }

        var serializerOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            IncludeFields = true,
            PropertyNameCaseInsensitive = true
        };
        serializerOptions.Converters.Add(new BitArrayConverter());

        return JsonSerializer.Deserialize<T>(jsonText, serializerOptions);
    }

    public async Task<DataSeederConfig> LoadDataSeederConfigAsync()
    {
        return _config ??= await ReadDataFromFileAsync<DataSeederConfig>(DataSeederConsts.DataSeederFileName) ??
                           new DataSeederConfig();
    }
}