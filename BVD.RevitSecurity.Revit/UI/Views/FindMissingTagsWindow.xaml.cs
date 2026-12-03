using System.Collections.Generic;
using System.Windows;

namespace BVD.RevitSecurity.Revit.UI.Views
{
    public partial class FindMissingTagsWindow : Window
    {
        public FindMissingTagsWindow(
            IList<MissingTagFinding> findings,
            int loadedLinkCount)
        {
            InitializeComponent();

            SummaryText.Text =
                findings.Count == 0
                    ? "No potentially missing tags found across " + loadedLinkCount + " loaded link(s)."
                    : findings.Count + " potentially untagged element(s) found across " + loadedLinkCount + " loaded link(s).";

            FindingsGrid.ItemsSource = findings;
        }

        private void Close_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }
    }

    public class MissingTagFinding
    {
        public string LinkName { get; set; }

        public string Category { get; set; }

        public string ElementId { get; set; }

        public string ElementName { get; set; }
    }
}
