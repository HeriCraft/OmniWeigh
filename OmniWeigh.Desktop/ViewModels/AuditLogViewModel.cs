using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using OmniWeigh.Core.Data;
using OmniWeigh.Core.Models;

namespace OmniWeigh.Desktop.ViewModels
{
    public partial class AuditLogViewModel : ObservableObject
    {
        private readonly OmniDbContext _dbContext;

        public ObservableCollection<AuditLog> Logs { get; } = new ObservableCollection<AuditLog>();

        [ObservableProperty]
        private string _searchQuery = string.Empty;

        public System.Windows.Input.ICommand SearchCommand { get; }

        public AuditLogViewModel(OmniDbContext dbContext)
        {
            _dbContext = dbContext;
            SearchCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(LoadLogs);
            LoadLogs();
        }

        private void LoadLogs()
        {
            Logs.Clear();
            var query = _dbContext.AuditLogs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(SearchQuery))
            {
                var lowerSearch = SearchQuery.ToLower();
                query = query.Where(a => 
                    (a.Username != null && a.Username.ToLower().Contains(lowerSearch)) ||
                    (a.ActionType.ToString().ToLower().Contains(lowerSearch)) ||
                    (a.Description != null && a.Description.ToLower().Contains(lowerSearch))
                );
            }

            var allLogs = query.OrderByDescending(a => a.Timestamp)
                               .Take(100) // Limit to last 100 for performance
                               .ToList();

            foreach (var log in allLogs)
            {
                Logs.Add(log);
            }
        }
    }
}
