using System.Text.Json.Serialization;
using System.Collections.Generic;

namespace HeThongQuanLiThuVienGame.Models
{
    public class SePayWebhookModel
    {
        [JsonPropertyName("transferContent")] // Khớp với trường 'content' trong JSON của bạn
        public string TransferContent { get; set; }

        [JsonPropertyName("transferAmount")] // Khớp với trường 'amount' trong JSON
        public decimal TransferAmount { get; set; }

        [JsonPropertyName("description")] // Vẫn nên để để dự phòng
        public string Description { get; set; }

        [JsonExtensionData]
        public Dictionary<string, object> ExtensionData { get; set; }
    }
}