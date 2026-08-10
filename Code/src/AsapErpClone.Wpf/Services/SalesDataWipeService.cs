using AsapErpClone.Wpf.Models;

namespace AsapErpClone.Wpf.Services;

public sealed class SalesDataWipeService
{
    private static readonly string[] SalesModuleIds =
    [
        "sales-list",
        "sales-orders",
        "sales-returns"
    ];

    private static readonly string[] SalesLineStorageFiles =
    [
        "sales-lines.json",
        "sales-orders-lines.json",
        "sales-return-lines.json"
    ];

    private readonly JsonRecordStore _recordStore;
    private readonly ModuleSchemaCatalog _schemaCatalog;
    private readonly DataPersistenceOptions _options;

    public SalesDataWipeService(JsonRecordStore recordStore, ModuleSchemaCatalog schemaCatalog)
    {
        _recordStore = recordStore;
        _schemaCatalog = schemaCatalog;
        _options = DataPersistenceRuntime.Options;
    }

    public SalesDataWipeResult WipeSalesHistory()
    {
        if (!SqlPersistenceHelpers.CanUseSql(_options))
        {
            throw new InvalidOperationException("SQL Server is required to wipe sales data.");
        }

        var clearedModules = 0;
        foreach (var moduleId in SalesModuleIds)
        {
            var schema = _schemaCatalog.GetSchemaOrDefault(moduleId, moduleId);
            var table = _recordStore.Load(schema);
            if (table.Rows.Count == 0)
            {
                continue;
            }

            table.Rows.Clear();
            _recordStore.Save(schema, table);
            clearedModules++;
        }

        var clearedLineRows = ClearDocumentLineStorageFiles();
        ClearPosHeldSales();

        return new SalesDataWipeResult(clearedModules, clearedLineRows);
    }

    private int ClearDocumentLineStorageFiles()
    {
        using var connection = SqlPersistenceHelpers.CreateConnection(_options);
        connection.Open();
        SqlPersistenceHelpers.EnsureCustomTable(connection, "DocumentLines", @"
IF OBJECT_ID(N'[dbo].[DocumentLines]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DocumentLines](
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [StorageFile] NVARCHAR(200) NOT NULL,
        [DocumentNo] NVARCHAR(120) NOT NULL,
        [LineNo] INT NOT NULL,
        [PayloadJson] NVARCHAR(MAX) NOT NULL
    );
    CREATE INDEX IX_DocumentLines_Storage_Doc ON [dbo].[DocumentLines]([StorageFile], [DocumentNo], [LineNo]);
END");

        var total = 0;
        foreach (var storageFile in SalesLineStorageFiles)
        {
            using var deleteCommand = connection.CreateCommand();
            deleteCommand.CommandText = @"
DELETE FROM [dbo].[DocumentLines]
WHERE [StorageFile] = @storageFile";
            deleteCommand.Parameters.AddWithValue("@storageFile", storageFile);
            total += deleteCommand.ExecuteNonQuery();
            DataChangeBus.Publish($"document-lines:{storageFile}");
        }

        return total;
    }

    private void ClearPosHeldSales()
    {
        using var connection = SqlPersistenceHelpers.CreateConnection(_options);
        connection.Open();
        SqlPersistenceHelpers.EnsureCustomTable(connection, "PosHeldSales", @"
IF OBJECT_ID(N'[dbo].[PosHeldSales]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PosHeldSales](
        [HoldId] NVARCHAR(120) NOT NULL PRIMARY KEY,
        [HeldAt] DATETIME2 NOT NULL,
        [PayloadJson] NVARCHAR(MAX) NOT NULL
    );
END");

        using var deleteCommand = connection.CreateCommand();
        deleteCommand.CommandText = "DELETE FROM [dbo].[PosHeldSales]";
        deleteCommand.ExecuteNonQuery();
    }
}

public sealed record SalesDataWipeResult(int ClearedModules, int ClearedLineRows);
