using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OKX.Cosmos.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Assets",
                columns: table => new
                {
                    AssetId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Symbol = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assets", x => x.AssetId);
                    table.UniqueConstraint("AK_Assets_Symbol", x => x.Symbol);
                });

            migrationBuilder.CreateTable(
                name: "OrderBooks",
                columns: table => new
                {
                    Symbol = table.Column<string>(type: "TEXT", nullable: false),
                    BidsJson = table.Column<string>(type: "TEXT", nullable: false),
                    AsksJson = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderBooks", x => x.Symbol);
                });

            migrationBuilder.CreateTable(
                name: "Markets",
                columns: table => new
                {
                    MarketId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Exchange = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    BaseAsset = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    QuoteAsset = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Symbol = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Markets", x => x.MarketId);
                    table.ForeignKey(
                        name: "FK_Markets_Assets_BaseAsset",
                        column: x => x.BaseAsset,
                        principalTable: "Assets",
                        principalColumn: "Symbol",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Markets_Assets_QuoteAsset",
                        column: x => x.QuoteAsset,
                        principalTable: "Assets",
                        principalColumn: "Symbol",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Candles1h",
                columns: table => new
                {
                    MarketId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ts = table.Column<DateTime>(type: "TEXT", nullable: false),
                    MarketId1 = table.Column<int>(type: "INTEGER", nullable: true),
                    Open = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    High = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Low = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Close = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Volume = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    TradesCount = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Candles1h", x => new { x.MarketId, x.Ts });
                    table.ForeignKey(
                        name: "FK_Candles1h_Markets_MarketId",
                        column: x => x.MarketId,
                        principalTable: "Markets",
                        principalColumn: "MarketId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Candles1h_Markets_MarketId1",
                        column: x => x.MarketId1,
                        principalTable: "Markets",
                        principalColumn: "MarketId");
                });

            migrationBuilder.CreateTable(
                name: "Candles1m",
                columns: table => new
                {
                    MarketId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ts = table.Column<DateTime>(type: "TEXT", nullable: false),
                    MarketId1 = table.Column<int>(type: "INTEGER", nullable: true),
                    Open = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    High = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Low = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Close = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Volume = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    TradesCount = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Candles1m", x => new { x.MarketId, x.Ts });
                    table.ForeignKey(
                        name: "FK_Candles1m_Markets_MarketId",
                        column: x => x.MarketId,
                        principalTable: "Markets",
                        principalColumn: "MarketId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Candles1m_Markets_MarketId1",
                        column: x => x.MarketId1,
                        principalTable: "Markets",
                        principalColumn: "MarketId");
                });

            migrationBuilder.CreateTable(
                name: "Candles5m",
                columns: table => new
                {
                    MarketId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ts = table.Column<DateTime>(type: "TEXT", nullable: false),
                    MarketId1 = table.Column<int>(type: "INTEGER", nullable: true),
                    Open = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    High = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Low = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Close = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Volume = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    TradesCount = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Candles5m", x => new { x.MarketId, x.Ts });
                    table.ForeignKey(
                        name: "FK_Candles5m_Markets_MarketId",
                        column: x => x.MarketId,
                        principalTable: "Markets",
                        principalColumn: "MarketId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Candles5m_Markets_MarketId1",
                        column: x => x.MarketId1,
                        principalTable: "Markets",
                        principalColumn: "MarketId");
                });

            migrationBuilder.CreateTable(
                name: "MarketStats",
                columns: table => new
                {
                    MarketId = table.Column<int>(type: "INTEGER", nullable: false),
                    LastPrice = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Change24h = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    High24h = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Low24h = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    Volume24h = table.Column<decimal>(type: "decimal(38,12)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketStats", x => x.MarketId);
                    table.ForeignKey(
                        name: "FK_MarketStats_Markets_MarketId",
                        column: x => x.MarketId,
                        principalTable: "Markets",
                        principalColumn: "MarketId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrderBookDeltas",
                columns: table => new
                {
                    MarketId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ts = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Bids = table.Column<string>(type: "TEXT", nullable: true),
                    Asks = table.Column<string>(type: "TEXT", nullable: true),
                    Sequence = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderBookDeltas", x => new { x.MarketId, x.Ts });
                    table.ForeignKey(
                        name: "FK_OrderBookDeltas_Markets_MarketId",
                        column: x => x.MarketId,
                        principalTable: "Markets",
                        principalColumn: "MarketId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrderBookSnapshots",
                columns: table => new
                {
                    MarketId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ts = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Level = table.Column<int>(type: "INTEGER", nullable: false),
                    Bids = table.Column<string>(type: "TEXT", nullable: false),
                    Asks = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderBookSnapshots", x => new { x.MarketId, x.Ts, x.Level });
                    table.ForeignKey(
                        name: "FK_OrderBookSnapshots_Markets_MarketId",
                        column: x => x.MarketId,
                        principalTable: "Markets",
                        principalColumn: "MarketId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Trades",
                columns: table => new
                {
                    MarketId = table.Column<int>(type: "INTEGER", nullable: false),
                    TradeId = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Symbol = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(38,12)", nullable: false),
                    Qty = table.Column<decimal>(type: "decimal(38,12)", nullable: false),
                    Side = table.Column<string>(type: "TEXT", maxLength: 4, nullable: false),
                    Ts = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Trades", x => new { x.MarketId, x.TradeId });
                    table.ForeignKey(
                        name: "FK_Trades_Markets_MarketId",
                        column: x => x.MarketId,
                        principalTable: "Markets",
                        principalColumn: "MarketId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Assets_Symbol",
                table: "Assets",
                column: "Symbol",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Candles1h_MarketId1",
                table: "Candles1h",
                column: "MarketId1");

            migrationBuilder.CreateIndex(
                name: "IX_Candles1h_Ts",
                table: "Candles1h",
                column: "Ts");

            migrationBuilder.CreateIndex(
                name: "IX_Candles1m_MarketId1",
                table: "Candles1m",
                column: "MarketId1");

            migrationBuilder.CreateIndex(
                name: "IX_Candles1m_Ts",
                table: "Candles1m",
                column: "Ts");

            migrationBuilder.CreateIndex(
                name: "IX_Candles5m_MarketId1",
                table: "Candles5m",
                column: "MarketId1");

            migrationBuilder.CreateIndex(
                name: "IX_Candles5m_Ts",
                table: "Candles5m",
                column: "Ts");

            migrationBuilder.CreateIndex(
                name: "IX_Markets_BaseAsset",
                table: "Markets",
                column: "BaseAsset");

            migrationBuilder.CreateIndex(
                name: "IX_Markets_QuoteAsset",
                table: "Markets",
                column: "QuoteAsset");

            migrationBuilder.CreateIndex(
                name: "IX_Markets_Symbol",
                table: "Markets",
                column: "Symbol",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MarketStats_UpdatedAt",
                table: "MarketStats",
                column: "UpdatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_OrderBookDeltas_Sequence",
                table: "OrderBookDeltas",
                column: "Sequence");

            migrationBuilder.CreateIndex(
                name: "IX_OrderBooks_UpdatedAt",
                table: "OrderBooks",
                column: "UpdatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_OrderBookSnapshots_Ts",
                table: "OrderBookSnapshots",
                column: "Ts");

            migrationBuilder.CreateIndex(
                name: "IX_Trades_Ts",
                table: "Trades",
                column: "Ts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Candles1h");

            migrationBuilder.DropTable(
                name: "Candles1m");

            migrationBuilder.DropTable(
                name: "Candles5m");

            migrationBuilder.DropTable(
                name: "MarketStats");

            migrationBuilder.DropTable(
                name: "OrderBookDeltas");

            migrationBuilder.DropTable(
                name: "OrderBooks");

            migrationBuilder.DropTable(
                name: "OrderBookSnapshots");

            migrationBuilder.DropTable(
                name: "Trades");

            migrationBuilder.DropTable(
                name: "Markets");

            migrationBuilder.DropTable(
                name: "Assets");
        }
    }
}
