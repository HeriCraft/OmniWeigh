using OmniWeigh.Core.Models;

namespace OmniWeigh.Core.Services.DTOs
{
    public class ReportAggregationDto
    {
        public string GroupName { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public UnitType Unit { get; set; }
        public int TotalPesees { get; set; }
        public decimal PoidsBrutTotal { get; set; }
        public decimal TareTotal { get; set; }
        public decimal PoidsNetTotal { get; set; }
        public decimal MoyennePoidsNet { get; set; }
    }
}
