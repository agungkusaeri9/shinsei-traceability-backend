using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Migrations;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Tests.ProductTests;

public class ProductPartPositionMigrationTests
{
    [Fact]
    public void Up_ValidatesDuplicatesAndActiveOwnershipBeforeDdlAndBackfillsBeforeAddingForeignKey()
    {
        var operations = new SupportProductPartPositionsInSmt().UpOperations.ToList();
        var firstDdl = operations.FindIndex(op => op is not SqlOperation);
        var preflight = operations.Take(firstDdl).Cast<SqlOperation>().Select(op => op.Sql).ToList();
        Assert.Contains(preflight, sql => sql.Contains("Cannot_migrate_duplicate_product_part_positions"));
        Assert.Contains(preflight, sql => sql.Contains("Cannot_migrate_active_smt_without_unique_position"));
        var inserts = preflight.Where(sql => sql.StartsWith("INSERT INTO product_part_position_guard")).ToList();
        Assert.Equal(4, inserts.Count);
        Assert.Equal(inserts[0], inserts[1]);
        Assert.Equal(inserts[2], inserts[3]);
        Assert.Contains("GROUP BY ProductId, PartId, JetNumber, LineId, MachineId", inserts[0]);
        Assert.DoesNotContain("Quantity", inserts[0]);
        Assert.Contains("newer.Id > h.Id", inserts[2]);
        Assert.Contains("newer.Id > s.Id", inserts[2]);
        var backfill = operations.FindIndex(op => op is SqlOperation sql && sql.Sql.StartsWith("UPDATE smt"));
        var reference = operations.FindIndex(op => op is AddForeignKeyOperation fk && fk.Name == "FK_smt_product_parts_ProductPartId");
        Assert.True(backfill > firstDdl && backfill < reference);
        Assert.Contains("HAVING COUNT(*) = 1", Assert.IsType<SqlOperation>(operations[backfill]).Sql);
        Assert.DoesNotContain(operations, op => op is CreateTableOperation or DropTableOperation);
    }

    [Fact]
    public void Down_RejectsIncompatibleBomAndLossOfRecordedOwnershipBeforeDdl()
    {
        var operations = new SupportProductPartPositionsInSmt().DownOperations.ToList();
        var firstDdl = operations.FindIndex(op => op is not SqlOperation);
        var preflight = operations.Take(firstDdl).Cast<SqlOperation>().Select(op => op.Sql).ToList();
        Assert.Contains(preflight, sql => sql.Contains("Cannot_restore_single_product_part_requirement"));
        Assert.Contains(preflight, sql => sql.Contains("Cannot_discard_explicit_smt_position"));
        var inserts = preflight.Where(sql => sql.StartsWith("INSERT INTO product_part_position_guard")).ToList();
        Assert.Equal(4, inserts.Count);
        Assert.Equal(inserts[0], inserts[1]);
        Assert.Equal(inserts[2], inserts[3]);
        Assert.Contains("GROUP BY ProductId, PartId HAVING COUNT(*) > 1", inserts[0]);
        Assert.Contains("matches.ProductPartId <> s.ProductPartId", inserts[2]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MigrationCandidates_PreferAssignmentsAndRespectLegacyOrderPositions(bool rollback)
    {
        var migration = new SupportProductPartPositionsInSmt();
        var operations = rollback ? migration.DownOperations : migration.UpOperations;
        var sql = operations.OfType<SqlOperation>().Single(op => op.Sql.StartsWith("CREATE TEMPORARY TABLE smt_position_candidates AS")).Sql;
        Assert.Contains("SELECT DISTINCT s.Id AS SmtId, pp.Id AS ProductPartId", sql);
        Assert.Contains("op.LineId = pp.LineId", sql);
        Assert.Contains("op.MachineId = pp.MachineId", sql);
        Assert.Contains("link.OrderPartId = op.Id", sql);
        Assert.Contains("owner_lot.OrderLotId = s.LotId", sql);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Migration_KeepsProductForeignKeyIndexedWhileReplacingIndexes(bool rollback)
    {
        var migration = new SupportProductPartPositionsInSmt();
        var operations = (rollback ? migration.DownOperations : migration.UpOperations).ToList();
        const string simple = "IX_product_parts_ProductId";
        const string composite = "IX_product_parts_ProductId_PartId_JetNumber_LineId_MachineId";
        var create = operations.FindIndex(op => op is CreateIndexOperation index && index.Name == (rollback ? simple : composite));
        var drop = operations.FindIndex(op => op is DropIndexOperation index && index.Name == (rollback ? composite : simple));
        Assert.True(create >= 0 && drop > create);
    }

    [Fact]
    public void Model_UsesExistingBomPositionsAndProtectsRecordedPositions()
    {
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var bom = db.Model.FindEntityType(typeof(ProductPart))!;
        Assert.NotNull(bom.FindProperty("JetNumber"));
        Assert.NotNull(bom.FindProperty("LineId"));
        Assert.NotNull(bom.FindProperty("MachineId"));
        Assert.Contains(bom.GetIndexes(), index => index.IsUnique && index.Properties.Select(p => p.Name)
            .SequenceEqual(new[] { "ProductId", "PartId", "JetNumber", "LineId", "MachineId" }));
        Assert.All(bom.GetForeignKeys().Where(fk => fk.Properties.Any(p => p.Name is "LineId" or "MachineId")),
            fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
        var smt = db.Model.FindEntityType(typeof(ShinseiTraceabilitySystemApi.Domain.Entites.Smt))!;
        Assert.True(smt.FindProperty("ProductPartId")!.IsNullable);
        Assert.Equal(DeleteBehavior.Restrict, smt.GetForeignKeys().Single(fk =>
            fk.Properties.Any(p => p.Name == "ProductPartId")).DeleteBehavior);
    }
}
