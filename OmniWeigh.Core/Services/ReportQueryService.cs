using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OmniWeigh.Core.Data;
using OmniWeigh.Core.Models;
using OmniWeigh.Core.Services.DTOs;

namespace OmniWeigh.Core.Services
{
    public class ReportQueryService : IReportQueryService
    {
        private readonly OmniDbContext _dbContext;

        public ReportQueryService(OmniDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public IAsyncEnumerable<OmniWeigh.Core.Models.WeighingHistory> GetRawWeighingsAsync(ReportFilter filter)
        {
            var query = _dbContext.WeighingHistories
                .Include(h => h.Product)
                .Include(h => h.Session)
                    .ThenInclude(s => s.Document)
                        .ThenInclude(d => d.Client)
                .AsNoTracking().AsQueryable();

            if (filter.StartDate.HasValue)
                query = query.Where(h => h.Timestamp >= filter.StartDate.Value);
            
            if (filter.EndDate.HasValue)
                query = query.Where(h => h.Timestamp <= filter.EndDate.Value);

            if (filter.ClientId.HasValue)
                query = query.Where(h => h.Session.Document.ClientId == filter.ClientId.Value);

            if (filter.ProductId.HasValue)
                query = query.Where(h => h.ProductId == filter.ProductId.Value);

            if (!string.IsNullOrWhiteSpace(filter.DocumentType))
            {
                if (Enum.TryParse<DocumentType>(filter.DocumentType, out var docType))
                {
                    query = query.Where(h => h.Session.Document.Type == docType);
                }
            }

            return query.OrderByDescending(h => h.Timestamp).AsAsyncEnumerable();
        }

        public async Task<List<ReportAggregationDto>> GetAggregatedReportAsync(ReportFilter filter)
        {
            var query = _dbContext.WeighingHistories.AsNoTracking().AsQueryable();

            if (filter.StartDate.HasValue)
                query = query.Where(h => h.Timestamp >= filter.StartDate.Value);
            
            if (filter.EndDate.HasValue)
                query = query.Where(h => h.Timestamp <= filter.EndDate.Value);

            if (filter.ClientId.HasValue)
                query = query.Where(h => h.Session.Document.ClientId == filter.ClientId.Value);

            if (filter.ProductId.HasValue)
                query = query.Where(h => h.ProductId == filter.ProductId.Value);

            if (!string.IsNullOrWhiteSpace(filter.DocumentType))
            {
                if (Enum.TryParse<DocumentType>(filter.DocumentType, out var docType))
                {
                    query = query.Where(h => h.Session.Document.Type == docType);
                }
            }

            if (filter.GroupBy == GroupByMode.ByClient)
            {
                var groupedByClient = await query
                    .GroupBy(h => new { GroupName = h.Session.Document.Client.Name, ClientName = h.Session.Document.Client.Name, Unit = h.Unit })
                    .Select(g => new ReportAggregationDto
                    {
                        GroupName = g.Key.GroupName,
                        ClientName = g.Key.ClientName,
                        Unit = g.Key.Unit,
                        TotalPesees = g.Count(),
                        PoidsBrutTotal = g.Sum(x => x.GrossWeight),
                        TareTotal = g.Sum(x => x.TareWeight),
                        PoidsNetTotal = g.Sum(x => x.GrossWeight - x.TareWeight),
                        MoyennePoidsNet = g.Average(x => (decimal?)(x.GrossWeight - x.TareWeight)) ?? 0m
                    })
                    .ToListAsync();
                
                return groupedByClient.OrderBy(x => x.GroupName).ThenBy(x => x.Unit).ToList();
            }
            else
            {
                var groupedByProduct = await query
                    .GroupBy(h => new { GroupName = h.Product.Name, ClientName = h.Session.Document.Client.Name, Unit = h.Unit })
                    .Select(g => new ReportAggregationDto
                    {
                        GroupName = g.Key.GroupName,
                        ClientName = g.Key.ClientName,
                        Unit = g.Key.Unit,
                        TotalPesees = g.Count(),
                        PoidsBrutTotal = g.Sum(x => x.GrossWeight),
                        TareTotal = g.Sum(x => x.TareWeight),
                        PoidsNetTotal = g.Sum(x => x.GrossWeight - x.TareWeight),
                        MoyennePoidsNet = g.Average(x => (decimal?)(x.GrossWeight - x.TareWeight)) ?? 0m
                    })
                    .ToListAsync();
                    
                return groupedByProduct.OrderBy(x => x.GroupName).ThenBy(x => x.ClientName).ThenBy(x => x.Unit).ToList();
            }
        }
    }
}
