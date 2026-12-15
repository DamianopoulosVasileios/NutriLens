using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NutriLens.FoodCatalog.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261215124651_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "FoodCatalog");

        migrationBuilder.CreateTable(
            name: "Nutrients",
            schema: "FoodCatalog",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                CanonicalUnit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Nutrients", x => x.Id);
                table.CheckConstraint("CK_Nutrients_CanonicalUnit", "CanonicalUnit IN ('Gram', 'Milligram', 'Microgram')");
                table.CheckConstraint("CK_Nutrients_Category", "Category IN ('Vitamin', 'Mineral')");
            });

        migrationBuilder.CreateIndex(
            name: "UX_Nutrients_Code",
            schema: "FoodCatalog",
            table: "Nutrients",
            column: "Code",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Nutrients",
            schema: "FoodCatalog");
    }
}
