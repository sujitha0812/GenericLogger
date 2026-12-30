using System.Data.Entity;

namespace CoreLogger.Infrastructure
{
    [DbConfigurationType(typeof(MySql.Data.EntityFramework.MySqlEFConfiguration))]
    internal sealed class LogDbContext : DbContext
    {
        public LogDbContext(string connectionString) : base(connectionString)
        {
        }

        public DbSet<LogRecord> LogRecords { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            var entity = modelBuilder.Entity<LogRecord>();

            entity.ToTable("LogRecords");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RawLine).IsRequired();
            entity.HasIndex(x => new
            {
                x.InsertedAt
            });
        }
    }
}