using System.Windows.Controls;

namespace OmniWeigh.TestPlugin
{
    public partial class TestView : UserControl
    {
        // Dependency Injection can use this constructor
        public TestView(TestViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
        }

        // Parameterless constructor for WPF designer or Activator
        public TestView()
        {
            InitializeComponent();
        }
    }
}
