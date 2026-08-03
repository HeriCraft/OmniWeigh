using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OmniWeigh.Desktop.ViewModels;

namespace OmniWeigh.Desktop.Views.Pages
{
    public partial class ModulesView : UserControl
    {
        public ModulesView()
        {
            InitializeComponent();
            
            // Resolve ViewModel
            if (!System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
            {
                this.DataContext = App.Current.Services.GetRequiredService<ModulesViewModel>();
            }
        }
    }
}
