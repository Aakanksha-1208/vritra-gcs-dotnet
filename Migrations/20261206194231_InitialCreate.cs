using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VritraGcsWeb.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AlarmEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OccurredUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ParameterName = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Severity = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    MeasuredValue = table.Column<double>(type: "REAL", nullable: false),
                    Message = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlarmEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TelemetryPackets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TeamId = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    ReceivedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TimeS = table.Column<double>(type: "REAL", nullable: false),
                    Pkt = table.Column<int>(type: "INTEGER", nullable: false),
                    AltM = table.Column<double>(type: "REAL", nullable: false),
                    PresPa = table.Column<double>(type: "REAL", nullable: false),
                    TempC = table.Column<double>(type: "REAL", nullable: false),
                    BusV = table.Column<double>(type: "REAL", nullable: false),
                    Lat = table.Column<double>(type: "REAL", nullable: false),
                    Lon = table.Column<double>(type: "REAL", nullable: false),
                    GpsAltM = table.Column<double>(type: "REAL", nullable: false),
                    Sats = table.Column<int>(type: "INTEGER", nullable: false),
                    SpinRate = table.Column<double>(type: "REAL", nullable: false),
                    FlightState = table.Column<int>(type: "INTEGER", nullable: false),
                    HumPct = table.Column<double>(type: "REAL", nullable: false),
                    Rssi = table.Column<double>(type: "REAL", nullable: false),
                    Snr = table.Column<double>(type: "REAL", nullable: false),
                    FreqMhz = table.Column<double>(type: "REAL", nullable: false),
                    AirDensity = table.Column<double>(type: "REAL", nullable: false),
                    PressureAltM = table.Column<double>(type: "REAL", nullable: false),
                    DewPointC = table.Column<double>(type: "REAL", nullable: false),
                    LinkMarginDb = table.Column<double>(type: "REAL", nullable: false),
                    RangeFromPadM = table.Column<double>(type: "REAL", nullable: false),
                    AlarmStatus = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TelemetryPackets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UplinkCommands",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CommandCode = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Argument = table.Column<string>(type: "TEXT", maxLength: 80, nullable: true),
                    OperatorName = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    SentUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UplinkCommands", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TelemetryPackets_Pkt",
                table: "TelemetryPackets",
                column: "Pkt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlarmEvents");

            migrationBuilder.DropTable(
                name: "TelemetryPackets");

            migrationBuilder.DropTable(
                name: "UplinkCommands");
        }
    }
}
