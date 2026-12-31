using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProposalItemOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_proposal_items_workspace_id_proposal_id",
                table: "proposal_items");

            migrationBuilder.AddColumn<int>(
                name: "sort_order",
                table: "proposal_items",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                UPDATE proposal_items
                SET sort_order = (
                    SELECT COUNT(*) - 1
                    FROM proposal_items AS prior
                    WHERE prior.proposal_id = proposal_items.proposal_id
                      AND prior.rowid <= proposal_items.rowid
                );
                """);

            migrationBuilder.CreateIndex(
                name: "IX_proposal_items_workspace_id_proposal_id_sort_order",
                table: "proposal_items",
                columns: new[] { "workspace_id", "proposal_id", "sort_order" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_proposal_items_workspace_id_proposal_id_sort_order",
                table: "proposal_items");

            migrationBuilder.DropColumn(
                name: "sort_order",
                table: "proposal_items");

            migrationBuilder.CreateIndex(
                name: "IX_proposal_items_workspace_id_proposal_id",
                table: "proposal_items",
                columns: new[] { "workspace_id", "proposal_id" });
        }
    }
}
