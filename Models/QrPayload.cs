using Newtonsoft.Json;

namespace FacturacionApp.Models
{
    public class QrPayload
    {
        [JsonProperty("id")]
        public int id { get; set; }

        [JsonProperty("nombre")]
        public string nombre { get; set; } = string.Empty;

        [JsonProperty("tipo")]
        public string tipo { get; set; } = string.Empty;

        [JsonProperty("v")]
        public string v { get; set; } = string.Empty;
    }
}
