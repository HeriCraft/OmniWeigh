using System;
using System.Windows;
using System.Windows.Controls;

namespace OmniWeigh.Desktop.Views.Controls
{
    public partial class SafePluginHost : UserControl
    {
        public SafePluginHost(object pluginView)
        {
            InitializeComponent();
            
            try
            {
                // Force theme inheritance if the plugin is a FrameworkElement
                if (pluginView is FrameworkElement fe)
                {
                    // Optionally clear merged dictionaries if we strictly want them to use host themes, 
                    // but it's safer to just let it inherit implicitly via the visual tree.
                    // If they have hardcoded colors, it might clash, but implicit styles will apply.
                }

                PluginContainer.Content = pluginView;
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        public void ShowError(Exception ex)
        {
            PluginContainer.Visibility = Visibility.Collapsed;
            ErrorBoundary.Visibility = Visibility.Visible;
            ErrorMessageText.Text = $"{ex.GetType().Name}:\n{ex.Message}\n\n{ex.StackTrace}";
        }
    }
}
