using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OmniWeigh.Core.Data;
using OmniWeigh.Core.Models;
using System.Linq;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;

namespace OmniWeigh.Core.Services
{
    public class AuditService : IAuditService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ISessionContext _sessionContext;

        private readonly Channel<AuditLog> _logChannel;
        private readonly Task _backgroundTask;

        public AuditService(IServiceScopeFactory scopeFactory, ISessionContext sessionContext)
        {
            _scopeFactory = scopeFactory;
            _sessionContext = sessionContext;
            _logChannel = Channel.CreateUnbounded<AuditLog>();
            _backgroundTask = Task.Run(ProcessLogsAsync);
        }

        public void LogAction(ActionType action, string module, string description, int? userId = null)
        {
            _ = LogActionAsync(action, module, description, userId);
        }

        public async Task LogActionAsync(ActionType action, string module, string description, int? userId = null)
        {
            var currentUserId = userId ?? _sessionContext.CurrentUser?.Id;
            var username = _sessionContext.CurrentUser?.Username ?? "SYSTEM";
            
            var log = new AuditLog
            {
                Timestamp = DateTime.Now,
                UserId = currentUserId,
                Username = username,
                ActionType = action,
                Module = module,
                Description = description,
                DeviceName = Environment.MachineName
            };

            await _logChannel.Writer.WriteAsync(log);
        }

        private async Task ProcessLogsAsync()
        {
            await foreach (var log in _logChannel.Reader.ReadAllAsync())
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<OmniDbContext>();
                    db.AuditLogs.Add(log);
                    await db.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to write audit log to DB: {ex.Message}");
                }
            }
        }

        public async Task<System.Collections.Generic.IEnumerable<AuditLog>> GetAuditLogsAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OmniDbContext>();
            var query = db.AuditLogs.AsNoTracking().OrderByDescending(a => a.Timestamp).AsQueryable();

            if (_sessionContext.IsSuperAdmin())
            {
                // SUPER_ADMIN sees everything
                return await query.ToListAsync();
            }

            if (_sessionContext.IsAdmin())
            {
                // ADMIN sees their own logs + all USER level logs.
                // Note: We need to filter out other ADMIN and SUPER_ADMIN actions.
                // Assuming we can join with Users table, but AuditLog has UserId.
                var adminOrSuperAdminUserIds = await db.Users
                    .Where(u => u.Role == UserRole.ADMIN || u.Role == UserRole.SUPER_ADMIN)
                    .Select(u => (int?)u.Id)
                    .ToListAsync();

                return await query.Where(a => 
                    a.UserId == _sessionContext.CurrentUser!.Id || 
                    !adminOrSuperAdminUserIds.Contains(a.UserId)
                ).ToListAsync();
            }

            if (_sessionContext.CurrentUser != null)
            {
                // USER sees only their own actions
                return await query.Where(a => a.UserId == _sessionContext.CurrentUser.Id).ToListAsync();
            }

            return new System.Collections.Generic.List<AuditLog>();
        }
    }
}
