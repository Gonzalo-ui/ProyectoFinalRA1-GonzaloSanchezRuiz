namespace Backend.Api
{
    public class AppConfigOptions
    {
        public string PersistenceMode { get; set; } = "DataSet"; // "DataSet" o "MySQL"
        public string RouterMode { get; set; } = "Rules";        // "Rules" o "LLM"
    }
}
