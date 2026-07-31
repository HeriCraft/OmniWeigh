using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace OmniWeigh.Desktop.Views.Dialogs
{
    public partial class PrintPreviewWindow : Window
    {
        private FlowDocument _document;
        private string _documentName;

        public PrintPreviewWindow(FlowDocument document, string documentName)
        {
            InitializeComponent();
            _document = document;
            _documentName = documentName;
            DocViewer.Document = _document;
            this.Title = $"Aperçu : {_documentName}";
        }

        private void BtnPrint_Click(object sender, RoutedEventArgs e)
        {
            var printDialog = new PrintDialog();
            if (printDialog.ShowDialog() == true)
            {
                printDialog.PrintDocument(((IDocumentPaginatorSource)_document).DocumentPaginator, _documentName);
                this.Close();
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
