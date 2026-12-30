# Core Logger

A shared logging module for applications that need structured logs, a tamper-evident audit trail and managed backups. It supports the logging side of 21 CFR Part 11 compliance.

New categories, formatters, sinks and backup strategies can be added without changing the core engine.

> Based on the Core Logger Technical Design Document (TDD) v1.0, initial draft, 2026-08-04.

## Contents

- [Features](#features)
- [Architecture](#architecture)
- [Log categories](#log-categories)
- [Configuration](#configuration)
- [Usage](#usage)
- [Audit trail](#audit-trail)
- [Backup and retention](#backup-and-retention)
- [Error handling](#error-handling)
- [Security](#security)
- [Extending the module](#extending-the-module)
- [Testing](#testing)

## Features

- **Configurable categories:** five mandatory categories, plus any number of application-specific ones
- **Four output formats:** PlainText, JSON, Template and CSV
- **File or database sinks:** buffer size and flush mode are set per category, and file sinks roll over by size or date
- **Hash-chained audit trail:** sequential records, with electronic-signature metadata where sign-off is required
- **Correlation IDs:** one ID links every entry in an operation, across all categories
- **Self-healing configuration:** missing mandatory categories are restored at startup
- **Backups:** Full, Differential and Incremental, each verified by checksum
- **Performance logging:** enabled on a category with the `IsPerformanceLog` attribute
- **Thread-safe:** `LogManager` and all sinks support concurrent calls from multiple threads and stations
- **Low overhead:** non-Audit categories use buffered asynchronous writes
- **Settings UI:** for administering the options above

## Architecture

Each layer depends only on the abstractions of the layer below it.

```mermaid
classDiagram
    class LogManager {
        +Log(categoryKey, level, message, ex)
        +LogAudit(AuditLogEntry)
        +Flush(categoryKey)
        +FlushAll()
    }
    class LogCategoryBase {
        <<abstract>>
        +Key
        +Settings
        +Write(LogEntry)
        +Flush()
        #PreWriteProcess(LogEntry)
        #PostWriteProcess(LogEntry)
    }
    class IConfigLoader {
        <<interface>>
        +Load(path)
        +Save(config, path)
        +SelfHeal(config)
    }
    class ICorrelationContext {
        <<interface>>
        +CurrentId
        +Begin(operationName)
        +End(operationName)
    }
    class ILogFormatter {
        <<interface>>
        +Format(LogEntry)
    }
    class ILogSink {
        <<interface>>
        +Write(string)
        +Flush()
        +Rotate()
    }
    class IAuditChainService {
        <<interface>>
        +AuditFailed
        +Assign(AuditLogEntry)
        +VerifyChain(entries)
    }
    class IBackupStrategy {
        <<interface>>
        +ExecuteAsync(BackupJobSettings)
    }
    class CategoryAttributes {
        +Key
        +Enabled
        +IsPerformanceLog
        +LogPath
        +Format
        +RetainDays
    }
    class AuditLogEntry {
        +SequenceId
        +UserId
        +Action
        +RecordHash
        +PreviousRecordHash
    }

    LogManager ..> LogCategoryBase : dispatches
    LogManager ..> IConfigLoader : loads configuration
    LogManager ..> ICorrelationContext : uses
    LogCategoryBase ..> ILogFormatter : formats via
    LogCategoryBase ..> ILogSink : persists via
    LogCategoryBase ..> IAuditChainService : collects hash chain
    LogCategoryBase ..> IBackupStrategy : backs up
    LogCategoryBase ..> CategoryAttributes : uses
    IAuditChainService ..> AuditLogEntry : returns
```

| Component | Responsibility |
|---|---|
| `LogManager` | Main entry point. Resolves categories, applies correlation, and coordinates formatting, persistence, flushing and audit logging |
| `LogCategoryBase` | Common workflow for all categories: validate, format, write, flush. Provides hooks for specialized categories |
| `ILogFormatter` | Converts a `LogEntry` to its output format |
| `ILogSink` | Persists formatted records to a destination such as a file or database |
| `IAuditChainService` | Assigns sequence numbers, generates hashes and verifies audit integrity |
| `IBackupStrategy` | Runs a Full, Differential or Incremental backup |
| `IConfigLoader` | Loads, validates, saves and self-heals the configuration |
| `ICorrelationContext` | Manages Correlation IDs during an operation |
| `CategoryAttributes` | Holds the settings for one category |
| `AuditLogEntry` | Represents one structured audit record |

## Log categories

These categories are mandatory. If one is missing from the configuration at startup, it is recreated with default attributes and a Warning entry records the correction.

- Application
- Debug
- Audit
- Security
- Communication

Applications can add their own categories through configuration.

## Configuration

Categories are configured in XML. Each one has these attributes:

| Attribute | Purpose |
|---|---|
| `Key` | Identifies the category |
| `Enabled` | Turns the category on or off. Audit cannot be disabled |
| `IsPerformanceLog` | Marks the category as a performance log |
| `LogPath` | Storage location |
| `Format` | `PlainText`, `JSON`, `Template` or `CSV` |
| `RetainDays` | Retention period in days |

Buffer size, flush mode and minimum log level are also set per category.

Example (illustrative; the TDD does not define the final XML schema):

```xml
<LogCategories>
  <Category Key="Application" Enabled="true" IsPerformanceLog="false"
            LogPath="Logs/Application" Format="PlainText" RetainDays="90" />
  <Category Key="InspectionTiming" Enabled="true" IsPerformanceLog="true"
            LogPath="Logs/InspectionTiming" Format="CSV" RetainDays="30" />
</LogCategories>
```

## Usage

These C# examples are illustrative. Method names and parameters come from the TDD class diagram; setup code, the `LogLevel` type and property types may differ in the implementation.

### Write a log entry

```csharp
logManager.Log("Application", LogLevel.Info, "Application started", null);

try
{
    LoadRecipe();
}
catch (Exception ex)
{
    logManager.Log("Application", LogLevel.Error, "Recipe could not be loaded", ex);
}
```

### Correlate an operation

```csharp
correlationContext.Begin("InspectPart");
try
{
    logManager.Log("Communication", LogLevel.Info, "Trigger received", null);
    logManager.Log("Application", LogLevel.Info, "Inspection complete", null);
}
finally
{
    correlationContext.End("InspectPart");
}
```

### Write an audit entry

```csharp
logManager.LogAudit(new AuditLogEntry
{
    UserId = currentUser.Id,
    Action = "Approve"
});
```

Do not set `SequenceId`, `RecordHash` or `PreviousRecordHash`. The engine assigns them.

### Flush buffered entries

```csharp
logManager.Flush("Application"); // one category
logManager.FlushAll();           // all categories
```

## Audit trail

An audit entry is recorded for each of these actions:

`Create` · `Modify` · `Delete` · `Approve` · `Reject` · `Override` · `Login` · `Logout` · `ConfigChange` · `Export`

- Each record stores its own hash and the previous record's hash, so a later alteration breaks the chain.
- The chain is verified periodically. Any break is flagged as Critical.
- Entries that require sign-off also store the signature's meaning, signer identity and timestamp.

## Backup and retention

- Full, Differential and Incremental backups cover both log and audit data.
- Every backup is followed by a checksum verification.
- If a backup fails, the previous good backup is kept and the job is retried on the next scheduled run.
- Data past its category's retention period is purged or archived.

## Error handling

A logging failure must never crash or block the host application. The one exception is an Audit write failure where compliance policy requires the operation to stop.

| Failure | Behavior |
|---|---|
| Invalid or unknown category in config | Entry is ignored with a Warning; startup continues |
| Mandatory category missing | Recreated with defaults; Warning recorded |
| Corrupted config XML | Compiled-in defaults are used; Critical entry in the internal log |
| Log entry for an undefined key | Written to the default category; Warning in the internal log |
| Log path unreachable or disk full | Falls back to a local path or in-memory ring buffer; Critical entry in the Application log |
| Audit write failure | Retried, then escalated to Critical. An event is raised so the application can block the operation, per compliance policy |
| Hash-chain break | Flagged as Critical |
| Backup failure or checksum mismatch | Job marked failed; previous good backup kept; Critical entry raised; retried on the next scheduled run |

**Host applications should handle the audit failure event** and block the affected operation where compliance policy requires it. Otherwise a change could go ahead without an audit record.

## Security

- Only authorized roles can change the logging configuration. Each change is audited with its old and new values.
- The Audit category cannot be disabled, edited or deleted through the UI or API. Only the engine writes to it.
- Connection strings, device identifiers, credentials and PII must be masked or redacted before formatting in non-Audit logs.
- Audit and Security storage is also restricted at the OS or database level. No role has update or delete rights on Audit data in normal operation.
- Audit data is encrypted at rest where the deployment requires it, and in transit when logs are shipped to a central location.

## Extending the module

| To add | Do this |
|---|---|
| A category | Add it to the configuration |
| A category with custom behavior | Derive from `LogCategoryBase` and override `PreWriteProcess` or `PostWriteProcess` |
| An output format | Implement `ILogFormatter` |
| A storage destination | Implement `ILogSink` |
| A backup type | Implement `IBackupStrategy` |
| A configuration source | Implement `IConfigLoader` |

## Testing

| Layer | Covers |
|---|---|
| Unit | Formatters, sinks, categories, audit chain, backup strategies, configuration loading and self-healing |
| Integration | Full logging flow, configuration reload, self-healing, correlation, backup and restore |
| Concurrency and load | Concurrent writers, buffering under load, Audit isolation, logging overhead |
| Failure and resilience | Disk full, invalid path, formatter failure, audit write failure, clock drift |
| Security | Audit modification attempts, authorization, auditing of configuration changes |
| Compliance (21 CFR Part 11) | IQ, OQ and PQ, including audit trail verification |
| Regression | Full unit and integration suites, plus mandatory categories and configuration across dependent applications |

## Document control

| Role | Name |
|---|---|
| Author | Sujitha R |
