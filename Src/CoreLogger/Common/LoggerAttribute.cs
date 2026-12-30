using System;
using System.Reflection;

namespace CoreLogger
{
    /// <summary>
    /// Specifies the column order of a property when the object is serialized to CSV.
    /// Preserve the existing CSV property order without modification, as the order is part of the tamper-evident verification process.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class CsvOrderAttribute : Attribute
    {
        /// <summary>
        /// Gets the zero-based order of the property in the CSV output.
        /// </summary>
        public int Order { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="CsvOrderAttribute"/> class.
        /// </summary>
        /// <param name="order">
        /// The order in which the property should appear in the CSV output.
        /// </param>
        public CsvOrderAttribute(int order)
        {
            Order = order;
        }

        public static int GetOrder(PropertyInfo property)
        {
            return property?.GetCustomAttribute<CsvOrderAttribute>()?.Order ?? int.MaxValue;
        }
    }

    /// <summary>
    /// Indicates that a property should be excluded from hash-chain processing.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class ChainServiceIgnoreAttribute : Attribute
    {
    }
}
