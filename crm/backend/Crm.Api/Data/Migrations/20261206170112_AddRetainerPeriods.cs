using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRetainerPeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "retainer_period_id",
                table: "invoices",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "retainer_periods",
                columns: table => new
                {
                    id = table.Column<string>(type: "TEXT", nullable: false),
                    workspace_id = table.Column<string>(type: "TEXT", nullable: false),
                    project_id = table.Column<string>(type: "TEXT", nullable: false),
                    start_on = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    end_on = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    amount_cents = table.Column<long>(type: "INTEGER", nullable: false),
                    hours_included = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_retainer_periods", x => x.id);
                    table.ForeignKey(
                        name: "FK_retainer_periods_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_retainer_periods_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_invoices_retainer_period_id",
                table: "invoices",
                column: "retainer_period_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_retainer_periods_project_id_start_on",
                table: "retainer_periods",
                columns: new[] { "project_id", "start_on" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_retainer_periods_workspace_id",
                table: "retainer_periods",
                column: "workspace_id");

            migrationBuilder.AddForeignKey(
                name: "FK_invoices_retainer_periods_retainer_period_id",
                table: "invoices",
                column: "retainer_period_id",
                principalTable: "retainer_periods",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_invoices_retainer_periods_retainer_period_id",
                table: "invoices");

            migrationBuilder.DropTable(
                name: "retainer_periods");

            migrationBuilder.DropIndex(
                name: "IX_invoices_retainer_period_id",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "retainer_period_id",
                table: "invoices");
        }
    }
}
