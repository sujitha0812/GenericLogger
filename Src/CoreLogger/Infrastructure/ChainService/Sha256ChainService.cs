using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CoreLogger.Core;
using Newtonsoft.Json;
using System.Linq.Expressions;
using System.Reflection;
using System.Buffers;
using CoreLogger.Constants;

namespace CoreLogger.Infrastructure
{
    /// <summary>
    /// Provides SHA-256 based hash-chain functionality for audit log entries.
    /// Each record hash is calculated using the current record's hashable properties
    /// and the hash of the previous record, creating a tamper-evident chain.
    /// Supports assigning hashes to new entries, resetting the chain, and verifying
    /// the integrity and continuity of an existing audit log chain.
    /// </summary>
    public sealed class Sha256ChainService : IChainService
    {
        private const int HashLength = 64;
        private static readonly string InitialHash = new string('0', HashLength);

        private string LastRecordHash;
        private readonly SHA256 SHA256Instance = SHA256.Create();
        private static readonly char[] HexChars = "0123456789abcdef".ToCharArray();
        private static readonly PropertyInfo[] HashProps = AuditLogEntry.HashProperties;
        private static readonly Func<AuditLogEntry, object>[] HashAccessors = BuildAccessors(HashProps);
        [ThreadStatic] private static StringBuilder PayloadBuilder;

        public Sha256ChainService(string lastHashKey = null)
        {
            LastRecordHash = lastHashKey ?? InitialHash;
        }

        public string Assign(AuditLogEntry entry)
        {
            var recordHash = ComputeHash(entry, LastRecordHash);
            entry.SetChainFields(recordHash, LastRecordHash);

            return LastRecordHash = recordHash;
        }

        public void ResetChain()
        {
            LastRecordHash = InitialHash;
        }

        public LogVerificationReport VerifyChain(List<AuditLogEntry> entries)
        {
            var result = new LogVerificationReport()
            {
                Status = true
            };
            if (entries == null || entries.Count == 0)
            {
                result.Status = false;
                result.Details = "Audit log entries are null.";
                return result;
            }

            string expectedPrevious = null;

            result.TotalRecords = entries.Count;
            result.HashStart = entries.First().RecordHash;
            result.HashEnd = entries.Last().RecordHash;

            foreach (var entry in entries)
            {
                if(entry == null)
                {
                    result.Status = false;
                    result.Details = $"Audit Entry is empty.";
                    expectedPrevious = entry.RecordHash;
                    continue;
                }

                // Verify current record hash with previod
                if (expectedPrevious != null && !string.Equals(entry.PreviousRecordHash, expectedPrevious, StringComparison.OrdinalIgnoreCase))
                {
                    result.Status = false;
                    result.Details = $"Previous record hash mismatch at record {result.VerifiedRecords}.";
                    expectedPrevious = entry.RecordHash;
                    continue;
                }

                // Verify current record itself
                var recomputed = ComputeHash(entry, entry.PreviousRecordHash);
                if (!string.Equals(recomputed, entry.RecordHash, StringComparison.OrdinalIgnoreCase))
                {
                    result.Status = false;
                    result.Details = $"Record hash mismatch at record {result.VerifiedRecords}.";
                    expectedPrevious = entry.RecordHash;
                    continue;
                }

                result.VerifiedRecords++;
                expectedPrevious = entry.RecordHash;
            }

            if (result.Status)
            {
                result.Details = "Hash chain verification successful.";
                result.Status = true;
            }
            return result;
        }

        private static Func<AuditLogEntry, object>[] BuildAccessors(PropertyInfo[] props)
        {
            var accessors = new Func<AuditLogEntry, object>[props.Length];
            for (int i = 0; i < props.Length; i++)
            {
                var entryParam = Expression.Parameter(typeof(AuditLogEntry), "e");
                var propAccess = Expression.Property(entryParam, props[i]);
                var boxed = Expression.Convert(propAccess, typeof(object));
                accessors[i] = Expression.Lambda<Func<AuditLogEntry, object>>(boxed, entryParam).Compile();
            }
            return accessors;
        }


        private string ComputeHash(AuditLogEntry entry, string previousHash)
        {
            if (previousHash == null)
                previousHash = InitialHash;

            StringBuilder sb = PayloadBuilder;

            if (sb == null)
            {
                sb = new StringBuilder(256);
                PayloadBuilder = sb;
            }

            sb.Clear();

            for (int i = 0; i < HashAccessors.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append('\u001F');
                }

                sb.Append(HashProps[i].Name).Append('=');
                sb.Append(GetHashValue(HashAccessors[i](entry)));
            }

            sb.Append('\u001E').Append(previousHash);

            int charCount = sb.Length;

            char[] chars = ArrayPool<char>.Shared.Rent(charCount);

            try
            {
                sb.CopyTo(0, chars, 0, charCount);

                int maxBytes = Encoding.UTF8.GetMaxByteCount(charCount);
                byte[] bytes = ArrayPool<byte>.Shared.Rent(maxBytes);

                try
                {
                    int byteCount = Encoding.UTF8.GetBytes(chars,0,charCount,bytes,0);
                    byte[] hash = SHA256Instance.ComputeHash(bytes,0,byteCount);

                    return ConvertToHex(hash);
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(bytes);
                }
            }
            finally
            {
                ArrayPool<char>.Shared.Return(chars);
            }
        }


        private static string ConvertToHex(byte[] bytes)
        {
            char[] chars = new char[bytes.Length * 2];

            for (int i = 0; i < bytes.Length; i++)
            {
                byte value = bytes[i];

                chars[i * 2] = HexChars[value >> 4];
                chars[i * 2 + 1] = HexChars[value & 0x0F];
            }

            return new string(chars);
        }

        private static object GetHashValue(object value)
        {
            if (value == null)
                return null;

            DateTime dateTime;
            if (value is DateTime)
            {
                dateTime = (DateTime)value;
                return dateTime.ToString(LoggerConstants.DateTimeFormat, CultureInfo.InvariantCulture);
            }

            return value;
        }
    }
}
