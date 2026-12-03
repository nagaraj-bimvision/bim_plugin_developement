using System;

namespace BVD.RevitSecurity.Revit.Models
{
    public class TagIssueViewItem
    {
        public int SerialNumber { get; set; }

        public string TagName { get; set; }

        public string ElementName { get; set; }

        public long ElementId { get; set; }

        public string IssueType { get; set; }

        public string Description { get; set; }

        public string TagCategory { get; set; }

        public double? PositionX { get; set; }

        public double? PositionY { get; set; }

        public double? PositionZ { get; set; }
    }
}
