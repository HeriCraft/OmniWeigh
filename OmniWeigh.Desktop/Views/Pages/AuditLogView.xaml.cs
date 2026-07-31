using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OmniWeigh.Desktop.ViewModels;

namespace OmniWeigh.Desktop.Views.Pages
{
    public partial class AuditLogView : UserControl
    {
        public AuditLogView()
        {
            InitializeComponent();
            
            // Resolve ViewModel via DI
            var vm = App.Current.Services.GetRequiredService<AuditLogViewModel>();
            this.DataContext = vm;
        }
    }
}
