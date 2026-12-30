using CoreLogger.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace CoreLogger.Core.Models
{
    /// <summary>
    /// Represents metadata associated with log files, including backup information
    /// and the latest hash value recorded for each log category.
    /// </summary>
    public class LogMetadata
    {
        public DateTime? LastBackupDateTime { get; set; }
        public DateTime? LastFullBackupDateTime { get; set; }
        public List<BackupHistoryItem> BackupHistoryData { get; set; } = new List<BackupHistoryItem>();

        [XmlIgnore]
        public Dictionary<string, string> CategoryLastHashKey { get; set; } = new Dictionary<string, string>();

        [XmlArray("CategoryLastHashKey")]
        [XmlArrayItem("Category")]
        public List<CategoryHashEntry> CategoryLastHashEntries
        {
            get
            {
                return CategoryLastHashKey.Select(x => new CategoryHashEntry
                    {
                        Category = x.Key,
                        LastHash = x.Value
                    }).ToList();
            }
            set
            {
                CategoryLastHashKey = value != null ? value.ToDictionary(x => x.Category, x => x.LastHash) : new Dictionary<string, string>();
            }
        }
    }

    /// <summary>
    /// Represents the last recorded hash value for a specific log category.
    /// </summary>
    public class CategoryHashEntry
    {
        public string Category { get; set; }
        public string LastHash { get; set; }
    }
}
