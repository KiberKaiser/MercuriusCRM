using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTelegramCustomerInbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "phone",
                table: "clients",
                type: "TEXT",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "telegram_conversations",
                columns: table => new
                {
                    id = table.Column<string>(type: "TEXT", nullable: false),
                    workspace_id = table.Column<string>(type: "TEXT", nullable: false),
                    client_id = table.Column<string>(type: "TEXT", nullable: false),
                    telegram_user_id = table.Column<long>(type: "INTEGER", nullable: false),
                    telegram_chat_id = table.Column<long>(type: "INTEGER", nullable: false),
                    telegram_username = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    label = table.Column<string>(type: "TEXT", maxLength: 80, nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    last_message_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_conversations", x => x.id);
                    table.ForeignKey(
                        name: "FK_telegram_conversations_clients_client_id",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_telegram_conversations_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "telegram_registrations",
                columns: table => new
                {
                    id = table.Column<string>(type: "TEXT", nullable: false),
                    workspace_id = table.Column<string>(type: "TEXT", nullable: false),
                    telegram_user_id = table.Column<long>(type: "INTEGER", nullable: false),
                    telegram_chat_id = table.Column<long>(type: "INTEGER", nullable: false),
                    telegram_username = table.Column<string>(type: "TEXT", nullable: true),
                    full_name = table.Column<string>(type: "TEXT", maxLength: 160, nullable: true),
                    phone_number = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    state = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    client_id = table.Column<string>(type: "TEXT", nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    registered_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_registrations", x => x.id);
                    table.ForeignKey(
                        name: "FK_telegram_registrations_clients_client_id",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_telegram_registrations_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "telegram_conversation_messages",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    workspace_id = table.Column<string>(type: "TEXT", nullable: false),
                    conversation_id = table.Column<string>(type: "TEXT", nullable: false),
                    author_name = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                    text = table.Column<string>(type: "TEXT", maxLength: 4096, nullable: false),
                    is_from_client = table.Column<bool>(type: "INTEGER", nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_conversation_messages", x => x.id);
                    table.ForeignKey(
                        name: "FK_telegram_conversation_messages_telegram_conversations_conversation_id",
                        column: x => x.conversation_id,
                        principalTable: "telegram_conversations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_telegram_conversation_messages_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_clients_workspace_id_phone",
                table: "clients",
                columns: new[] { "workspace_id", "phone" },
                filter: "\"phone\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_conversation_messages_conversation_id_created_at",
                table: "telegram_conversation_messages",
                columns: new[] { "conversation_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_conversation_messages_workspace_id",
                table: "telegram_conversation_messages",
                column: "workspace_id");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_conversations_client_id",
                table: "telegram_conversations",
                column: "client_id");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_conversations_workspace_id_last_message_at",
                table: "telegram_conversations",
                columns: new[] { "workspace_id", "last_message_at" });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_conversations_workspace_id_telegram_chat_id",
                table: "telegram_conversations",
                columns: new[] { "workspace_id", "telegram_chat_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_registrations_client_id",
                table: "telegram_registrations",
                column: "client_id");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_registrations_workspace_id_telegram_chat_id",
                table: "telegram_registrations",
                columns: new[] { "workspace_id", "telegram_chat_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_registrations_workspace_id_telegram_user_id",
                table: "telegram_registrations",
                columns: new[] { "workspace_id", "telegram_user_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "telegram_conversation_messages");

            migrationBuilder.DropTable(
                name: "telegram_registrations");

            migrationBuilder.DropTable(
                name: "telegram_conversations");

            migrationBuilder.DropIndex(
                name: "IX_clients_workspace_id_phone",
                table: "clients");

            migrationBuilder.DropColumn(
                name: "phone",
                table: "clients");
        }
    }
}
