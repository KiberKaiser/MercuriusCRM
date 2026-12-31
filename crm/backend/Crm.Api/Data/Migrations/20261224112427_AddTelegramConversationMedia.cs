using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTelegramConversationMedia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "caption",
                table: "telegram_conversation_messages",
                type: "TEXT",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_id",
                table: "telegram_conversation_messages",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_name",
                table: "telegram_conversation_messages",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "file_size",
                table: "telegram_conversation_messages",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "message_type",
                table: "telegram_conversation_messages",
                type: "TEXT",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "mime_type",
                table: "telegram_conversation_messages",
                type: "TEXT",
                maxLength: 128,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "caption",
                table: "telegram_conversation_messages");

            migrationBuilder.DropColumn(
                name: "file_id",
                table: "telegram_conversation_messages");

            migrationBuilder.DropColumn(
                name: "file_name",
                table: "telegram_conversation_messages");

            migrationBuilder.DropColumn(
                name: "file_size",
                table: "telegram_conversation_messages");

            migrationBuilder.DropColumn(
                name: "message_type",
                table: "telegram_conversation_messages");

            migrationBuilder.DropColumn(
                name: "mime_type",
                table: "telegram_conversation_messages");
        }
    }
}
