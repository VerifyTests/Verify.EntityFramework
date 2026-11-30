# <img src="/src/icon.png" height="30px"> Verify.EntityFramework

[![Discussions](https://img.shields.io/badge/Verify-Discussions-yellow?svg=true&label=)](https://github.com/orgs/VerifyTests/discussions)
[![Build status](https://github.com/VerifyTests/Verify.EntityFramework/actions/workflows/build.yml/badge.svg)](https://github.com/VerifyTests/Verify.EntityFramework/actions/workflows/build.yml)
[![NuGet Status](https://img.shields.io/nuget/v/Verify.EntityFramework.svg?label=Verify.EntityFramework)](https://www.nuget.org/packages/Verify.EntityFramework/)
[![NuGet Status](https://img.shields.io/nuget/v/Verify.EntityFrameworkClassic.svg?label=Verify.EntityFrameworkClassic)](https://www.nuget.org/packages/Verify.EntityFrameworkClassic/)

Extends [Verify](https://github.com/VerifyTests/Verify) to allow snapshot testing with EntityFramework.<!-- singleLineInclude: intro. path: /docs/intro.include.md -->

**See [Milestones](../../milestones?state=closed) for release notes.**


## Sponsors


<!-- include: sponsors. path: /docs/sponsors.include.md -->
### Entity Framework Extensions

[Entity Framework Extensions](https://entityframework-extensions.net/?utm_source=simoncropp&utm_medium=Verify.EntityFramework) is a major sponsor and is proud to contribute to the development this project.

[![Entity Framework Extensions](https://raw.githubusercontent.com/VerifyTests/Verify.EntityFramework/refs/heads/main/docs/zzz.png)](https://entityframework-extensions.net/?utm_source=simoncropp&utm_medium=Verify.EntityFramework)

### Developed using JetBrains IDEs

[![JetBrains logo.](https://raw.githubusercontent.com/VerifyTests/Verify.EntityFramework/main/docs/jetbrains.png)](https://jb.gg/OpenSourceSupport)<!-- endInclude -->


## NuGet

 * https://nuget.org/packages/Verify.EntityFramework/
 * https://nuget.org/packages/Verify.EntityFrameworkClassic/


## Enable

Enable VerifyEntityFramework once at assembly load time:


### EF Core

<!-- snippet: EnableCore -->
<a id='snippet-EnableCore'></a>
```cs
static IModel GetDbModel()
{
    var options = new DbContextOptionsBuilder<SampleDbContext>();
    options.UseSqlServer("fake");
    using var data = new SampleDbContext(options.Options);
    return data.Model;
}

[ModuleInitializer]
public static void Init()
{
    var model = GetDbModel();
    VerifyEntityFramework.Initialize(model);
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/ModuleInitializer.cs#L5-L22' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnableCore' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The `GetDbModel` pattern allows an instance of the `IModel` to be stored for use when `IgnoreNavigationProperties` is called inside tests. This is optional, and instead can be passed explicitly to `IgnoreNavigationProperties`.


### EF Classic

<!-- snippet: EnableClassic -->
<a id='snippet-EnableClassic'></a>
```cs
[ModuleInitializer]
public static void Init() =>
    VerifyEntityFrameworkClassic.Initialize();
```
<sup><a href='/src/Verify.EntityFrameworkClassic.Tests/ModuleInitializer.cs#L3-L9' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnableClassic' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


## Recording

Recording allows all commands executed by EF to be captured and then (optionally) verified.


### Enable

Call `EnableRecording()` on `DbContextOptionsBuilder`.

<!-- snippet: EnableRecording -->
<a id='snippet-EnableRecording'></a>
```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseSqlServer(connection);
builder.EnableRecording();
var data = new SampleDbContext(builder.Options);
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L450-L457' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnableRecording' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

`EnableRecording` should only be called in the test context.


### Usage

To start recording call `Recording.Start()`. The results will be automatically included in verified file.

<!-- snippet: Recording -->
<a id='snippet-Recording'></a>
```cs
var company = new Company
{
    Name = "Title"
};
data.Add(company);
await data.SaveChangesAsync();

Recording.Start();

await data
    .Companies
    .Where(_ => _.Name == "Title")
    .ToListAsync();

await Verify();
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L549-L567' title='Snippet source file'>snippet source</a> | <a href='#snippet-Recording' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Will result in the following verified file:

<!-- snippet: CoreTests.RecordingTest.verified.txt -->
<a id='snippet-CoreTests.RecordingTest.verified.txt'></a>
```txt
{
  ef: {
    Type: ReaderExecutedAsync,
    HasTransaction: false,
    Text:
select c.Id,
       c.Name
from   Companies as c
where  c.Name = N'Title'
  }
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.RecordingTest.verified.txt#L1-L11' title='Snippet source file'>snippet source</a> | <a href='#snippet-CoreTests.RecordingTest.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


Sql entries can be explicitly read using `Recording.Stop()`, optionally filtered, and passed to Verify:

<!-- snippet: RecordingSpecific -->
<a id='snippet-RecordingSpecific'></a>
```cs
var company = new Company
{
    Name = "Title"
};
data.Add(company);
await data.SaveChangesAsync();

Recording.Start();

await data
    .Companies
    .Where(_ => _.Name == "Title")
    .ToListAsync();

var entries = Recording.Stop();
//TODO: optionally filter the results
await Verify(
    new
    {
        target = data.Companies.Count(),
        entries
    });
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L773-L798' title='Snippet source file'>snippet source</a> | <a href='#snippet-RecordingSpecific' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### DbContext spanning

`Recording.Start()` can be called on different DbContext instances (built from the same options) and the results will be aggregated.

<!-- snippet: MultiDbContexts -->
<a id='snippet-MultiDbContexts'></a>
```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseSqlServer(connectionString);
builder.EnableRecording();

await using var data1 = new SampleDbContext(builder.Options);
Recording.Start();
var company = new Company
{
    Name = "Title"
};
data1.Add(company);
await data1.SaveChangesAsync();

await using var data2 = new SampleDbContext(builder.Options);
await data2
    .Companies
    .Where(_ => _.Name == "Title")
    .ToListAsync();

await Verify();
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L517-L540' title='Snippet source file'>snippet source</a> | <a href='#snippet-MultiDbContexts' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

<!-- snippet: CoreTests.MultiDbContexts.verified.txt -->
<a id='snippet-CoreTests.MultiDbContexts.verified.txt'></a>
```txt
{
  ef: [
    {
      Type: ReaderExecutedAsync,
      HasTransaction: false,
      Parameters: {
        @p0 (Int32): 0,
        @p1 (String): Title
      },
      Text:
set implicit_transactions off;

set nocount on;

insert  into Companies (Id, Name)
values                 (@p0, @p1)
    },
    {
      Type: ReaderExecutedAsync,
      HasTransaction: false,
      Text:
select c.Id,
       c.Name
from   Companies as c
where  c.Name = N'Title'
    }
  ]
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.MultiDbContexts.verified.txt#L1-L28' title='Snippet source file'>snippet source</a> | <a href='#snippet-CoreTests.MultiDbContexts.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Disabling Recording for an instance

<!-- snippet: RecordingDisableForInstance -->
<a id='snippet-RecordingDisableForInstance'></a>
```cs
var company = new Company
{
    Name = "Title"
};
data.Add(company);
await data.SaveChangesAsync();

Recording.Start();

await data
    .Companies
    .Where(_ => _.Name == "Title")
    .ToListAsync();
data.DisableRecording();
await data
    .Companies
    .Where(_ => _.Name == "Disabled")
    .ToListAsync();

await Verify();
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L645-L668' title='Snippet source file'>snippet source</a> | <a href='#snippet-RecordingDisableForInstance' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

<!-- snippet: CoreTests.RecordingDisabledTest.verified.txt -->
<a id='snippet-CoreTests.RecordingDisabledTest.verified.txt'></a>
```txt
{
  ef: {
    Type: ReaderExecutedAsync,
    HasTransaction: false,
    Text:
select c.Id,
       c.Name
from   Companies as c
where  c.Name = N'Title'
  }
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.RecordingDisabledTest.verified.txt#L1-L11' title='Snippet source file'>snippet source</a> | <a href='#snippet-CoreTests.RecordingDisabledTest.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Disabling Recording globally

Recording is attached by `EnableRecording()`. Pass `recordCommands: false` to `Initialize` to leave that interceptor unattached, which makes every subsequent `EnableRecording()` call a no-op:

<!-- snippet: DisableRecording -->
<a id='snippet-DisableRecording'></a>
```cs
VerifyEntityFramework.Initialize(data, recordCommands: false);
```
<sup><a href='/src/Verify.EntityFramework.RecordingDisabledTests/ModuleInitializer.cs#L8-L12' title='Snippet source file'>snippet source</a> | <a href='#snippet-DisableRecording' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Only recording is disabled. The converters, and the queryable to SQL file converter, are still registered.

This is useful when another package records the same commands. [Verify.SqlServer](https://github.com/VerifyTests/Verify.SqlServer) subscribes to the `Microsoft.Data.SqlClient` diagnostic listener and records under the name `sql`. Since EF Core executes its commands through `SqlCommand`, with both packages recording every command EF executes is captured twice: once as `ef` and once as `sql`. Disable one of the two:

 * `VerifyEntityFramework.Initialize(model, recordCommands: false)` keeps the `sql` entries.
 * `VerifySqlServer.Initialize(recordCommands: false)` keeps the `ef` entries, which also carry the command `Type` and transaction state. It has to be called before `VerifierSettings.InitializePlugins()`, otherwise plugin discovery initializes Verify.SqlServer first with recording enabled, and the explicit call throws `Already Initialized`.


### InMemory

The [InMemory provider](https://learn.microsoft.com/en-us/ef/core/providers/in-memory/) executes no SQL, so there are no commands to record. Instead `EnableRecording()` records:

 * Each query, as the LINQ expression that EF executes, with captured variables extracted to `Parameters`.
 * Each `SaveChanges`, as the entities being added, modified, and deleted, in the same format as [ChangeTracking](#changetracking).

<!-- snippet: EnableRecordingInMemory -->
<a id='snippet-EnableRecordingInMemory'></a>
```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseInMemoryDatabase(databaseName);
builder.EnableRecording();
var data = new SampleDbContext(builder.Options);
```
<sup><a href='/src/Verify.EntityFramework.Tests/InMemoryRecordingTests.cs#L6-L13' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnableRecordingInMemory' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

<!-- snippet: RecordingInMemory -->
<a id='snippet-RecordingInMemory'></a>
```cs
Recording.Start();

data.Add(
    new Company
    {
        Id = 1,
        Name = "Title"
    });
await data.SaveChangesAsync();

await data
    .Companies
    .Where(_ => _.Name == "Title")
    .ToListAsync();

await Verify();
```
<sup><a href='/src/Verify.EntityFramework.Tests/InMemoryRecordingTests.cs#L21-L40' title='Snippet source file'>snippet source</a> | <a href='#snippet-RecordingInMemory' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Will result in the following verified file:

<!-- snippet: InMemoryRecordingTests.RecordingInMemory.verified.txt -->
<a id='snippet-InMemoryRecordingTests.RecordingInMemory.verified.txt'></a>
```txt
{
  ef: [
    {
      Type: SaveChangesAsync,
      Added: {
        Company: {
          Id: 1,
          Name: Title
        }
      }
    },
    {
      Type: QueryAsync,
      Text:
DbSet<Company>()
    .Where(_ => _.Name == "Title")
    }
  ]
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/InMemoryRecordingTests.RecordingInMemory.verified.txt#L1-L19' title='Snippet source file'>snippet source</a> | <a href='#snippet-InMemoryRecordingTests.RecordingInMemory.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Queries compiled with `EF.CompileQuery` or `EF.CompileAsyncQuery` are not recorded, since after being compiled they execute without passing through the query compiler.


## ChangeTracking

Added, deleted, and Modified entities can be verified by performing changes on a DbContext and then verifying the instance of ChangeTracking. This approach leverages the [EntityFramework ChangeTracker](https://docs.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.changetracking.changetracker).


### Added entity

This test:

<!-- snippet: Added -->
<a id='snippet-Added'></a>
```cs
[Test]
public async Task Added()
{
    var options = DbContextOptions();

    await using var data = new SampleDbContext(options);
    var company = new Company
    {
        Name = "company name"
    };
    data.Add(company);
    await Verify(data.ChangeTracker);
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L98-L114' title='Snippet source file'>snippet source</a> | <a href='#snippet-Added' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Will result in the following verified file:

<!-- snippet: CoreTests.Added.verified.txt -->
<a id='snippet-CoreTests.Added.verified.txt'></a>
```txt
{
  Added: {
    Company: {
      Id: 0,
      Name: company name
    }
  }
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.Added.verified.txt#L1-L8' title='Snippet source file'>snippet source</a> | <a href='#snippet-CoreTests.Added.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Deleted entity

This test:

<!-- snippet: Deleted -->
<a id='snippet-Deleted'></a>
```cs
[Test]
public async Task Deleted()
{
    var options = DbContextOptions();

    await using var data = new SampleDbContext(options);
    data.Add(new Company
    {
        Name = "company name"
    });
    await data.SaveChangesAsync();

    var company = data.Companies.Single();
    data.Companies.Remove(company);
    await Verify(data.ChangeTracker);
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L116-L135' title='Snippet source file'>snippet source</a> | <a href='#snippet-Deleted' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Will result in the following verified file:

<!-- snippet: CoreTests.Deleted.verified.txt -->
<a id='snippet-CoreTests.Deleted.verified.txt'></a>
```txt
{
  Deleted: {
    Company: {
      Id: 0
    }
  }
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.Deleted.verified.txt#L1-L7' title='Snippet source file'>snippet source</a> | <a href='#snippet-CoreTests.Deleted.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Modified entity

This test:

<!-- snippet: Modified -->
<a id='snippet-Modified'></a>
```cs
[Test]
public async Task Modified()
{
    var options = DbContextOptions();

    await using var data = new SampleDbContext(options);
    var company = new Company
    {
        Name = "old name"
    };
    data.Add(company);
    await data.SaveChangesAsync();

    data.Companies.Single()
        .Name = "new name";
    await Verify(data.ChangeTracker);
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L137-L157' title='Snippet source file'>snippet source</a> | <a href='#snippet-Modified' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Will result in the following verified file:

<!-- snippet: CoreTests.Modified.verified.txt -->
<a id='snippet-CoreTests.Modified.verified.txt'></a>
```txt
{
  Modified: {
    Company: {
      Id: 0,
      Name: {
        Original: old name,
        Current: new name
      }
    }
  }
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.Modified.verified.txt#L1-L11' title='Snippet source file'>snippet source</a> | <a href='#snippet-CoreTests.Modified.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


## Queryable

This test:

<!-- snippet: Queryable -->
<a id='snippet-Queryable'></a>
```cs
var queryable = data.Companies
    .Where(_ => _.Name == "company name");
await Verify(queryable);
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L389-L395' title='Snippet source file'>snippet source</a> | <a href='#snippet-Queryable' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Will result in the following verified files:


### EF Core


#### CoreTests.Queryable.verified.txt

<!-- snippet: CoreTests.Queryable.verified.txt -->
<a id='snippet-CoreTests.Queryable.verified.txt'></a>
```txt
[
  {
    Name: company name
  }
]
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.Queryable.verified.txt#L1-L5' title='Snippet source file'>snippet source</a> | <a href='#snippet-CoreTests.Queryable.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


#### CoreTests.Queryable.verified.sql

<!-- snippet: CoreTests.Queryable.verified.sql -->
<a id='snippet-CoreTests.Queryable.verified.sql'></a>
```sql
select c.Id,
       c.Name
from   Companies as c
where  c.Name = N'company name'
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.Queryable.verified.sql#L1-L4' title='Snippet source file'>snippet source</a> | <a href='#snippet-CoreTests.Queryable.verified.sql' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### EF Classic


#### ClassicTests.Queryable.verified.txt

<!-- snippet: ClassicTests.Queryable.verified.txt -->
<a id='snippet-ClassicTests.Queryable.verified.txt'></a>
```txt
SELECT 
    [Extent1].[Id] AS [Id], 
    [Extent1].[Content] AS [Content]
    FROM [dbo].[Companies] AS [Extent1]
    WHERE N'value' = [Extent1].[Content]
```
<sup><a href='/src/Verify.EntityFrameworkClassic.Tests/ClassicTests.Queryable.verified.txt#L1-L5' title='Snippet source file'>snippet source</a> | <a href='#snippet-ClassicTests.Queryable.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


## AllData

This test:

<!-- snippet: AllData -->
<a id='snippet-AllData'></a>
```cs
await Verify(data.AllData())
    .AddExtraSettings(
        serializer =>
            serializer.TypeNameHandling = TypeNameHandling.Objects);
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L368-L375' title='Snippet source file'>snippet source</a> | <a href='#snippet-AllData' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Will result in the following verified file with all data in the database:

<!-- snippet: CoreTests.AllData.verified.txt -->
<a id='snippet-CoreTests.AllData.verified.txt'></a>
```txt
[
  {
    $type: Company,
    Id: 1,
    Name: Company1
  },
  {
    $type: Company,
    Id: 4,
    Name: Company2
  },
  {
    $type: Company,
    Id: 6,
    Name: Company3
  },
  {
    $type: Company,
    Id: 7,
    Name: Company4
  },
  {
    $type: Employee,
    Id: 2,
    CompanyId: 1,
    Name: Employee1,
    Age: 25
  },
  {
    $type: Employee,
    Id: 3,
    CompanyId: 1,
    Name: Employee2,
    Age: 31
  },
  {
    $type: Employee,
    Id: 5,
    CompanyId: 4,
    Name: Employee4,
    Age: 34
  }
]
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.AllData.verified.txt#L1-L43' title='Snippet source file'>snippet source</a> | <a href='#snippet-CoreTests.AllData.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


## Model diagram

An `IModel` can be verified as a [Mermaid ER diagram](https://mermaid.js.org/syntax/entityRelationshipDiagram.html), using [DbToMermaid](https://github.com/SimonCropp/DbToMermaid). EF Core only.

<!-- snippet: ModelDiagram -->
<a id='snippet-ModelDiagram'></a>
```cs
await Verify(data.Model);
```
<sup><a href='/src/Verify.EntityFramework.Tests/ModelDiagramTests.cs#L10-L14' title='Snippet source file'>snippet source</a> | <a href='#snippet-ModelDiagram' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Result: [ModelDiagramTests.Markdown.verified.md](/src/Verify.EntityFramework.Tests/ModelDiagramTests.Markdown.verified.md)

The diagram can be verified as markdown, svg, png, or any combination. One file is verified for each format.

<!-- snippet: ModelDiagramFormats -->
<a id='snippet-ModelDiagramFormats'></a>
```cs
await Verify(data.Model)
    .ModelAsDiagram(
        ModelDiagramFormat.Markdown |
        ModelDiagramFormat.Svg |
        ModelDiagramFormat.Png);
```
<sup><a href='/src/Verify.EntityFramework.Tests/ModelDiagramTests.cs#L22-L30' title='Snippet source file'>snippet source</a> | <a href='#snippet-ModelDiagramFormats' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Result:

 * [ModelDiagramTests.Formats.verified.md](/src/Verify.EntityFramework.Tests/ModelDiagramTests.Formats.verified.md)
 * [ModelDiagramTests.Formats.verified.svg](/src/Verify.EntityFramework.Tests/ModelDiagramTests.Formats.verified.svg)
 * [ModelDiagramTests.Formats.verified.png](/src/Verify.EntityFramework.Tests/ModelDiagramTests.Formats.verified.png)

<img src="/src/Verify.EntityFramework.Tests/ModelDiagramTests.Formats.verified.png" alt="ModelDiagramTests.Formats.verified.png">

Available values:

<!-- snippet: ModelDiagramFormat.cs -->
<a id='snippet-ModelDiagramFormat.cs'></a>
```cs
namespace VerifyTests.EntityFramework;

/// <summary>
/// The files produced when a model is verified as a diagram. Can be combined.
/// </summary>
[Flags]
public enum ModelDiagramFormat
{
    /// <summary>
    /// A Mermaid ER diagram in a markdown code block. Uses the `md` extension.
    /// </summary>
    Markdown = 1,

    /// <summary>
    /// The diagram rendered to an image. Uses the `svg` extension.
    /// </summary>
    Svg = 2,

    /// <summary>
    /// The diagram rendered to an image. Uses the `png` extension.
    /// </summary>
    Png = 4,

    All = Markdown | Svg | Png
}
```
<sup><a href='/src/Verify.EntityFramework/ModelDiagramFormat.cs#L1-L25' title='Snippet source file'>snippet source</a> | <a href='#snippet-ModelDiagramFormat.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The entity types included in the diagram can be filtered. Foreign keys to an excluded entity type are omitted.

<!-- snippet: ModelDiagramFilter -->
<a id='snippet-ModelDiagramFilter'></a>
```cs
await Verify(data.Model)
    // exclude the Employee entity
    .ModelDiagramFilter(_ => _.ClrType != typeof(Employee));
```
<sup><a href='/src/Verify.EntityFramework.Tests/ModelDiagramTests.cs#L38-L44' title='Snippet source file'>snippet source</a> | <a href='#snippet-ModelDiagramFilter' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

To render only the table names, without columns:

<!-- snippet: ModelDiagramNamesOnly -->
<a id='snippet-ModelDiagramNamesOnly'></a>
```cs
await Verify(data.Model)
    .ModelAsDiagram(namesOnly: true);
```
<sup><a href='/src/Verify.EntityFramework.Tests/ModelDiagramTests.cs#L52-L57' title='Snippet source file'>snippet source</a> | <a href='#snippet-ModelDiagramNamesOnly' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

A rendered png may not be pixel identical across machines, so compare using [ssim](https://github.com/VerifyTests/Verify/blob/main/docs/comparer.md):

<!-- snippet: UseSsimForPng -->
<a id='snippet-UseSsimForPng'></a>
```cs
VerifierSettings.UseSsimForPng();
```
<sup><a href='/src/Verify.EntityFramework.Tests/ModuleInitializer.cs#L27-L31' title='Snippet source file'>snippet source</a> | <a href='#snippet-UseSsimForPng' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The svg and png are rendered by [Naiad](https://github.com/Papyrine/Naiad). Its build check requires a sponsorship, or exemption, property to be set in the consuming project. The build error lists the options.


## IgnoreNavigationProperties

`IgnoreNavigationProperties` extends `SerializationSettings` to exclude all navigation properties from serialization:

<!-- snippet: IgnoreNavigationProperties -->
<a id='snippet-IgnoreNavigationProperties'></a>
```cs
[Test]
public async Task IgnoreNavigationProperties()
{
    var options = DbContextOptions();

    await using var data = new SampleDbContext(options);

    var company = new Company
    {
        Name = "company"
    };
    var employee = new Employee
    {
        Name = "employee",
        Company = company
    };
    await Verify(employee)
        .IgnoreNavigationProperties();
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L159-L181' title='Snippet source file'>snippet source</a> | <a href='#snippet-IgnoreNavigationProperties' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Ignore globally

<!-- snippet: IgnoreNavigationPropertiesGlobal -->
<a id='snippet-IgnoreNavigationPropertiesGlobal'></a>
```cs
var options = DbContextOptions();
using var data = new SampleDbContext(options);
VerifyEntityFramework.IgnoreNavigationProperties();
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L209-L215' title='Snippet source file'>snippet source</a> | <a href='#snippet-IgnoreNavigationPropertiesGlobal' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


## WebApplicationFactory

To be able to use [WebApplicationFactory](https://docs.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.mvc.testing.webapplicationfactory-1) for [integration testing](https://docs.microsoft.com/en-us/aspnet/core/test/integration-tests) an identifier must be used to be able to retrieve the recorded commands. Start by enable recording with a unique identifier, for example the test name or a GUID:

<!-- snippet: EnableRecordingWithIdentifier -->
<a id='snippet-EnableRecordingWithIdentifier'></a>
```cs
protected override void ConfigureWebHost(IWebHostBuilder webBuilder)
{
    var dataBuilder = new DbContextOptionsBuilder<SampleDbContext>()
        .EnableRecording(name)
        .UseSqlServer(connectionString);
    webBuilder.ConfigureTestServices(
        _ => _.AddScoped(
            _ => dataBuilder.Options));
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L727-L739' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnableRecordingWithIdentifier' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Then use the same identifier for recording:

<!-- snippet: RecordWithIdentifier -->
<a id='snippet-RecordWithIdentifier'></a>
```cs
var httpClient = factory.CreateClient();

Recording.Start(testName);

var companies = await httpClient.GetFromJsonAsync<Company[]>("/companies");

var entries = Recording.Stop(testName);
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L700-L710' title='Snippet source file'>snippet source</a> | <a href='#snippet-RecordWithIdentifier' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The results will not be automatically included in verified file so it will have to be verified manually:

<!-- snippet: VerifyRecordedCommandsWithIdentifier -->
<a id='snippet-VerifyRecordedCommandsWithIdentifier'></a>
```cs
await Verify(
    new
    {
        target = companies!.Length,
        sql = entries
    });
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L712-L721' title='Snippet source file'>snippet source</a> | <a href='#snippet-VerifyRecordedCommandsWithIdentifier' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


## Descriptive Table Aliases

By default EF generates single character table aliases in SQL (eg `c` for Companies, `e` for Employees). `UseDescriptiveTableAliases` replaces these with the full table name, making recorded and verified SQL easier to read.


### Enable

Call `UseDescriptiveTableAliases()` on `DbContextOptionsBuilder`.

```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseSqlServer(connection);
builder.UseDescriptiveTableAliases();
```


### Result

With descriptive aliases enabled, the generated SQL:

```sql
select   companies.Id,
         companies.Name,
         employees.Id,
         employees.Age,
         employees.CompanyId,
         employees.Name
from     Companies as companies
         left outer join
         Employees as employees
         on companies.Id = employees.CompanyId
order by companies.Name,
         companies.Id
```

Instead of the default:

```sql
select   c.Id,
         c.Name,
         e.Id,
         e.Age,
         e.CompanyId,
         e.Name
from     Companies as c
         left outer join
         Employees as e
         on c.Id = e.CompanyId
order by c.Name,
         c.Id
```


## Descriptive Parameter Names

By default EF generates generic parameter names in SQL (eg `@p0`, `@p1`). `UseDescriptiveParameterNames` replaces these with the column name, making recorded and verified SQL easier to read. When the same column name appears across multiple tables in a batch, subsequent occurrences are prefixed with the entity type name (eg `@Id` for the first table, `@EmployeeId` for the second).


### Enable

Call `UseDescriptiveParameterNames()` on `DbContextOptionsBuilder`.

```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseSqlServer(connection);
builder.UseDescriptiveParameterNames();
```


### Result

With descriptive parameter names enabled, an insert:

<!-- snippet: CoreTests.DescriptiveParameterNames.verified.txt -->
<a id='snippet-CoreTests.DescriptiveParameterNames.verified.txt'></a>
```txt
{
  ef: {
    Type: ReaderExecutedAsync,
    HasTransaction: false,
    Parameters: {
      @Id (Int32): 0,
      @Name (String): Title
    },
    Text:
set implicit_transactions off;

set nocount on;

insert  into Companies (Id, Name)
values                 (@Id, @Name)
  }
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.DescriptiveParameterNames.verified.txt#L1-L17' title='Snippet source file'>snippet source</a> | <a href='#snippet-CoreTests.DescriptiveParameterNames.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Instead of the default:

```txt
Parameters: {
  @p0 (Int32): 0,
  @p1 (String): Title
},
Text:
insert  into Companies (Id, Name)
values                (@p0, @p1)
```


### Duplicate column names

When multiple tables in the same batch have columns with the same name, subsequent occurrences are prefixed with the entity type name:

<!-- snippet: CoreTests.DescriptiveParameterNamesDuplicate.verified.txt -->
<a id='snippet-CoreTests.DescriptiveParameterNamesDuplicate.verified.txt'></a>
```txt
{
  ef: {
    Type: ReaderExecutedAsync,
    HasTransaction: true,
    Parameters: {
      @Age (Int32): 25,
      @CompanyId (Int32): 100,
      @EmployeeId (Int32): 200,
      @EmployeeName (String): EmployeeName,
      @Id (Int32): 100,
      @Name (String): CompanyName
    },
    Text:
set nocount on;

insert  into Companies (Id, Name)
values                 (@Id, @Name);

insert  into Employees (Id, Age, CompanyId, Name)
values                 (@EmployeeId, @Age, @CompanyId, @EmployeeName)
  }
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.DescriptiveParameterNamesDuplicate.verified.txt#L1-L22' title='Snippet source file'>snippet source</a> | <a href='#snippet-CoreTests.DescriptiveParameterNamesDuplicate.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

If the entity-prefixed name itself collides with an existing column name (eg `Company` + `Id` = `CompanyId` which is already a column on `Employee`), a counter suffix is used as a fallback.


## Missing OrderBy

To detect and correct missing `OrderBy` clauses in EF queries, use [EntityFramework.OrderBy](https://github.com/SimonCropp/EntityFramework.OrderBy).



## Query complexity

To detect and limit overly large or expensive EF queries, for example unbounded results, huge `Contains` lists, or deeply nested includes, use [EfQueryComplexity](https://github.com/SimonCropp/EfQueryComplexity).

## Anti-patterns

Queries that contain an anti-pattern throw when they are compiled. This works with any provider, and also applies to `ToQueryString()`, so verifying a [Queryable](#queryable) also throws.

The checks are opt in. `ThrowOnAntiPatterns()` switches on the [standard set](#selecting-checks):

<!-- snippet: ThrowOnAntiPatterns -->
<a id='snippet-ThrowOnAntiPatterns'></a>
```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseSqlServer(connectionString);
builder.ThrowOnAntiPatterns();
var data = new SampleDbContext(builder.Options);
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L7-L14' title='Snippet source file'>snippet source</a> | <a href='#snippet-ThrowOnAntiPatterns' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

A context that uses `UseInternalServiceProvider` is not checked, since EF does not apply extension services to that provider.

These checks find queries that are written wrong, whatever data they run against. To limit how large or expensive a query can be, for example the number of values in a `Contains` list, the number of rows, or the number of includes, use [EfQueryComplexity](https://github.com/SimonCropp/EfQueryComplexity).


### Selecting checks

Each check has its own flag on `AntiPatternOptions`, and is off until selected.

`ThrowOnAntiPatterns()`, with no arguments, switches on the standard set: the checks that find a query, or a model, that is written wrong whatever data it runs against.

| Flag | Check |
| --- | --- |
| `ThrowOnIgnoredEntityOperators` | [Ignored Include and tracking options](#ignored-include-and-tracking-options) |
| `ThrowOnIgnoredQuerySplitting` | [Ignored query splitting](#ignored-query-splitting) |
| `ThrowOnDiscardedOrderBy` | [Discarded OrderBy](#discarded-orderby) |
| `ThrowOnConstantOrdering` | [Ordering by a constant](#ordering-by-a-constant) |
| `ThrowOnCountComparison` | [Count compared to zero](#count-compared-to-zero) |
| `ThrowOnRedundantDistinct` | [Redundant Distinct](#redundant-distinct) |
| `ThrowOnGroupByOnlyKey` | [GroupBy that only uses the Key](#groupby-that-only-uses-the-key) |
| `ThrowOnUnorderedFirst` | [Unordered First in a subquery](#unordered-first-in-a-subquery) |
| `ThrowOnRedundantInclude` | [Redundant Include](#redundant-include) |
| `ThrowOnRedundantNullCheck` | [Redundant null check](#redundant-null-check), on a navigation or a nullable scalar |
| `ThrowOnRequiredNullCheck` | [Redundant null check](#redundant-null-check), of a required property or navigation |
| `ThrowOnEfWarnings` | [EF warnings](#ef-warnings) |

The checks outside the standard set are `ThrowOnIgnoredQueryFilters`, `ThrowOnCollectionFilterOutsideInclude`, `ThrowOnColumnCaseConversion`, and the [runtime checks](#runtime-checks).

To run a single check, or a subset, pass a configure action. Only the checks it selects are switched on:

<!-- snippet: ThrowOnAntiPatternsSubset -->
<a id='snippet-ThrowOnAntiPatternsSubset'></a>
```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseInMemoryDatabase(nameof(Subset));
builder.ThrowOnAntiPatterns(
    _ =>
    {
        _.ThrowOnDiscardedOrderBy = true;
        _.ThrowOnCountComparison = true;
    });
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L649-L660' title='Snippet source file'>snippet source</a> | <a href='#snippet-ThrowOnAntiPatternsSubset' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

To add to the standard set, call `EnableStandard()` in the configure action:

<!-- snippet: ThrowOnAntiPatternsStandardAndMore -->
<a id='snippet-ThrowOnAntiPatternsStandardAndMore'></a>
```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseInMemoryDatabase(nameof(StandardAndMore));
builder.ThrowOnAntiPatterns(
    _ =>
    {
        _.EnableStandard();
        _.ThrowOnColumnCaseConversion = true;
    });
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L690-L701' title='Snippet source file'>snippet source</a> | <a href='#snippet-ThrowOnAntiPatternsStandardAndMore' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The options are applied on top of those from an earlier call, so several calls add up.


### With EnableRecording

`EnableRecording()` does not apply the checks. To also apply `ThrowOnAntiPatterns()`, with the standard set, for a single context:

<!-- snippet: EnableRecordingThrowOnAntiPatterns -->
<a id='snippet-EnableRecordingThrowOnAntiPatterns'></a>
```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseInMemoryDatabase(nameof(EnabledByEnableRecording));
builder.EnableRecording(throwOnAntiPatterns: true);
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L612-L618' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnableRecordingThrowOnAntiPatterns' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

For all contexts that use `EnableRecording()`, at assembly load time and before any context is built:

<!-- snippet: ThrowOnAntiPatternsByDefault -->
<a id='snippet-ThrowOnAntiPatternsByDefault'></a>
```cs
VerifyEntityFramework.ThrowOnAntiPatternsByDefault = true;
```
<sup><a href='/src/Verify.EntityFramework.StaticSettingsTests/StaticSettingsTests.cs#L23-L27' title='Snippet source file'>snippet source</a> | <a href='#snippet-ThrowOnAntiPatternsByDefault' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Ignored Include and tracking options

EF only applies `Include` and `ThenInclude` to the entities returned by a query, and only tracks those entities. When a query ends in a projection, or a scalar like `Count` or `Any`, that returns no entity, EF silently ignores `Include`, `ThenInclude`, `AsNoTracking`, `AsNoTrackingWithIdentityResolution`, and `AsTracking`. A projection already loads the related data it references, so the ignored operator only misleads the reader.

<!-- snippet: IgnoredInclude -->
<a id='snippet-IgnoredInclude'></a>
```cs
await ThrowsTask(() =>
        data.Companies
            .Include(_ => _.Employees)
            .Select(_ => new
            {
                _.Name,
                EmployeeCount = _.Employees.Count
            })
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L25-L38' title='Snippet source file'>snippet source</a> | <a href='#snippet-IgnoredInclude' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.IncludeThenProjection.verified.txt -->
<a id='snippet-AntiPatternTests.IncludeThenProjection.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
Include(_ => _.Employees) is ignored, since it is followed by Select, which returns no entity.
EF only applies Include to entities returned by the query, and a projection already loads the related data it references.
Remove it.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.IncludeThenProjection.verified.txt#L1-L7' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.IncludeThenProjection.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The operators are kept when an entity is returned, including inside a projection, for example `Select(_ => new { Company = _, _.Name })`. A new instance of an entity type, created by a projection like `Select(_ => new Company { Name = _.Name })`, is not an entity that Entity Framework tracks or includes into, so the operators before it are ignored too.

Entity Framework never tracks a keyless entity type, so `AsNoTracking()` or `AsTracking()` on a query that only returns one is ignored as well. A query with an `Include` is not checked, since the included entities can be tracked.


### Ignored query splitting

`AsSplitQuery()` and `AsSingleQuery()` only change how collections are loaded, by a collection `Include` or a collection in a projection. On a query that loads no collection they do nothing. A single collection is enough for `AsSplitQuery()` to have an effect, since it then avoids repeating the parent columns for each child row.

An entity the query returns brings collections with it, that EF loads without an `Include`, and those count: the collections it owns, other than ones mapped to JSON, and those configured with `AutoInclude`, unless the query uses `IgnoreAutoIncludes()`.

<!-- snippet: IgnoredSplitQuery -->
<a id='snippet-IgnoredSplitQuery'></a>
```cs
await Throws(() =>
        data.Employees
            .Include(_ => _.Company)
            .AsSplitQuery()
            .ToQueryString())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L746-L755' title='Snippet source file'>snippet source</a> | <a href='#snippet-IgnoredSplitQuery' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.SplitQueryWithoutCollection.verified.txt -->
<a id='snippet-AntiPatternTests.SplitQueryWithoutCollection.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
AsSplitQuery() is ignored, since the query loads no collection.
Query splitting only changes how collection Includes and collections in a projection are loaded.
Remove it.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.SplitQueryWithoutCollection.verified.txt#L1-L7' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.SplitQueryWithoutCollection.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Discarded OrderBy

An `OrderBy` replaces any earlier ordering, so the earlier ordering is discarded. `ThenBy` was usually intended. An ordering followed by a row limiting operator, like `Take` or `Skip`, is kept. Queries inside lambdas, for example in a projection, are also checked.

<!-- snippet: DiscardedOrderBy -->
<a id='snippet-DiscardedOrderBy'></a>
```cs
await ThrowsTask(() =>
        data.Companies
            .OrderBy(_ => _.Name)
            .OrderBy(_ => _.Id)
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L435-L444' title='Snippet source file'>snippet source</a> | <a href='#snippet-DiscardedOrderBy' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.OrderByThenOrderBy.verified.txt -->
<a id='snippet-AntiPatternTests.OrderByThenOrderBy.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
OrderBy(_ => _.Name) is discarded, since it is followed by OrderBy(_ => _.Id).
Use ThenBy(_ => _.Id) to add a secondary ordering, or remove the first ordering.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.OrderByThenOrderBy.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.OrderByThenOrderBy.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


An operator whose result does not depend on order, like `Count`, `Any`, `All`, `Contains`, `Sum`, `Average`, `Min`, `Max`, `Single`, or `SingleOrDefault`, also discards an ordering before it. `Single` returns the only element, or throws, whatever the order, but the database still sorts the rows:

<!-- snippet: OrderByThenCount -->
<a id='snippet-OrderByThenCount'></a>
```cs
await ThrowsTask(() =>
        data.Companies
            .OrderBy(_ => _.Name)
            .CountAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1006-L1014' title='Snippet source file'>snippet source</a> | <a href='#snippet-OrderByThenCount' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

So does `GroupBy`. Unlike LINQ to objects, Entity Framework drops an ordering before a `GroupBy`, so it orders neither the groups nor the elements in them, and `First()` of a group picks by primary key, not by that ordering:

<!-- snippet: OrderByThenGroupBy -->
<a id='snippet-OrderByThenGroupBy'></a>
```cs
await ThrowsTask(() =>
        data.Employees
            .OrderBy(_ => _.Age)
            .GroupBy(_ => _.CompanyId)
            .Select(_ => _.First())
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1086-L1096' title='Snippet source file'>snippet source</a> | <a href='#snippet-OrderByThenGroupBy' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.OrderByThenGroupBy.verified.txt -->
<a id='snippet-AntiPatternTests.OrderByThenGroupBy.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
OrderBy(_ => _.Age) is discarded, since it is followed by GroupBy. EF drops an ordering before a GroupBy, so it orders neither the groups nor the elements in them, and First picks by primary key, not by this ordering.
Order the elements of each group instead, for example Select(_ => _.OrderBy(...).First()), or order after the GroupBy.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.OrderByThenGroupBy.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.OrderByThenGroupBy.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Order the elements of each group instead, for example `Select(_ => _.OrderBy(_ => _.Age).First())`.

So do `ExecuteDelete` and `ExecuteUpdate`, which change the same rows whatever the order. Entity Framework drops the ordering, but still wraps the rows in a subquery:

<!-- snippet: OrderByThenExecuteDelete -->
<a id='snippet-OrderByThenExecuteDelete'></a>
```cs
await ThrowsTask(() =>
        data.Employees
            .Where(_ => _.Age > 30)
            .OrderBy(_ => _.Name)
            .ExecuteDeleteAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1140-L1149' title='Snippet source file'>snippet source</a> | <a href='#snippet-OrderByThenExecuteDelete' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.OrderByThenExecuteDelete.verified.txt -->
<a id='snippet-AntiPatternTests.OrderByThenExecuteDelete.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
OrderBy(_ => _.Name) is discarded, since it is followed by ExecuteDelete, which changes the same rows whatever the order. EF drops the ordering, but still wraps the rows in a subquery.
Remove the ordering.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.OrderByThenExecuteDelete.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.OrderByThenExecuteDelete.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

An ordering followed by `Take`, for example to delete the oldest rows, is kept.


### Ordering by a constant

An ordering by a value that is the same for every row, like `OrderBy(_ => 1)` or a captured variable, is translated to `ORDER BY (SELECT 1)`, so it does not order the rows. It also stops Entity Framework logging `RowLimitingOperationWithoutOrderByWarning` for a `Take` or `Skip` after it, which makes it a tempting way to silence that warning:

<!-- snippet: OrderByConstant -->
<a id='snippet-OrderByConstant'></a>
```cs
await ThrowsTask(() =>
        data.Companies
            .OrderBy(_ => 1)
            .Take(10)
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L514-L523' title='Snippet source file'>snippet source</a> | <a href='#snippet-OrderByConstant' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.OrderByConstant.verified.txt -->
<a id='snippet-AntiPatternTests.OrderByConstant.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
OrderBy(_ => 1) orders by a value that is the same for every row, so it does not order the rows.
Order by a member of the row, for example its key, or remove the ordering.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.OrderByConstant.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.OrderByConstant.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Count compared to zero

`_.Employees.Count() > 0` counts every matching row, when only whether one exists is needed. `_.Employees.Any()` stops at the first, and EF translates it to `EXISTS`. Comparisons with `0` or `1` that only test existence are detected, in either order, for `Count()`, `LongCount()`, and the `Count` property of a collection:

<!-- snippet: CountGreaterThanZero -->
<a id='snippet-CountGreaterThanZero'></a>
```cs
await ThrowsTask(() =>
        data.Companies
            .Where(_ => _.Employees.Count() > 0)
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1192-L1200' title='Snippet source file'>snippet source</a> | <a href='#snippet-CountGreaterThanZero' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.CountGreaterThanZero.verified.txt -->
<a id='snippet-AntiPatternTests.CountGreaterThanZero.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
`_.Employees.Count() > 0` counts every row, when only whether one exists is needed.
Use `_.Employees.Any()`, which stops at the first.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.CountGreaterThanZero.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.CountGreaterThanZero.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Only comparisons inside a query are detected. `query.Count() > 0` compares in C#, after the query has run.


### Redundant Distinct

`Distinct()` is redundant when each row comes from a single entity and includes its primary key, since the key already makes each row unique. That covers a projection that selects every key property, the entity itself, or the key alone:

<!-- snippet: DistinctOnKey -->
<a id='snippet-DistinctOnKey'></a>
```cs
await ThrowsTask(() =>
        data.Companies
            .Where(_ => _.Name != "")
            .Select(_ => new
            {
                _.Id,
                _.Name
            })
            .Distinct()
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1240-L1254' title='Snippet source file'>snippet source</a> | <a href='#snippet-DistinctOnKey' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.DistinctOnKey.verified.txt -->
<a id='snippet-AntiPatternTests.DistinctOnKey.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
Distinct() is redundant, since each row includes the key of Company (Id), so the rows are already unique.
Remove it.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.DistinctOnKey.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.DistinctOnKey.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Only sources that return each entity once are detected: an entity set, or a collection navigation, followed by operators like `Where`, `OrderBy`, `Take`, and `Include`. A `Join`, `SelectMany`, `GroupBy`, raw SQL, or temporal query can return an entity more than once, so its `Distinct()` is kept. So is `Distinct()` with a comparer.


### GroupBy that only uses the Key

A `GroupBy` whose groups are only used for their `Key` returns the distinct keys, which `Select(...).Distinct()` states directly. That covers a `Select` that only reads `Key` or its members, and the `GroupBy` overload with a result selector that ignores the elements:

<!-- snippet: GroupByOnlyKey -->
<a id='snippet-GroupByOnlyKey'></a>
```cs
await ThrowsTask(() =>
        data.Employees
            .GroupBy(_ => _.CompanyId)
            .Select(_ => _.Key)
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1336-L1345' title='Snippet source file'>snippet source</a> | <a href='#snippet-GroupByOnlyKey' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.GroupByOnlyKey.verified.txt -->
<a id='snippet-AntiPatternTests.GroupByOnlyKey.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
GroupBy(_ => _.CompanyId) only returns the distinct keys, since the groups are only used for their Key.
Use Select(_ => _.CompanyId).Distinct(), which states that directly.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.GroupByOnlyKey.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.GroupByOnlyKey.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

A selector that uses the groups, for example `_.Count()`, is not detected.


### Unordered First in a subquery

`First()` or `FirstOrDefault()` on a collection navigation, in a projection or a predicate, is translated to a subquery that takes the first row without an `ORDER BY`, so it returns an arbitrary element. Entity Framework logs `FirstWithoutOrderByAndFilterWarning` for this at the root of a query, but not for a navigation, since it counts the join to the parent as a filter ([dotnet/efcore#39129](https://github.com/dotnet/efcore/issues/39129)):

<!-- snippet: UnorderedFirst -->
<a id='snippet-UnorderedFirst'></a>
```cs
await ThrowsTask(() =>
        data.Companies
            .OrderBy(_ => _.Id)
            .Select(_ => new
            {
                _.Name,
                FirstEmployee = _.Employees.FirstOrDefault()!.Name
            })
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1399-L1412' title='Snippet source file'>snippet source</a> | <a href='#snippet-UnorderedFirst' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.UnorderedFirstInProjection.verified.txt -->
<a id='snippet-AntiPatternTests.UnorderedFirstInProjection.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
`_.Employees.FirstOrDefault()` returns an arbitrary element of Employees, since EF translates it to a subquery that takes the first row without an ORDER BY.
Add an OrderBy before FirstOrDefault.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.UnorderedFirstInProjection.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.UnorderedFirstInProjection.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

A `First` after an ordering or a `Where`, or with a predicate, for example `_.Employees.FirstOrDefault(_ => _.Age > 30)`, is not detected.


### Redundant Include

An `Include` does nothing when it ends in an owned navigation, since Entity Framework always loads an owned type with its owner:

<!-- snippet: IncludeOwnedNavigation -->
<a id='snippet-IncludeOwnedNavigation'></a>
```cs
await Throws(() =>
        data.Shops
            .Include(_ => _.Address)
            .ToQueryString())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1782-L1790' title='Snippet source file'>snippet source</a> | <a href='#snippet-IncludeOwnedNavigation' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.IncludeOwnedNavigation.verified.txt -->
<a id='snippet-AntiPatternTests.IncludeOwnedNavigation.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
Include(_ => _.Address) is ignored, since Address is owned, and EF always loads an owned type with its owner.
Remove it.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.IncludeOwnedNavigation.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.IncludeOwnedNavigation.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The same applies to a navigation configured with `AutoInclude()`, unless the query uses `IgnoreAutoIncludes()`. An owned navigation followed by `ThenInclude` is kept, since it leads to another navigation.

An `Include` whose path is the same as, or the start of, another `Include` path is redundant too, since Entity Framework merges them. A path is an `Include` and the `ThenInclude`s after it:

<!-- snippet: DuplicateInclude -->
<a id='snippet-DuplicateInclude'></a>
```cs
await ThrowsTask(() =>
        data.Employees
            .Include(_ => _.Company)
            .Include(_ => _.Company.Employees)
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1809-L1818' title='Snippet source file'>snippet source</a> | <a href='#snippet-DuplicateInclude' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.DuplicateInclude.verified.txt -->
<a id='snippet-AntiPatternTests.DuplicateInclude.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
Include(_ => _.Company) is redundant, since Include(_ => _.Company.Employees) also includes Company.
Remove it.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.DuplicateInclude.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.DuplicateInclude.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

So repeating `Include(_ => _.Company)` to `ThenInclude` two different navigations under it is kept. A filtered `Include` is kept, since removing it would remove its filter, and a string `Include` is not checked.


### Ignored IgnoreQueryFilters

`IgnoreQueryFilters()` does nothing when no entity type in the query has a query filter. That covers the entity types the query reads, including navigations in a projection, `AutoInclude` navigations, and the join types of many-to-many navigations. With filter keys, for example `IgnoreQueryFilters(["SoftDelete"])`, it does nothing when none of them has a filter with one of those keys.

This check is not in the standard set, since code that is shared between entity types, for example a generic helper, can not know whether the entity type it is given has a query filter:

<!-- snippet: ThrowOnIgnoredQueryFilters -->
<a id='snippet-ThrowOnIgnoredQueryFilters'></a>
```cs
var builder = new DbContextOptionsBuilder<ShopContext>();
builder.UseSqlServer(connectionString);
builder.ThrowOnAntiPatterns(_ => _.ThrowOnIgnoredQueryFilters = true);
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L2018-L2024' title='Snippet source file'>snippet source</a> | <a href='#snippet-ThrowOnIgnoredQueryFilters' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

<!-- snippet: IgnoreQueryFiltersWithoutFilter -->
<a id='snippet-IgnoreQueryFiltersWithoutFilter'></a>
```cs
await Throws(() =>
        data.Shops
            .IgnoreQueryFilters()
            .ToQueryString())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1869-L1877' title='Snippet source file'>snippet source</a> | <a href='#snippet-IgnoreQueryFiltersWithoutFilter' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.IgnoreQueryFiltersWithoutFilter.verified.txt -->
<a id='snippet-AntiPatternTests.IgnoreQueryFiltersWithoutFilter.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
IgnoreQueryFilters() is ignored, since no entity type in the query has a query filter.
Remove it.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.IgnoreQueryFiltersWithoutFilter.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.IgnoreQueryFiltersWithoutFilter.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

A query with a string `Include` is not checked.


### Collection filter outside the Include

In `Include(_ => _.Employees).Where(_ => _.Employees.Any(...))` the `Where` filters the companies, but the `Include` still loads every employee of each company returned. That is often meant as a filtered `Include`, like `Include(_ => _.Employees.Where(...))`. Filtering the parents by their children is also a correct query, so this check is not in the standard set:

<!-- snippet: ThrowOnCollectionFilterOutsideInclude -->
<a id='snippet-ThrowOnCollectionFilterOutsideInclude'></a>
```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseInMemoryDatabase(databaseName);
builder.ThrowOnAntiPatterns(_ => _.ThrowOnCollectionFilterOutsideInclude = true);
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L2158-L2164' title='Snippet source file'>snippet source</a> | <a href='#snippet-ThrowOnCollectionFilterOutsideInclude' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

<!-- snippet: CollectionFilterOutsideInclude -->
<a id='snippet-CollectionFilterOutsideInclude'></a>
```cs
await ThrowsTask(() =>
        data.Companies
            .Include(_ => _.Employees)
            .Where(_ => _.Employees.Any(_ => _.Age > 30))
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1737-L1746' title='Snippet source file'>snippet source</a> | <a href='#snippet-CollectionFilterOutsideInclude' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.CollectionFilterOutsideInclude.verified.txt -->
<a id='snippet-AntiPatternTests.CollectionFilterOutsideInclude.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
Where(_ => _.Employees.Any(_ => (_.Age > 30))) filters by Employees, but Include(_ => _.Employees) still loads all Employees of the rows returned.
To load only the matching Employees, filter inside the Include, for example Include(_ => _.Employees.Where(...)).
If filtering the rows by Employees is intended, allow it with ThrowOnCollectionFilterOutsideInclude = false.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.CollectionFilterOutsideInclude.verified.txt#L1-L7' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.CollectionFilterOutsideInclude.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

A filtered `Include`, and a `Where` that does not read the included collection, are not detected.


### Case conversion of a column

`ToLower()`, `ToUpper()`, `ToLowerInvariant()`, or `ToUpperInvariant()` on a column, in a filter, ordering, join, or predicate like `Any` or `First`, wraps the column in a function, so the database can not use an index on it. With SQL Server's default collation comparisons are case insensitive, so the conversion is redundant too.

This check is not in the standard set, since whether the conversion is needed depends on the column's collation, and many databases are case sensitive by default:

<!-- snippet: ThrowOnColumnCaseConversion -->
<a id='snippet-ThrowOnColumnCaseConversion'></a>
```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseInMemoryDatabase(databaseName);
builder.ThrowOnAntiPatterns(_ => _.ThrowOnColumnCaseConversion = true);
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1574-L1580' title='Snippet source file'>snippet source</a> | <a href='#snippet-ThrowOnColumnCaseConversion' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

<!-- snippet: ToLowerInWhere -->
<a id='snippet-ToLowerInWhere'></a>
```cs
await ThrowsTask(() =>
        data.Companies
            .Where(_ => _.Name.ToLower() == "company1")
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1514-L1522' title='Snippet source file'>snippet source</a> | <a href='#snippet-ToLowerInWhere' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.ToLowerInWhere.verified.txt -->
<a id='snippet-AntiPatternTests.ToLowerInWhere.verified.txt'></a>
```txt
{
  Type: Exception,
  Message: `_.Name.ToLower()` in Where converts the column, so the database can not use an index on it. SQL Server compares case insensitively with its default collation, so compare the column directly. For a case sensitive column, use EF.Functions.Collate with a case insensitive collation.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.ToLowerInWhere.verified.txt#L1-L4' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.ToLowerInWhere.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

A conversion of a variable is not detected, since EF sends it as a parameter, and neither is one in a projection, since it only changes the output. For a column with a case sensitive collation, use `EF.Functions.Collate` with a case insensitive collation.


### Redundant null check

EF evaluates a member of a null navigation as null, and null compared to a non null constant is false. So in `_.Owner != null && _.Owner.Name == "owner"` the null check is redundant, and `_.Owner!.Name == "owner"` returns the same rows with simpler SQL.

The same applies to nullable scalars, like an `int?` or a `string`, including checks using `HasValue`:

<!-- snippet: RedundantNullCheckNullableScalar -->
<a id='snippet-RedundantNullCheckNullableScalar'></a>
```cs
await ThrowsTask(() =>
        data.Cars
            .Where(_ => _.OwnerId != null && _.OwnerId > 0)
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/NullableNavigationTests.cs#L96-L104' title='Snippet source file'>snippet source</a> | <a href='#snippet-RedundantNullCheckNullableScalar' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

<!-- snippet: RedundantNullCheck -->
<a id='snippet-RedundantNullCheck'></a>
```cs
await ThrowsTask(() =>
        data.Cars
            .Where(_ => _.Owner != null && _.Owner.Name == "owner")
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/NullableNavigationTests.cs#L44-L52' title='Snippet source file'>snippet source</a> | <a href='#snippet-RedundantNullCheck' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: NullableNavigationTests.RedundantNullCheck.verified.txt -->
<a id='snippet-NullableNavigationTests.RedundantNullCheck.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
The null check `_.Owner != null` is redundant, since `_.Owner.Name == "owner"` is false when _.Owner is null.
Remove the null check.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/NullableNavigationTests.RedundantNullCheck.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-NullableNavigationTests.RedundantNullCheck.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Only comparisons with a non null constant using `==`, `>`, `>=`, `<`, or `<=` are detected. With `!=`, or a value that can be null, a null navigation can match, so the null check changes the result and is kept.

For the same reason, a conditional that returns null when the navigation is null is redundant. `_.Owner == null ? null : _.Owner.Name` is `_.Owner!.Name`, in any part of the query, for example an ordering:

<!-- snippet: RedundantConditionalNullCheck -->
<a id='snippet-RedundantConditionalNullCheck'></a>
```cs
await ThrowsTask(() =>
        data.Cars
            .OrderBy(_ => _.Owner == null)
            .ThenBy(_ => _.Owner == null ? null : _.Owner.Name)
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/NullableNavigationTests.cs#L148-L157' title='Snippet source file'>snippet source</a> | <a href='#snippet-RedundantConditionalNullCheck' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: NullableNavigationTests.RedundantConditionalNullCheck.verified.txt -->
<a id='snippet-NullableNavigationTests.RedundantConditionalNullCheck.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
The null check `_.Owner == null` is redundant, since `_.Owner.Name` is null when _.Owner is null.
Use `_.Owner.Name` without the condition.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/NullableNavigationTests.RedundantConditionalNullCheck.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-NullableNavigationTests.RedundantConditionalNullCheck.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

A value type member is detected too: `_.Owner == null ? (int?)null : _.Owner.Id` is `(int?)_.Owner!.Id`. So is a collection: for `_.Owner == null ? null : _.Owner.Cars` EF returns an empty collection, not null, when the owner is null, with or without the check. The conditional is kept when the other branch is not null, for example `_.Owner == null ? "none" : _.Owner.Name`.

A required property, or a required navigation to a principal, is never null, so a null check of one is always true, or with `==` always false. Entity Framework removes a check of a property, or translates it to `0 = 1`, but still joins the table of a navigation for its check:

<!-- snippet: RequiredNullCheck -->
<a id='snippet-RequiredNullCheck'></a>
```cs
await ThrowsTask(() =>
        data.Employees
            .Where(_ => _.Name != null && _.Name.StartsWith("Employee"))
            .ToListAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L1947-L1955' title='Snippet source file'>snippet source</a> | <a href='#snippet-RequiredNullCheck' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: AntiPatternTests.RequiredNullCheck.verified.txt -->
<a id='snippet-AntiPatternTests.RequiredNullCheck.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
`_.Name != null` is always true, since Name is a required property. EF removes the check.
Remove the null check.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.RequiredNullCheck.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternTests.RequiredNullCheck.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Only a member of the lambda parameter itself is detected, for example `_.Name`, when the parameter is an element of an entity set or a collection navigation. After a left join, for example `DefaultIfEmpty()`, the entity itself can be null, so the check is kept.


### EF warnings

EF detects some anti-patterns itself, but only logs them. `ThrowOnEfWarnings`, which is in the standard set, configures these to throw:

 * `RelationalEventId.MultipleCollectionIncludeWarning`: more than one collection `Include` in a single query, which multiplies the rows returned. Use `AsSplitQuery()`, or configure a query splitting behavior.
 * `CoreEventId.RowLimitingOperationWithoutOrderByWarning`: `Take` or `Skip` without `OrderBy`, which returns unpredictable rows.
 * `CoreEventId.FirstWithoutOrderByAndFilterWarning`: `First` without `OrderBy` or a filter.
 * `CoreEventId.DistinctAfterOrderByWithoutRowLimitingOperatorWarning`: `Distinct` after `OrderBy`, which erases the ordering.
 * `CoreEventId.PossibleUnintendedReferenceComparisonWarning`: entities compared by reference.
 * `CoreEventId.PossibleUnintendedCollectionNavigationNullComparisonWarning`: a collection navigation compared to null.
 * `RelationalEventId.QueryPossibleUnintendedUseOfEqualsWarning`: `Equals` between values of different types.
 * `RelationalEventId.BoolWithDefaultWarning`: a `bool` property with a database-generated default and no sentinel value, for example `HasDefaultValueSql("1")`. EF treats `false` as unset, so it can never insert `false`.
 * `RelationalEventId.ModelValidationKeyDefaultValueWarning`: a key property with a database default, which EF treats as unset when it has the CLR default value.
 * `RelationalEventId.OptionalDependentWithoutIdentifyingPropertyWarning`: an optional dependent, sharing a table, with no required property, so EF can not tell an instance with all null values from a missing one.
 * `CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning`: a required navigation to an entity with a query filter. When the filter excludes that entity, the entities that require it disappear from queries too.
 * `SqlServerEventId.DecimalTypeDefaultWarning`: a `decimal` property with no precision or column type, whose values SQL Server silently truncates to the default precision.
 * `RelationalEventId.OptionalDependentWithAllNullPropertiesWarning`: logged by `SaveChanges` when it saves an optional dependent, sharing a table, whose properties are all null, so it can not be read back.

`CoreEventId.NavigationBaseIncludeIgnored`, an `Include` of a navigation that fix-up already populates, is also configured to throw. Entity Framework already throws for it by default, so this only matters when it was configured otherwise before `ThrowOnAntiPatterns()`.

The model warnings are logged when the model is built, which happens once per context type. If a context type is first used without `ThrowOnAntiPatterns()`, later contexts reuse that model and are not checked.

Some of these are only logged by relational providers.

To allow one, call `ConfigureWarnings` after `ThrowOnAntiPatterns()`:

<!-- snippet: AllowAntiPatternWarning -->
<a id='snippet-AllowAntiPatternWarning'></a>
```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseSqlServer(connectionString);
builder.ThrowOnAntiPatterns();
builder.ConfigureWarnings(_ =>
    _.Ignore(CoreEventId.RowLimitingOperationWithoutOrderByWarning));
```
<sup><a href='/src/Verify.EntityFramework.Tests/AntiPatternTests.cs#L592-L600' title='Snippet source file'>snippet source</a> | <a href='#snippet-AllowAntiPatternWarning' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Test execution time checks

Some anti-patterns are only visible while a context runs. Each has its own flag on `AntiPatternOptions`, passed to `ThrowOnAntiPatterns`, and none is in the standard set. The options are applied on top of those from an earlier call, so this works before or after `EnableRecording()`:

<!-- snippet: ThrowOnAntiPatternsRuntime -->
<a id='snippet-ThrowOnAntiPatternsRuntime'></a>
```cs
var builder = new DbContextOptionsBuilder<SampleDbContext>();
builder.UseInMemoryDatabase(nameof(OptionsKeptByEnableRecording));
builder.EnableRecording();
builder.ThrowOnAntiPatterns(
    _ =>
    {
        _.ThrowOnSynchronousCalls = true;
        _.ThrowOnSingleRowSaves = true;
        _.SingleRowSavesThreshold = 5;
    });
```
<sup><a href='/src/Verify.EntityFramework.Tests/RuntimeAntiPatternTests.cs#L312-L325' title='Snippet source file'>snippet source</a> | <a href='#snippet-ThrowOnAntiPatternsRuntime' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

| Flag | Throws when | Threshold |
| --- | --- | --- |
| `ThrowOnLazyLoading` | A navigation is lazy loaded, or lazy loading does nothing since the entity is detached. Each lazy load is a query, so reading a navigation in a loop runs one query per item. Checked whether or not Verify is recording. | |
| `ThrowOnSynchronousCalls` | A query, `SaveChanges`, or raw SQL executes synchronously. Commands that EF runs itself, like migrations, are not checked. For InMemory only `SaveChanges` is checked. | |
| `ThrowOnRepeatedQueries` | One context executes the same query SQL more than the threshold, which usually means a query in a loop (N+1). Relational providers only. | `RepeatedQueryThreshold`, 2 |
| `ThrowOnRepeatedSaveChanges` | One context saves changes more times than the threshold. A `SaveChanges` with nothing to save is not counted. | `RepeatedSaveChangesThreshold`, 2 |
| `ThrowOnSingleRowSaves` | One context has more `SaveChanges` calls that each save a single entity than the threshold. | `SingleRowSavesThreshold`, 2 |
| `ThrowOnLoadThenModify` | A `SaveChanges` only deletes, or only makes the same change to, more entities of one type than the threshold. `ExecuteDelete` or `ExecuteUpdate` does that in one statement. | `LoadThenModifyThreshold`, 1 |
| `ThrowOnRedundantUpdate` | `SaveChanges` updates every column of an entity that a tracking query loaded, though some are unchanged, which is what `Update()`, or setting `State` to `Modified`, does to an entity the context already tracks. See [Redundant Update](#redundant-update). | |

The thresholds are low, since test data is usually small: an N+1 over three rows runs only three queries.

Verify reads every navigation when it serializes an entity, so with `ThrowOnLazyLoading` use [IgnoreNavigationProperties](#ignorenavigationproperties) when verifying entities that lazy load. Entity Framework itself throws, by default, for a lazy load after the context is disposed.


#### Only while recording

A test usually runs setup, then the code under test, then assertions, all with one context, and the code under test is often only part of a unit of work. So by default the checks other than `ThrowOnLazyLoading` only count, and throw, while Verify is recording, which is the code under test. They use the recording that `EnableRecording` set up, including its identifier, or otherwise the default recording:

<!-- snippet: AntiPatternsOnlyWhileRecording -->
<a id='snippet-AntiPatternsOnlyWhileRecording'></a>
```cs
// setup, which is not counted
for (var id = 1; id <= 3; id++)
{
    data.Add(NewCompany(id));
    await data.SaveChangesAsync();
}

Recording.Start();

// the code under test
await Assert.ThrowsExactlyAsync<Exception>(async () =>
{
    for (var id = 11; id <= 13; id++)
    {
        data.Add(NewCompany(id));
        await data.SaveChangesAsync();
    }
});

Recording.Stop();
```
<sup><a href='/src/Verify.EntityFramework.Tests/RuntimeAntiPatternTests.cs#L347-L370' title='Snippet source file'>snippet source</a> | <a href='#snippet-AntiPatternsOnlyWhileRecording' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

To check everything a context does, set `OnlyWhileRecording = false`.

For example, with `ThrowOnRepeatedQueries` and a `RepeatedQueryThreshold` of 2:

<!-- snippet: RepeatedQueries -->
<a id='snippet-RepeatedQueries'></a>
```cs
await ThrowsTask(async () =>
    {
        foreach (var id in new[] { 1, 4, 6 })
        {
            await data.Companies
                .Where(_ => _.Id == id)
                .ToListAsync();
        }
    })
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/RuntimeAntiPatternTests.cs#L130-L143' title='Snippet source file'>snippet source</a> | <a href='#snippet-RepeatedQueries' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: RuntimeAntiPatternTests.RepeatedQueries.verified.txt -->
<a id='snippet-RuntimeAntiPatternTests.RepeatedQueries.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
The same query executed 3 times in one context, which usually means a query in a loop (N+1).
Load the data in one query, for example with Include, a projection, or Contains.
Query:
SELECT [c].[Id], [c].[Name]
FROM [Companies] AS [c]
WHERE [c].[Id] = @id
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/RuntimeAntiPatternTests.RepeatedQueries.verified.txt#L1-L10' title='Snippet source file'>snippet source</a> | <a href='#snippet-RuntimeAntiPatternTests.RepeatedQueries.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

#### Redundant Update

Change tracking marks only the properties that changed as modified, so `SaveChanges` only writes those columns. `Update()`, or setting `State` to `Modified`, marks every property as modified, so on an entity the context already tracks it makes `SaveChanges` write every column. That can overwrite a concurrent change to another column, and makes a trigger see every column as updated. With `ThrowOnRedundantUpdate`:

<!-- snippet: RedundantUpdate -->
<a id='snippet-RedundantUpdate'></a>
```cs
var employee = await data.Employees.SingleAsync();
employee.Age = 41;
data.Update(employee);
await ThrowsTask(() => data.SaveChangesAsync())
    .IgnoreStackTrace();
```
<sup><a href='/src/Verify.EntityFramework.Tests/RuntimeAntiPatternTests.cs#L417-L425' title='Snippet source file'>snippet source</a> | <a href='#snippet-RedundantUpdate' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Throws:

<!-- snippet: RuntimeAntiPatternTests.RedundantUpdate.verified.txt -->
<a id='snippet-RuntimeAntiPatternTests.RedundantUpdate.verified.txt'></a>
```txt
{
  Type: Exception,
  Message:
SaveChanges updates every column of Employee, though only Age changed. Update(), or setting State to Modified, marks every property as modified, but the context already tracks this Employee, which a query loaded, and detects its changes.
Remove the Update() call, or the State change, so only the changed columns are written.
}
```
<sup><a href='/src/Verify.EntityFramework.Tests/RuntimeAntiPatternTests.RedundantUpdate.verified.txt#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-RuntimeAntiPatternTests.RedundantUpdate.verified.txt' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Only an entity that a tracking query loaded is checked, whether or not Verify was recording when it was loaded. A disconnected entity passed to `Update()`, for example one built from a request, or loaded with `AsNoTracking()`, needs every column written, so is not detected.


## ScrubInlineEfDateTimes

In some scenarios EntityFrmaeowrk does not parameterise DateTimes. For example when querying [temporal tables](https://learn.microsoft.com/en-us/sql/relational-databases/tables/temporal-tables).

`ScrubInlineEfDateTimes()` is a convenience method that calls `.ScrubInlineDateTimes("yyyy-MM-ddTHH:mm:ss.fffffffZ")`.


### Static usage

```
VerifyEntityFramework.ScrubInlineEfDateTimes();
```


### Instance usage

<!-- snippet: ScrubInlineEfDateTimesInstance -->
<a id='snippet-ScrubInlineEfDateTimesInstance'></a>
```cs
var settings = new VerifySettings();
settings.ScrubInlineEfDateTimes();
await Verify(target, settings);
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L76-L82' title='Snippet source file'>snippet source</a> | <a href='#snippet-ScrubInlineEfDateTimesInstance' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Fluent usage

<!-- snippet: ScrubInlineEfDateTimesFluent -->
<a id='snippet-ScrubInlineEfDateTimesFluent'></a>
```cs
await Verify(target)
    .ScrubInlineEfDateTimes();
```
<sup><a href='/src/Verify.EntityFramework.Tests/CoreTests.cs#L90-L95' title='Snippet source file'>snippet source</a> | <a href='#snippet-ScrubInlineEfDateTimesFluent' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


## DisableSqlFormatting

By default SQL captured against SQL Server is reformatted via [SqlFormatter](https://github.com/SimonCropp/SqlFormatter) before being written to the snapshot. This applies to both [Recording](#recording) output and [Queryable](#queryable) `.sql` files.

Reformatting can be disabled globally:

<!-- snippet: DisableSqlFormatting -->
<a id='snippet-DisableSqlFormatting'></a>
```cs
VerifyEntityFramework.DisableSqlFormatting = true;
```
<sup><a href='/src/Verify.EntityFramework.StaticSettingsTests/StaticSettingsTests.cs#L45-L49' title='Snippet source file'>snippet source</a> | <a href='#snippet-DisableSqlFormatting' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

When disabled, the SQL is written verbatim as produced by EntityFramework.


## Replaying recent migrations

Migrations are usually only ever tested against a database built by migrating an empty one. Deployed databases are not like that: a deployment applies state *after* migrating, such as enabling change tracking, rebuilding views, or re-granting permissions. That state can make DDL that is valid against an empty database fail against a real one. SQL Server, for example, refuses to drop a primary key while change tracking is enabled on the table.

`ReplayRecentMigrations` applies the most recent migrations one at a time, running a callback after each, so migrations meet the conditions a deployment gives them.

The database has to start with no migrations applied, so build it from an empty template.

<!-- snippet: MigrationReplayInstance -->
<a id='snippet-MigrationReplayInstance'></a>
```cs
// the template is left empty, so each test migrates forward from nothing
static SqlInstance<MyDbContext> sqlInstance = new(
    constructInstance: builder => new(builder.Options),
    buildTemplate: _ => Task.CompletedTask);
```
<sup><a href='/src/Verify.EntityFramework.Tests/MigrationReplay/MigrationReplaySnippets.cs#L5-L12' title='Snippet source file'>snippet source</a> | <a href='#snippet-MigrationReplayInstance' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

<!-- snippet: MigrationReplayUsage -->
<a id='snippet-MigrationReplayUsage'></a>
```cs
await using var database = await sqlInstance.Build();

await database.Context.ReplayRecentMigrations(
    count: 5,
    afterEachMigration: ApplyDeploymentState);
```
<sup><a href='/src/Verify.EntityFramework.Tests/MigrationReplay/MigrationReplaySnippets.cs#L16-L24' title='Snippet source file'>snippet source</a> | <a href='#snippet-MigrationReplayUsage' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The callback applies whatever the deployment applies after migrating.

<!-- snippet: MigrationReplayAfterEach -->
<a id='snippet-MigrationReplayAfterEach'></a>
```cs
// whatever the deployment does after migrating: enabling
// change tracking, rebuilding views, re-granting permissions
static Task ApplyDeploymentState(MyDbContext data) =>
    Task.CompletedTask;
```
<sup><a href='/src/Verify.EntityFramework.Tests/MigrationReplay/MigrationReplaySnippets.cs#L27-L34' title='Snippet source file'>snippet source</a> | <a href='#snippet-MigrationReplayAfterEach' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Everything before the window is applied in a single hop, since those migrations are not under test. From there each migration is applied on its own, with the callback in between.

The one at a time part is the point. Applying the window in a single hop and running the callback once at the end is not equivalent: a table created by a migration *inside* the window would never have the state applied to it before a later migration alters it, and that is exactly the case that tends to break.

Migrating a database that is already up to date would revert migrations by running their `Down`, so this throws rather than doing that.


## Icon

[Database](https://thenounproject.com/term/database/310841/) designed by [Creative Stall](https://thenounproject.com/creativestall/) from [The Noun Project](https://thenounproject.com).
