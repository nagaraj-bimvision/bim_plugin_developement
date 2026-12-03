using System;
using System.Collections.Generic;

namespace BVD.RevitSecurity.Revit.Models
{
    public enum TagIssueType
    {
        Unresolved,
        MissingTag,
        EmptyLabel,
        MisplacedTag,
        InvalidTagFamily
    }

    public class TagAuditIssue
    {
        public TagIssueType IssueType { get; set; }

        public string IssueName
        {
            get
            {
                switch (IssueType)
                {
                    case TagIssueType.Unresolved:
                        return "Unresolved";
                    case TagIssueType.MissingTag:
                        return "Missing Tag";
                    case TagIssueType.EmptyLabel:
                        return "Empty Label";
                    case TagIssueType.MisplacedTag:
                        return "Misplaced Tag";
                    case TagIssueType.InvalidTagFamily:
                        return "Invalid Tag Family";
                    default:
                        return "Unknown";
                }
            }
        }

        public string Description { get; set; }

        public long? TagElementId { get; set; }

        public string TagCategory { get; set; }

        public string TagTypeName { get; set; }

        public double? TagPositionX { get; set; }

        public double? TagPositionY { get; set; }

        public double? TagPositionZ { get; set; }

        public long? ReferencedElementId { get; set; }

        public string ReferencedElementName { get; set; }

        public string ReferencedElementCategory { get; set; }

        public bool IsLinked { get; set; }

        public string LinkName { get; set; }
    }

    public class TagAuditSnapshot
    {
        public string HostDocumentTitle { get; set; }

        public string HostDocumentPath { get; set; }

        public long ActiveViewId { get; set; }

        public string ActiveViewName { get; set; }

        public DateTime CapturedUtc { get; set; }

        public List<TagSnapshot> Tags { get; set; }

        public List<UnresolvedTagInfo> UnresolvedTags { get; set; }

        public List<TagAuditIssue> Issues { get; set; }
    }

    public class UnresolvedTagInfo
    {
        public long TagElementId { get; set; }

        public string TagClass { get; set; }

        public string TagCategory { get; set; }

        public string TagTypeName { get; set; }

        public double? PositionX { get; set; }

        public double? PositionY { get; set; }

        public double? PositionZ { get; set; }

        public string ReferencedElementName { get; set; }

        public string ReferencedElementCategory { get; set; }

        public bool IsLinked { get; set; }

        public string LinkName { get; set; }
    }

    public class TagSnapshot
    {
        public long TagElementId { get; set; }

        public string TagClass { get; set; }

        public string TagCategory { get; set; }

        public long TagTypeId { get; set; }

        public string TagTypeName { get; set; }

        public double? PositionX { get; set; }

        public double? PositionY { get; set; }

        public double? PositionZ { get; set; }

        public List<TagReferenceSnapshot> References { get; set; }
    }

    public class TagReferenceSnapshot
    {
        public bool IsLinked { get; set; }

        public long? LinkInstanceId { get; set; }

        public string LinkName { get; set; }

        public string LinkedDocumentTitle { get; set; }

        public long? ElementId { get; set; }

        public string ElementClass { get; set; }

        public string ElementCategory { get; set; }

        public string ElementName { get; set; }

        public bool IsResolved { get; set; }
    }
}
