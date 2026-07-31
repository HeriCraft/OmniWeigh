using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OmniWeigh.Core.Data;
using OmniWeigh.Core.Models;
using OmniWeigh.Core.Services.DTOs;

namespace OmniWeigh.Core.Services
{
    public class ProductService : IProductService
    {
        private readonly ISessionContext _sessionContext;
        private readonly IAuditService _auditService;

        public ProductService(ISessionContext sessionContext, IAuditService auditService)
        {
            _sessionContext = sessionContext;
            _auditService = auditService;
        }

        public async Task<IEnumerable<ProductDto>> GetAllAsync()
        {
            using var db = new OmniDbContext();
            await db.Database.EnsureCreatedAsync();

            var products = await db.Products.AsNoTracking().ToListAsync();

            // Normalize Reference if missing
            foreach (var p in products.Where(p => string.IsNullOrWhiteSpace(p.Barcode)))
            {
                // no-op; keep Barcode as-is
            }

            return products.Select(p => new ProductDto
            {
                Id = p.Id,
                Reference = string.IsNullOrWhiteSpace(p.ReferenceCode) ? $"P-{p.Id:D5}" : p.ReferenceCode,
                Name = p.Name,
                ImageFileName = string.IsNullOrWhiteSpace(p.Barcode) ? null : p.Barcode
            });
        }

        public async Task<ProductDto> AddAsync(ProductDto dto, string? imageSourcePath = null)
        {
            using var db = new OmniDbContext();
            await db.Database.EnsureCreatedAsync();

            var model = new Product
            {
                Name = dto.Name,
                ReferenceCode = string.IsNullOrWhiteSpace(dto.Reference) ? string.Empty : dto.Reference,
                Barcode = dto.ImageFileName ?? string.Empty
            };

            db.Products.Add(model);
            await db.SaveChangesAsync();

            // If an image path is supplied, save it to app images folder and set Barcode to filename
            if (!string.IsNullOrWhiteSpace(imageSourcePath) && File.Exists(imageSourcePath))
            {
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var imgFolder = Path.Combine(appData, "OmniWeigh", "images");
                Directory.CreateDirectory(imgFolder);

                var ext = Path.GetExtension(imageSourcePath).ToLowerInvariant();
                var storedFilename = $"P-{model.Id:D5}" + ext;
                var dest = Path.Combine(imgFolder, storedFilename);
                File.Copy(imageSourcePath, dest, true);

                model.Barcode = storedFilename;
                await db.SaveChangesAsync();
            }

            return new ProductDto
            {
                Id = model.Id,
                Reference = string.IsNullOrWhiteSpace(model.ReferenceCode) ? $"P-{model.Id:D5}" : model.ReferenceCode,
                Name = model.Name,
                ImageFileName = string.IsNullOrWhiteSpace(model.Barcode) ? null : model.Barcode
            };
        }

        public async Task<ProductDto?> GetByReferenceCodeAsync(string referenceCode)
        {
            if (string.IsNullOrWhiteSpace(referenceCode)) return null;
            
            using var db = new OmniDbContext();
            await db.Database.EnsureCreatedAsync();

            var p = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.ReferenceCode == referenceCode);
            if (p == null) return null;

            return new ProductDto
            {
                Id = p.Id,
                Reference = p.ReferenceCode,
                Name = p.Name,
                ImageFileName = string.IsNullOrWhiteSpace(p.Barcode) ? null : p.Barcode
            };
        }

        public async Task<IEnumerable<ProductDto>> SearchAsync(string query)
        {
            using var db = new OmniDbContext();
            await db.Database.EnsureCreatedAsync();

            if (string.IsNullOrWhiteSpace(query))
                return await GetAllAsync();

            var q = query.ToLowerInvariant();
            var products = await db.Products.AsNoTracking()
                .Where(p => p.Name.ToLower().Contains(q) || p.ReferenceCode.ToLower().Contains(q))
                .ToListAsync();

            return products.Select(p => new ProductDto
            {
                Id = p.Id,
                Reference = string.IsNullOrWhiteSpace(p.ReferenceCode) ? $"P-{p.Id:D5}" : p.ReferenceCode,
                Name = p.Name,
                ImageFileName = string.IsNullOrWhiteSpace(p.Barcode) ? null : p.Barcode
            });
        }

        public async Task<ProductDto> UpdateAsync(ProductDto dto, string? imageSourcePath = null)
        {
            if (!_sessionContext.IsAdmin())
                throw new UnauthorizedAccessException("Only administrators can update products.");

            using var db = new OmniDbContext();
            var model = await db.Products.FindAsync(dto.Id);
            if (model == null) throw new Exception("Product not found.");

            model.Name = dto.Name;
            model.ReferenceCode = string.IsNullOrWhiteSpace(dto.Reference) ? string.Empty : dto.Reference;
            
            if (!string.IsNullOrWhiteSpace(imageSourcePath) && File.Exists(imageSourcePath))
            {
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var imgFolder = Path.Combine(appData, "OmniWeigh", "images");
                Directory.CreateDirectory(imgFolder);

                var ext = Path.GetExtension(imageSourcePath).ToLowerInvariant();
                var storedFilename = $"P-{model.Id:D5}" + ext;
                var dest = Path.Combine(imgFolder, storedFilename);
                File.Copy(imageSourcePath, dest, true);

                model.Barcode = storedFilename;
            }

            await db.SaveChangesAsync();
            await _auditService.LogActionAsync(ActionType.Update, "Products", $"Updated product: {dto.Name}");

            dto.Reference = string.IsNullOrWhiteSpace(model.ReferenceCode) ? $"P-{model.Id:D5}" : model.ReferenceCode;
            dto.ImageFileName = string.IsNullOrWhiteSpace(model.Barcode) ? null : model.Barcode;
            return dto;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (!_sessionContext.IsAdmin())
                throw new UnauthorizedAccessException("Only administrators can delete products.");

            using var db = new OmniDbContext();
            var model = await db.Products.FindAsync(id);
            if (model == null) return false;

            db.Products.Remove(model);
            await db.SaveChangesAsync();
            await _auditService.LogActionAsync(ActionType.Delete, "Products", $"Deleted product: {model.Name}");
            return true;
        }
    }
}
