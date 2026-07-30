using System;
using System.Collections.Generic;

namespace OmniWeigh.Core.Services.DTOs
{
    public class DashboardKpiDto
    {
        public decimal TotalVolume { get; set; }
        public int TotalSessions { get; set; }
        public string TopProduct { get; set; } = string.Empty;
        public string TopClient { get; set; } = string.Empty;
        public decimal AverageWeightPerSession { get; set; }
    }

    public class TimeSeriesDataPoint
    {
        public DateTime Date { get; set; }
        public decimal Value { get; set; }
    }

    public class CategoricalDataPoint
    {
        public string Category { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }
}
