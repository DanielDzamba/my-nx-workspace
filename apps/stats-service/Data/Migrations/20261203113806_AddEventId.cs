using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StatsService.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEventId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "event_id",
                table: "completed_todo",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "ix_completed_todo_event_id",
                table: "completed_todo",
                column: "event_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_completed_todo_event_id",
                table: "completed_todo");

            migrationBuilder.DropColumn(
                name: "event_id",
                table: "completed_todo");
        }
    }
}
