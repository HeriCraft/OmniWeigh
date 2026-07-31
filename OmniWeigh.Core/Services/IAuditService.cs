using System.Threading.Tasks;
using OmniWeigh.Core.Models;

namespace OmniWeigh.Core.Services
{
    public interface IAuditService
    {
        void LogAction(ActionType action, string module, string description, int? userId = null);
        Task LogActionAsync(ActionType action, string module, string description, int? userId = null);
        Task<System.Collections.Generic.IEnumerable<AuditLog>> GetAuditLogsAsync();
    }
}
