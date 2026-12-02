using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.CustomerFields.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCustomerFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "customerfields");

            migrationBuilder.CreateTable(
                name: "CustomerFields",
                schema: "customerfields",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerFields", x => x.Id);
                    table.UniqueConstraint("AK_CustomerFields_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_CustomerFields_Type", "[Type] IN (N'Textbox', N'Dropdown')");
                });

            migrationBuilder.CreateTable(
                name: "CustomerFieldValues",
                schema: "customerfields",
                columns: table => new
                {
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FieldId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    OptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Text = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerFieldValues", x => new { x.TenantId, x.CustomerId, x.FieldId });
                    table.CheckConstraint("CK_CustomerFieldValues_TextOrOption", "[Text] IS NULL OR [OptionId] IS NULL");
                    table.ForeignKey(
                        name: "FK_CustomerFieldValues_CustomerFields_TenantId_FieldId",
                        columns: x => new { x.TenantId, x.FieldId },
                        principalSchema: "customerfields",
                        principalTable: "CustomerFields",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FieldOptions",
                schema: "customerfields",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    FieldId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldOptions", x => x.Id);
                    table.UniqueConstraint("AK_FieldOptions_TenantId_FieldId_Id", x => new { x.TenantId, x.FieldId, x.Id });
                    table.ForeignKey(
                        name: "FK_FieldOptions_CustomerFields_TenantId_FieldId",
                        columns: x => new { x.TenantId, x.FieldId },
                        principalSchema: "customerfields",
                        principalTable: "CustomerFields",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerFieldValueChanges",
                schema: "customerfields",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OldValue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChangedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FieldId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerFieldValueChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerFieldValueChanges_CustomerFieldValues_TenantId_CustomerId_FieldId",
                        columns: x => new { x.TenantId, x.CustomerId, x.FieldId },
                        principalSchema: "customerfields",
                        principalTable: "CustomerFieldValues",
                        principalColumns: new[] { "TenantId", "CustomerId", "FieldId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFields_TenantId_Name",
                schema: "customerfields",
                table: "CustomerFields",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFieldValueChanges_TenantId_CustomerId_FieldId",
                schema: "customerfields",
                table: "CustomerFieldValueChanges",
                columns: new[] { "TenantId", "CustomerId", "FieldId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFieldValues_TenantId_FieldId",
                schema: "customerfields",
                table: "CustomerFieldValues",
                columns: new[] { "TenantId", "FieldId" });

            migrationBuilder.CreateIndex(
                name: "IX_FieldOptions_TenantId_FieldId_Label",
                schema: "customerfields",
                table: "FieldOptions",
                columns: new[] { "TenantId", "FieldId", "Label" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FieldOptions_TenantId_FieldId_SortOrder",
                schema: "customerfields",
                table: "FieldOptions",
                columns: new[] { "TenantId", "FieldId", "SortOrder" },
                unique: true);

            // Added by hand: EF can't map a foreign key from a complex type's column. A value's option must be
            // an option of the same field and tenant; a NULL OptionId (a textbox, or no value) isn't checked.
            migrationBuilder.Sql(
                """
                ALTER TABLE [customerfields].[CustomerFieldValues]
                ADD CONSTRAINT [FK_CustomerFieldValues_FieldOptions_TenantId_FieldId_OptionId]
                FOREIGN KEY ([TenantId], [FieldId], [OptionId])
                REFERENCES [customerfields].[FieldOptions] ([TenantId], [FieldId], [Id]);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "ALTER TABLE [customerfields].[CustomerFieldValues] DROP CONSTRAINT [FK_CustomerFieldValues_FieldOptions_TenantId_FieldId_OptionId];");

            migrationBuilder.DropTable(
                name: "CustomerFieldValueChanges",
                schema: "customerfields");

            migrationBuilder.DropTable(
                name: "FieldOptions",
                schema: "customerfields");

            migrationBuilder.DropTable(
                name: "CustomerFieldValues",
                schema: "customerfields");

            migrationBuilder.DropTable(
                name: "CustomerFields",
                schema: "customerfields");
        }
    }
}
