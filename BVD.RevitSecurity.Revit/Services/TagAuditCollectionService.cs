using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.Mechanical;
using Autodesk.Revit.UI;
using BVD.RevitSecurity.Revit.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BVD.RevitSecurity.Revit.Services
{
    public class TagAuditCollectionService
    {
        private readonly TagAuditConfiguration _configuration;

        public TagAuditCollectionService() : this(new TagAuditConfiguration())
        {
        }

        public TagAuditCollectionService(TagAuditConfiguration configuration)
        {
            _configuration = configuration ?? new TagAuditConfiguration();
        }

        public TagAuditSnapshot Collect(Document document, View activeView)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            if (activeView == null)
            {
                throw new ArgumentNullException(nameof(activeView));
            }

            List<RevitLinkInstance> links =
                new FilteredElementCollector(document)
                    .OfClass(typeof(RevitLinkInstance))
                    .Cast<RevitLinkInstance>()
                    .ToList();

            List<TagSnapshot> tags =
                new FilteredElementCollector(document, activeView.Id)
                    .WhereElementIsNotElementType()
                    .Where(element =>
                        element is IndependentTag ||
                        element is SpatialElementTag)
                    .Select(element => CreateTagSnapshot(document, element, links))
                    .ToList();

            List<TagAuditIssue> issues = new List<TagAuditIssue>();

            // Detect unresolved tag issues
            issues.AddRange(DetectUnresolvedReferences(tags));

            // Detect empty label issues
            if (_configuration.DetectEmptyLabels)
            {
                issues.AddRange(DetectEmptyLabels(tags, document));
            }

            //// Detect misplaced tag issues
            //if (_configuration.DetectMisplacedTags)
            //{
            //    issues.AddRange(DetectMisplacedTags(tags, document, links));
            //}

            //// Detect invalid tag family issues
            //if (_configuration.DetectInvalidTagFamilies)
            //{
            //    issues.AddRange(DetectInvalidTagFamilies(tags, document));
            //}

            // Detect missing tags (disabled by default - can be slow)
            if (_configuration.DetectMissingTags)
            {
                issues.AddRange(DetectMissingTags(document, activeView, tags));
            }

            return new TagAuditSnapshot
            {
                HostDocumentTitle = document.Title,
                HostDocumentPath = document.PathName,
                ActiveViewId = activeView.Id.Value,
                ActiveViewName = activeView.Name,
                CapturedUtc = DateTime.UtcNow,
                Tags = tags,
                UnresolvedTags = FindUnresolvedTags(tags),
                Issues = issues
            };
        }

        private static TagSnapshot CreateTagSnapshot(
            Document document,
            Element tag,
            IList<RevitLinkInstance> links)
        {
            ElementId typeId = tag.GetTypeId();
            Element tagType =
                typeId == ElementId.InvalidElementId
                    ? null
                    : document.GetElement(typeId);

            XYZ position = GetTagPosition(tag);
            List<TagReferenceSnapshot> references =
                new List<TagReferenceSnapshot>();

            IndependentTag independentTag = tag as IndependentTag;
            if (independentTag != null)
            {
                foreach (Reference reference in independentTag.GetTaggedReferences())
                {
                    references.Add(
                        CreateReferenceSnapshot(document, reference));
                }
            }
            else
            {
                SpatialElementTag spatialTag = tag as SpatialElementTag;
                if (spatialTag != null)
                {
                    references.Add(
                        CreateSpatialReferenceSnapshot(
                            document,
                            spatialTag,
                            links));
                }
            }


            return new TagSnapshot
            {
                TagElementId = tag.Id.Value,
                TagClass = tag.GetType().FullName,
                TagCategory = tag.Category == null ? null : tag.Category.Name,
                TagTypeId = typeId.Value,
                TagTypeName = tagType == null ? null : tagType.Name,
                PositionX = position == null ? (double?)null : position.X,
                PositionY = position == null ? (double?)null : position.Y,
                PositionZ = position == null ? (double?)null : position.Z,
                References = references
            };
        }

        private static XYZ GetTagPosition(Element tag)
        {
            IndependentTag independentTag = tag as IndependentTag;
            if (independentTag != null)
            {
                return independentTag.TagHeadPosition;
            }

            SpatialElementTag spatialTag = tag as SpatialElementTag;
            return spatialTag == null ? null : spatialTag.TagHeadPosition;
        }

        private static TagReferenceSnapshot CreateReferenceSnapshot(
            Document document,
            Reference reference)
        {
            ElementId linkedElementId = reference.LinkedElementId;
            if (linkedElementId != ElementId.InvalidElementId)
            {
                ElementId linkInstanceId = reference.ElementId;
                RevitLinkInstance link =
                    document.GetElement(linkInstanceId) as RevitLinkInstance;
                Document linkedDocument =
                    link == null ? null : link.GetLinkDocument();
                Element linkedElement =
                    linkedDocument == null
                        ? null
                        : linkedDocument.GetElement(linkedElementId);

                return CreateElementReferenceSnapshot(
                    true,
                    link,
                    linkedDocument,
                    linkedElement,
                    linkedElementId.Value);
            }

            Element element =
                reference.ElementId == ElementId.InvalidElementId
                    ? null
                    : document.GetElement(reference.ElementId);

            return CreateElementReferenceSnapshot(
                false,
                null,
                document,
                element,
                element == null ? (long?)null : element.Id.Value);
        }

        private static TagReferenceSnapshot CreateSpatialReferenceSnapshot(
            Document hostDocument,
            SpatialElementTag tag,
            IList<RevitLinkInstance> links)
        {
            RoomTag roomTag = tag as RoomTag;
            if (roomTag != null && roomTag.IsTaggingLink)
            {
                LinkElementId taggedRoomId = roomTag.TaggedRoomId;
                RevitLinkInstance roomLink =
                    hostDocument.GetElement(taggedRoomId.LinkInstanceId) as RevitLinkInstance;
                Document roomDocument =
                    roomLink == null ? null : roomLink.GetLinkDocument();
                Element linkedRoom =
                    roomDocument == null
                        ? null
                        : roomDocument.GetElement(taggedRoomId.LinkedElementId);

                return CreateElementReferenceSnapshot(
                    true,
                    roomLink,
                    roomDocument,
                    linkedRoom,
                    taggedRoomId.LinkedElementId == ElementId.InvalidElementId
                        ? (long?)null
                        : taggedRoomId.LinkedElementId.Value);
            }

            SpatialElement spatialElement = GetSpatialElement(tag);
            if (!tag.IsTaggingLink)
            {
                return CreateElementReferenceSnapshot(
                    false,
                    null,
                    hostDocument,
                    spatialElement,
                    spatialElement == null
                        ? (long?)null
                        : spatialElement.Id.Value);
            }

            Document linkedDocument =
                spatialElement == null ? null : spatialElement.Document;
            RevitLinkInstance matchingLink =
                FindMatchingLink(links, linkedDocument);

            return CreateElementReferenceSnapshot(
                true,
                matchingLink,
                linkedDocument,
                spatialElement,
                spatialElement == null
                    ? (long?)null
                    : spatialElement.Id.Value);
        }

        private static SpatialElement GetSpatialElement(SpatialElementTag tag)
        {
            RoomTag roomTag = tag as RoomTag;
            if (roomTag != null)
            {
                return roomTag.Room;
            }

            SpaceTag spaceTag = tag as SpaceTag;
            return spaceTag == null ? null : spaceTag.Space;
        }

        private static RevitLinkInstance FindMatchingLink(
            IList<RevitLinkInstance> links,
            Document targetDocument)
        {
            if (targetDocument == null)
            {
                return null;
            }

            List<RevitLinkInstance> matchingLinks =
                links.Where(link =>
                {
                    Document linkedDocument = link.GetLinkDocument();
                    return linkedDocument != null &&
                        string.Equals(
                            linkedDocument.PathName,
                            targetDocument.PathName,
                            StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(
                            linkedDocument.Title,
                            targetDocument.Title,
                            StringComparison.OrdinalIgnoreCase);
                }).ToList();

            return matchingLinks.Count == 1 ? matchingLinks[0] : null;
        }

        private static TagReferenceSnapshot CreateElementReferenceSnapshot(
            bool isLinked,
            RevitLinkInstance link,
            Document targetDocument,
            Element targetElement,
            long? targetElementId)
        {
            return new TagReferenceSnapshot
            {
                IsLinked = isLinked,
                LinkInstanceId = link == null ? (long?)null : link.Id.Value,
                LinkName = link == null ? null : link.Name,
                LinkedDocumentTitle = isLinked && targetDocument != null
                    ? targetDocument.Title
                    : null,
                ElementId = targetElementId,
                ElementClass = targetElement == null ? null : targetElement.GetType().FullName,
                ElementCategory = targetElement == null || targetElement.Category == null
                    ? null
                    : targetElement.Category.Name,
                ElementName = targetElement == null ? null : targetElement.Name,
                IsResolved = targetElement != null    
            };
        }

        private static List<UnresolvedTagInfo> FindUnresolvedTags(List<TagSnapshot> tags)
        {
            List<UnresolvedTagInfo> unresolvedTags = new List<UnresolvedTagInfo>();

            foreach (TagSnapshot tag in tags)
            {
                if (tag.References == null || tag.References.Count == 0)
                {
                    continue;
                }

                foreach (TagReferenceSnapshot reference in tag.References)
                {
                    if (!reference.IsResolved)
                    {
                        unresolvedTags.Add(new UnresolvedTagInfo
                        {
                            TagElementId = tag.TagElementId,
                            TagClass = tag.TagClass,
                            TagCategory = tag.TagCategory,
                            TagTypeName = tag.TagTypeName,
                            PositionX = tag.PositionX,
                            PositionY = tag.PositionY,
                            PositionZ = tag.PositionZ,
                            ReferencedElementName = reference.ElementName,
                            ReferencedElementCategory = reference.ElementCategory,
                            IsLinked = reference.IsLinked,
                            LinkName = reference.LinkName
                        });
                    }
                }
            }

            return unresolvedTags;
        }

        private List<TagAuditIssue> DetectUnresolvedReferences(List<TagSnapshot> tags)
        {
            List<TagAuditIssue> issues = new List<TagAuditIssue>();

            foreach (TagSnapshot tag in tags)
            {
                if (tag.References == null || tag.References.Count == 0)
                {
                    continue;
                }

                foreach (TagReferenceSnapshot reference in tag.References)
                {
                    if (!reference.IsResolved)
                    {
                        issues.Add(new TagAuditIssue
                        {
                            IssueType = TagIssueType.Unresolved,
                            Description = $"Cannot resolve reference to element {reference.ElementName ?? "(Unknown)"}",
                            TagElementId = tag.TagElementId,
                            TagCategory = tag.TagCategory,
                            TagTypeName = tag.TagTypeName,
                            TagPositionX = tag.PositionX,
                            TagPositionY = tag.PositionY,
                            TagPositionZ = tag.PositionZ,
                            ReferencedElementName = reference.ElementName,
                            ReferencedElementCategory = reference.ElementCategory,
                            IsLinked = reference.IsLinked,
                            LinkName = reference.LinkName
                        });
                    }
                }
            }

            return issues;
        }

        private List<TagAuditIssue> DetectEmptyLabels(List<TagSnapshot> tags, Document document)
        {
            List<TagAuditIssue> issues = new List<TagAuditIssue>();

            foreach (TagSnapshot tag in tags)
            {
                try
                {
                    Element tagElement = document.GetElement(new ElementId(tag.TagElementId));
                    if (tagElement == null)
                    {
                        continue;
                    }

                    IndependentTag indTag = tagElement as IndependentTag;
                    string tagText = null;

                    if (indTag != null)
                    {
                        tagText = indTag.TagText;
                    }
                    else
                    {
                        SpatialElementTag spatialTag = tagElement as SpatialElementTag;
                        if (spatialTag != null)
                        {
                            tagText = spatialTag.TagText;
                        }
                    }

                    if (string.IsNullOrWhiteSpace(tagText))
                    {
                        issues.Add(new TagAuditIssue
                        {
                            IssueType = TagIssueType.EmptyLabel,
                            Description = "Tag has no text label",
                            TagElementId = tag.TagElementId,
                            TagCategory = tag.TagCategory,
                            TagTypeName = tag.TagTypeName,
                            TagPositionX = tag.PositionX,
                            TagPositionY = tag.PositionY,
                            TagPositionZ = tag.PositionZ
                        });
                    }
                }
                catch
                {
                    // Skip tags that cannot be accessed
                }
            }

            return issues;
        }

        private List<TagAuditIssue> DetectMisplacedTags(List<TagSnapshot> tags, Document document, IList<RevitLinkInstance> links)
        {
            List<TagAuditIssue> issues = new List<TagAuditIssue>();
            double thresholdFeet = _configuration.MisplacedTagDistanceThreshold;

            foreach (TagSnapshot tag in tags)
            {
                if (tag.References == null || tag.References.Count == 0 || tag.PositionX == null || tag.PositionY == null)
                {
                    continue;
                }

                foreach (TagReferenceSnapshot reference in tag.References)
                {
                    if (!reference.IsResolved)
                    {
                        continue;
                    }

                    try
                    {
                        Element refElement = null;
                        if (reference.IsLinked && reference.LinkInstanceId.HasValue)
                        {
                            RevitLinkInstance linkInstance = document.GetElement(new ElementId(reference.LinkInstanceId.Value)) as RevitLinkInstance;
                            if (linkInstance != null)
                            {
                                Document linkedDoc = linkInstance.GetLinkDocument();
                                if (linkedDoc != null && reference.ElementId.HasValue)
                                {
                                    refElement = linkedDoc.GetElement(new ElementId(reference.ElementId.Value));
                                }
                            }
                        }
                        else if (reference.ElementId.HasValue)
                        {
                            refElement = document.GetElement(new ElementId(reference.ElementId.Value));
                        }

                        if (refElement != null && refElement.Location is LocationPoint locPoint)
                        {
                            XYZ elementPos = locPoint.Point;
                            XYZ tagPos = new XYZ(tag.PositionX.Value, tag.PositionY.Value, tag.PositionZ ?? 0);
                            double distance = tagPos.DistanceTo(elementPos);

                            if (distance > thresholdFeet)
                            {
                                issues.Add(new TagAuditIssue
                                {
                                    IssueType = TagIssueType.MisplacedTag,
                                    Description = $"Tag is {distance:F2} feet from tagged element (threshold: {thresholdFeet} feet)",
                                    TagElementId = tag.TagElementId,
                                    TagCategory = tag.TagCategory,
                                    TagTypeName = tag.TagTypeName,
                                    TagPositionX = tag.PositionX,
                                    TagPositionY = tag.PositionY,
                                    TagPositionZ = tag.PositionZ,
                                    ReferencedElementName = reference.ElementName,
                                    ReferencedElementCategory = reference.ElementCategory,
                                    IsLinked = reference.IsLinked,
                                    LinkName = reference.LinkName
                                });
                            }
                        }
                    }
                    catch
                    {
                        // Skip elements that cannot be accessed or measured
                    }
                }
            }

            return issues;
        }

        private List<TagAuditIssue> DetectInvalidTagFamilies(List<TagSnapshot> tags, Document document)
        {
            List<TagAuditIssue> issues = new List<TagAuditIssue>();

            // Only check if there are configured restrictions
            if (_configuration.AllowedTagFamiliesByCategory == null || _configuration.AllowedTagFamiliesByCategory.Count == 0)
            {
                return issues;
            }

            foreach (TagSnapshot tag in tags)
            {
                if (!_configuration.AllowedTagFamiliesByCategory.ContainsKey(tag.TagCategory ?? ""))
                {
                    continue;
                }

                List<string> allowedFamilies = _configuration.AllowedTagFamiliesByCategory[tag.TagCategory];
                if (!allowedFamilies.Contains(tag.TagTypeName))
                {
                    issues.Add(new TagAuditIssue
                    {
                        IssueType = TagIssueType.InvalidTagFamily,
                        Description = $"Tag family '{tag.TagTypeName}' is not in the allowed list for category '{tag.TagCategory}'",
                        TagElementId = tag.TagElementId,
                        TagCategory = tag.TagCategory,
                        TagTypeName = tag.TagTypeName,
                        TagPositionX = tag.PositionX,
                        TagPositionY = tag.PositionY,
                        TagPositionZ = tag.PositionZ
                    });
                }
            }

            return issues;
        }

        private List<TagAuditIssue> DetectMissingTags(Document document, View activeView, List<TagSnapshot> tags)
        {
            List<TagAuditIssue> issues = new List<TagAuditIssue>();

            try
            {
                // Get all element IDs referenced by tags
                HashSet<long> taggedElementIds = new HashSet<long>();
                foreach (TagSnapshot tag in tags)
                {
                    if (tag.References != null)
                    {
                        foreach (TagReferenceSnapshot reference in tag.References)
                        {
                            if (reference.ElementId.HasValue)
                            {
                                taggedElementIds.Add(reference.ElementId.Value);
                            }
                        }
                    }
                }

                // Scan for elements that should be tagged but aren't
                foreach (string categoryName in _configuration.CategoriesForMissingTagDetection)
                {
                    Category category = null;
                    try
                    {
                        category = document.Settings.Categories.get_Item(categoryName);
                    }
                    catch
                    {
                        continue;
                    }

                    if (category == null)
                    {
                        continue;
                    }

                    FilteredElementCollector collector = new FilteredElementCollector(document, activeView.Id)
                        .OfCategory((BuiltInCategory)category.Id.IntegerValue)
                        .WhereElementIsNotElementType();

                    foreach (Element element in collector)
                    {
                        if (!taggedElementIds.Contains(element.Id.Value))
                        {
                            issues.Add(new TagAuditIssue
                            {
                                IssueType = TagIssueType.MissingTag,
                                Description = $"Element should be tagged but has no tag",
                                ReferencedElementId = element.Id.Value,
                                ReferencedElementName = element.Name,
                                ReferencedElementCategory = categoryName
                            });
                        }
                    }
                }
            }
            catch
            {    
                // Skip missing tag detection if there are errors
            }

            return issues;
        }
    }
}
