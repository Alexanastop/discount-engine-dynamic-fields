using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Pricing.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialPricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "pricing");

            migrationBuilder.CreateTable(
                name: "Coupons",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Type = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true),
                    ValidFrom = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ValidTo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Coupons", x => x.Id);
                    table.CheckConstraint("CK_Coupons_Currency", "[Type] <> 'FixedAmount' OR [Currency] IS NOT NULL");
                    table.CheckConstraint("CK_Coupons_CurrencyCode", "[Currency] IS NULL OR [Currency] LIKE '[A-Z][A-Z][A-Z]'");
                    table.CheckConstraint("CK_Coupons_FixedAmountInCents", "[Type] <> 'FixedAmount' OR [Value] = ROUND([Value], 2)");
                    table.CheckConstraint("CK_Coupons_Validity", "[ValidTo] > [ValidFrom]");
                    table.CheckConstraint("CK_Coupons_Value", "[Value] > 0 AND ([Type] <> 'Percentage' OR [Value] <= 100)");
                });

            migrationBuilder.CreateTable(
                name: "PriceLists",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceLists", x => x.Id);
                    table.UniqueConstraint("AK_PriceLists_TenantId_Id", x => new { x.TenantId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "Promotions",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true),
                    ValidFrom = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ValidTo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Promotions", x => x.Id);
                    table.CheckConstraint("CK_Promotions_Currency", "[Type] <> 'FixedAmount' OR [Currency] IS NOT NULL");
                    table.CheckConstraint("CK_Promotions_CurrencyCode", "[Currency] IS NULL OR [Currency] LIKE '[A-Z][A-Z][A-Z]'");
                    table.CheckConstraint("CK_Promotions_FixedAmountInCents", "[Type] <> 'FixedAmount' OR [Value] = ROUND([Value], 2)");
                    table.CheckConstraint("CK_Promotions_Validity", "[ValidTo] > [ValidFrom]");
                    table.CheckConstraint("CK_Promotions_Value", "[Value] > 0 AND ([Type] <> 'Percentage' OR [Value] <= 100)");
                });

            migrationBuilder.CreateTable(
                name: "CustomerPriceLists",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PriceListId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerPriceLists", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerPriceLists_PriceLists_TenantId_PriceListId",
                        columns: x => new { x.TenantId, x.PriceListId },
                        principalSchema: "pricing",
                        principalTable: "PriceLists",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PriceListDiscounts",
                schema: "pricing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PriceListId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceListDiscounts", x => x.Id);
                    table.CheckConstraint("CK_PriceListDiscounts_Currency", "[Type] <> 'FixedAmount' OR [Currency] IS NOT NULL");
                    table.CheckConstraint("CK_PriceListDiscounts_CurrencyCode", "[Currency] IS NULL OR [Currency] LIKE '[A-Z][A-Z][A-Z]'");
                    table.CheckConstraint("CK_PriceListDiscounts_FixedAmountInCents", "[Type] <> 'FixedAmount' OR [Value] = ROUND([Value], 2)");
                    table.CheckConstraint("CK_PriceListDiscounts_Value", "[Value] > 0 AND ([Type] <> 'Percentage' OR [Value] <= 100)");
                    table.ForeignKey(
                        name: "FK_PriceListDiscounts_PriceLists_TenantId_PriceListId",
                        columns: x => new { x.TenantId, x.PriceListId },
                        principalSchema: "pricing",
                        principalTable: "PriceLists",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Coupons_TenantId_Code",
                schema: "pricing",
                table: "Coupons",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerPriceLists_TenantId_CustomerId",
                schema: "pricing",
                table: "CustomerPriceLists",
                columns: new[] { "TenantId", "CustomerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerPriceLists_TenantId_PriceListId",
                schema: "pricing",
                table: "CustomerPriceLists",
                columns: new[] { "TenantId", "PriceListId" });

            migrationBuilder.CreateIndex(
                name: "IX_PriceListDiscounts_TenantId_PriceListId_SortOrder",
                schema: "pricing",
                table: "PriceListDiscounts",
                columns: new[] { "TenantId", "PriceListId", "SortOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Promotions_TenantId_IsActive_ValidFrom",
                schema: "pricing",
                table: "Promotions",
                columns: new[] { "TenantId", "IsActive", "ValidFrom" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Coupons",
                schema: "pricing");

            migrationBuilder.DropTable(
                name: "CustomerPriceLists",
                schema: "pricing");

            migrationBuilder.DropTable(
                name: "PriceListDiscounts",
                schema: "pricing");

            migrationBuilder.DropTable(
                name: "Promotions",
                schema: "pricing");

            migrationBuilder.DropTable(
                name: "PriceLists",
                schema: "pricing");
        }
    }
}
