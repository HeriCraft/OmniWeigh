using System.Text.Json.Serialization;

namespace OmniWeigh.Core.Models
{
    public class Company
    {
        public int Id { get; set; }
        
        [JsonPropertyName("company_name")]
        public string Name { get; set; } = string.Empty;
        
        public string Slogan { get; set; } = string.Empty;
        
        [JsonPropertyName("address_line1")]
        public string Address1 { get; set; } = string.Empty;
        
        [JsonPropertyName("address_line2")]
        public string Address2 { get; set; } = string.Empty;
        
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string LogoPath { get; set; } = string.Empty;
        public string LicenseKey { get; set; } = string.Empty;
        public string PublicIp { get; set; } = string.Empty;
        public string MotherboardSn { get; set; } = string.Empty;
        public string CpuId { get; set; } = string.Empty;
    }
}
