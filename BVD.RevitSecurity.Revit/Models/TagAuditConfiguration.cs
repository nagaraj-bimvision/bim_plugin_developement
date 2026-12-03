using System.Collections.Generic;

namespace BVD.RevitSecurity.Revit.Models
{
    public class TagAuditConfiguration
    {
        /// <summary>
        /// Distance threshold in feet for misplaced tag detection.
        /// Default is 1 foot. Tags more than this distance from tagged element are considered misplaced.
        /// </summary>
        public double MisplacedTagDistanceThreshold { get; set; } = 1.0;

        /// <summary>
        /// List of allowed tag family names per category.
        /// If a category is not in this list, all families are allowed.
        /// </summary>
        public Dictionary<string, List<string>> AllowedTagFamiliesByCategory { get; set; } =
            new Dictionary<string, List<string>>();

        /// <summary>
        /// Categories to scan for missing tags. If empty, all categories are scanned.
        /// </summary>
        public List<string> CategoriesForMissingTagDetection { get; set; } =
            new List<string> { "Rooms", "Spaces", "Areas" };

        /// <summary>
        /// Parameter names to check for empty values when detecting empty labels.
        /// </summary>
        public List<string> ParametersToCheckForEmptyLabel { get; set; } =
            new List<string> { "Mark", "Comments", "Description" };

        /// <summary>
        /// Enable detection of missing tags (can be slow on large projects).
        /// </summary>
        public bool DetectMissingTags { get; set; } = false;

        /// <summary>
        /// Enable detection of misplaced tags.
        /// </summary>
        public bool DetectMisplacedTags { get; set; } = true;

        /// <summary>
        /// Enable detection of empty labels.
        /// </summary>
        public bool DetectEmptyLabels { get; set; } = true;

        /// <summary>
        /// Enable detection of invalid tag families.
        /// </summary>
        public bool DetectInvalidTagFamilies { get; set; } = true;
    }
}
