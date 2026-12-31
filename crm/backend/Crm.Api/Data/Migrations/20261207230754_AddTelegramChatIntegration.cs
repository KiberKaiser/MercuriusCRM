using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTelegramChatIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "telegram_bot_configurations",
                columns: table => new
                {
                    workspace_id = table.Column<string>(type: "TEXT", nullable: false),
                    protected_bot_token = table.Column<string>(type: "TEXT", nullable: false),
                    bot_username = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    last_update_id = table.Column<long>(type: "INTEGER", nullable: false),
                    updated_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_bot_configurations", x => x.workspace_id);
                    table.ForeignKey(
                        name: "FK_telegram_bot_configurations_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "telegram_project_links",
                columns: table => new
                {
                    id = table.Column<string>(type: "TEXT", nullable: false),
                    workspace_id = table.Column<string>(type: "TEXT", nullable: false),
                    project_id = table.Column<string>(type: "TEXT", nullable: false),
                    link_token_hash = table.Column<string>(type: "TEXT", nullable: true),
                    expires_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    telegram_chat_id = table.Column<long>(type: "INTEGER", nullable: true),
                    linked_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    last_activity_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_project_links", x => x.id);
                    table.ForeignKey(
                        name: "FK_telegram_project_links_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_telegram_project_links_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_project_links_link_token_hash",
                table: "telegram_project_links",
                column: "link_token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_project_links_project_id",
                table: "telegram_project_links",
                column: "project_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_project_links_workspace_id_telegram_chat_id_last_activity_at",
                table: "telegram_project_links",
                columns: new[] { "workspace_id", "telegram_chat_id", "last_activity_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "telegram_bot_configurations");

            migrationBuilder.DropTable(
                name: "telegram_project_links");
        }
    }
}
