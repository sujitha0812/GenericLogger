 using System;
using System.Linq;
using System.Reflection;

namespace CoreLogger.Core
{
    /// <summary>
    /// Represents an audit log entry that extends a standard log entry with
    /// information required to maintain and verify the integrity of the audit log chain.
    /// </summary>
    public class AuditLogEntry : StandardLogEntryBase
    {
        [CsvOrder(9)]
        public string EventId { get; internal set; }

        [CsvOrder(10)]
        public string UserId { get; set; }

        [CsvOrder(11)]
        public string UserFullName { get; set; }

        [CsvOrder(12)]
        public string ApplicationName { get; set; }

        [CsvOrder(13)]
        public string ApplicationVersion { get; set; }

        [CsvOrder(14)]
        public string ComputerName { get; set; }


        [CsvOrder(16)]
        public string Action { get; set; }

        [CsvOrder(17)]
        public string EntityType { get; set; }

        [CsvOrder(18)]
        public string EntityId { get; set; }

        [CsvOrder(19)]
        public string FieldName { get; set; }

        [CsvOrder(20)]
        public string OldValue { get; set; }

        [CsvOrder(21)]
        public string NewValue { get; set; }

        [CsvOrder(22)]
        public string Reason { get; set; }

        [CsvOrder(23)]
        public bool IsSigned { get; internal set; }

        [CsvOrder(24)]
        public string SignatureMeaning { get; internal set; }

        [CsvOrder(25)]
        public string SignedBy { get; internal set; }

        [CsvOrder(26)]
        [ChainServiceIgnore]
        public DateTime? SignatureTimestamp { get; internal set; }

        [CsvOrder(27)]
        public string SignatureId { get; internal set; }

        [CsvOrder(28)]
        [ChainServiceIgnore]
        public string RecordHash { get; internal set; }

        [CsvOrder(29)]
        [ChainServiceIgnore]
        public string PreviousRecordHash { get; internal set; }


        public void SetChainFields(string recordHash, string previousRecordHash)
        {
            RecordHash = recordHash;
            PreviousRecordHash = previousRecordHash;
        }

        public void SetSignature(string signatureId,string signedBy,string signatureMeaning,DateTime signatureTimestamp)
        {
            SignatureId = signatureId;
            SignedBy = signedBy;
            SignatureMeaning = signatureMeaning;
            SignatureTimestamp = signatureTimestamp;
            IsSigned = true;
        }

        public static readonly PropertyInfo[] HashProperties =
            typeof(AuditLogEntry).GetProperties().Where(p => !Attribute.IsDefined(p, typeof(ChainServiceIgnoreAttribute))).OrderBy(p => p.Name).ToArray();
    }
}
