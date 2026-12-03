using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BVD.RevitSecurity.Revit.Models;
using BVD.RevitSecurity.Revit.Services;
using BVD.RevitSecurity.Revit.UI.Views;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BVD.RevitSecurity.Revit.Commands
{
    [Transaction(TransactionMode.ReadOnly)]
    public class FindMissingTagsCommand : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            UIDocument uiDocument =
                commandData.Application.ActiveUIDocument;

            if (uiDocument == null)
            {
                message = "Open a Revit project before running Tag Audit.";
                return Result.Failed;
            }

            try
            {
                var snapshot =
                    new TagAuditCollectionService().Collect(
                        uiDocument.Document,
                        uiDocument.ActiveView);

                int linkedReferenceCount =
                    snapshot.Tags
                        .SelectMany(tag => tag.References)
                        .Count(reference => reference.IsLinked);




                 //Convert issues to view items for table display
                List < TagIssueViewItem > viewItems = ConvertIssuesToViewItems(snapshot.Issues, uiDocument.Document);







                // Build summary text
                string summary =
                    "Collected " + snapshot.Tags.Count +
                    " tags from active view '" + snapshot.ActiveViewName +
                    "'.\nLinked element references: " + linkedReferenceCount +
                    ".\nTotal Issues Found: " + (snapshot.Issues?.Count ?? 0);

                // Show table report window
                TagAuditReportWindow reportWindow = new TagAuditReportWindow(viewItems, summary);
                reportWindow.ShowDialog();

                return Result.Succeeded;
            }
            catch (Exception exception)
            {
                message = exception.Message;
                return Result.Failed;
            }
        }

        private List<TagIssueViewItem> ConvertIssuesToViewItems(List<TagAuditIssue> issues, Document document)
        {
            List<TagIssueViewItem> viewItems = new List<TagIssueViewItem>();
            int serialNumber = 1;

            if (issues == null || issues.Count == 0)
            {
                return viewItems;
            }

            foreach (var issue in issues)
            {
                string tagName = GetTagName(issue.TagElementId, document);

                viewItems.Add(new TagIssueViewItem
                {
                    SerialNumber = serialNumber++,
                    TagName = tagName,
                    ElementName = issue.ReferencedElementName ?? "(Unknown)",
                    ElementId = issue.ReferencedElementId ?? issue.TagElementId ?? 0,
                    IssueType = issue.IssueName,
                    Description = issue.Description,
                    TagCategory = issue.TagCategory,
                    PositionX = issue.TagPositionX,
                    PositionY = issue.TagPositionY,
                    PositionZ = issue.TagPositionZ
                });
            }

            return viewItems;
        }

        private string GetTagName(long? tagElementId, Document document)
        {
            if (!tagElementId.HasValue)
            {
                return "(Unknown)";
            }

            try
            {
                Element tagElement = document.GetElement(new ElementId(tagElementId.Value));
                if (tagElement != null)
                {
                    return tagElement.Name;
                }
            }
            catch
            {
                // Ignore exceptions when retrieving tag name
            }

            return "(Unknown)";
        }
    }
}
