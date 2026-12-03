using BVD.RevitSecurity.Revit.Models;
using System.Collections.Generic;
using System.Windows;

namespace BVD.RevitSecurity.Revit.UI.Views
{
    public partial class TagAuditReportWindow : Window
    {
        public TagAuditReportWindow(List<TagIssueViewItem> issues, string summary)
        {
            InitializeComponent();

            // Set summary and title
            TitleBlock.Text = "Tag Audit Issues Report";
            SummaryBlock.Text = summary;

            // Bind data to grid
            IssuesDataGrid.ItemsSource = issues;

            // Set record count
            RecordCountBlock.Text = $"Total Issues: {issues.Count}";
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
