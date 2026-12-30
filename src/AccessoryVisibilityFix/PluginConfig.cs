using System.IO;
using Newtonsoft.Json;

namespace AccessoryVisibilityFix
{
    public sealed class PluginConfig
    {
        public bool Enabled { get; set; } = true;
        public string DatabaseFile { get; set; } = "AccessoryVisibilityFix.sqlite";
        /// <summary>false: clave = UUID. true: clave = UUID + cuenta TShock.</summary>
        public bool KeyByAccount { get; set; } = false;
        public bool DebugLog { get; set; } = false;

        public static PluginConfig LoadOrCreate(string path)
        {
            if (File.Exists(path))
                return JsonConvert.DeserializeObject<PluginConfig>(File.ReadAllText(path)) ?? new PluginConfig();

            var config = new PluginConfig();
            File.WriteAllText(path, JsonConvert.SerializeObject(config, Formatting.Indented));
            return config;
        }
    }
}
