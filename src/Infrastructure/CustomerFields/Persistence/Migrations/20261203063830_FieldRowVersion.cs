using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.CustomerFields.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FieldRowVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                schema: "customerfields",
                table: "CustomerFields",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RowVersion",
                schema: "customerfields",
                table: "CustomerFields");
        }
    }
}
