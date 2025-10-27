using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OKX.Cosmos.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDatabase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Candles1h_Markets_MarketId1",
                table: "Candles1h");

            migrationBuilder.DropForeignKey(
                name: "FK_Candles1m_Markets_MarketId1",
                table: "Candles1m");

            migrationBuilder.DropForeignKey(
                name: "FK_Candles5m_Markets_MarketId1",
                table: "Candles5m");

            migrationBuilder.DropIndex(
                name: "IX_Candles5m_MarketId1",
                table: "Candles5m");

            migrationBuilder.DropIndex(
                name: "IX_Candles1m_MarketId1",
                table: "Candles1m");

            migrationBuilder.DropIndex(
                name: "IX_Candles1h_MarketId1",
                table: "Candles1h");

            migrationBuilder.DropColumn(
                name: "MarketId1",
                table: "Candles5m");

            migrationBuilder.DropColumn(
                name: "MarketId1",
                table: "Candles1m");

            migrationBuilder.DropColumn(
                name: "MarketId1",
                table: "Candles1h");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MarketId1",
                table: "Candles5m",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MarketId1",
                table: "Candles1m",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MarketId1",
                table: "Candles1h",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Candles5m_MarketId1",
                table: "Candles5m",
                column: "MarketId1");

            migrationBuilder.CreateIndex(
                name: "IX_Candles1m_MarketId1",
                table: "Candles1m",
                column: "MarketId1");

            migrationBuilder.CreateIndex(
                name: "IX_Candles1h_MarketId1",
                table: "Candles1h",
                column: "MarketId1");

            migrationBuilder.AddForeignKey(
                name: "FK_Candles1h_Markets_MarketId1",
                table: "Candles1h",
                column: "MarketId1",
                principalTable: "Markets",
                principalColumn: "MarketId");

            migrationBuilder.AddForeignKey(
                name: "FK_Candles1m_Markets_MarketId1",
                table: "Candles1m",
                column: "MarketId1",
                principalTable: "Markets",
                principalColumn: "MarketId");

            migrationBuilder.AddForeignKey(
                name: "FK_Candles5m_Markets_MarketId1",
                table: "Candles5m",
                column: "MarketId1",
                principalTable: "Markets",
                principalColumn: "MarketId");
        }
    }
}
