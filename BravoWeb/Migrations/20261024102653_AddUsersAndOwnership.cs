using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BravoWeb.Migrations
{
    /// <inheritdoc />
    public partial class AddUsersAndOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "SitePages",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP");

            migrationBuilder.AddColumn<int>(
                name: "CreatedById",
                table: "SitePages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "SitePages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedById",
                table: "SitePages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "ContentFragments",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP");

            migrationBuilder.AddColumn<int>(
                name: "CreatedById",
                table: "ContentFragments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "ContentFragments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedById",
                table: "ContentFragments",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Username = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastLoginAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SitePages_CreatedById",
                table: "SitePages",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_SitePages_UpdatedById",
                table: "SitePages",
                column: "UpdatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ContentFragments_CreatedById",
                table: "ContentFragments",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ContentFragments_UpdatedById",
                table: "ContentFragments",
                column: "UpdatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ContentFragments_Users_CreatedById",
                table: "ContentFragments",
                column: "CreatedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ContentFragments_Users_UpdatedById",
                table: "ContentFragments",
                column: "UpdatedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_SitePages_Users_CreatedById",
                table: "SitePages",
                column: "CreatedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SitePages_Users_UpdatedById",
                table: "SitePages",
                column: "UpdatedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ContentFragments_Users_CreatedById",
                table: "ContentFragments");

            migrationBuilder.DropForeignKey(
                name: "FK_ContentFragments_Users_UpdatedById",
                table: "ContentFragments");

            migrationBuilder.DropForeignKey(
                name: "FK_SitePages_Users_CreatedById",
                table: "SitePages");

            migrationBuilder.DropForeignKey(
                name: "FK_SitePages_Users_UpdatedById",
                table: "SitePages");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropIndex(
                name: "IX_SitePages_CreatedById",
                table: "SitePages");

            migrationBuilder.DropIndex(
                name: "IX_SitePages_UpdatedById",
                table: "SitePages");

            migrationBuilder.DropIndex(
                name: "IX_ContentFragments_CreatedById",
                table: "ContentFragments");

            migrationBuilder.DropIndex(
                name: "IX_ContentFragments_UpdatedById",
                table: "ContentFragments");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "SitePages");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "SitePages");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "SitePages");

            migrationBuilder.DropColumn(
                name: "UpdatedById",
                table: "SitePages");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "ContentFragments");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "ContentFragments");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "ContentFragments");

            migrationBuilder.DropColumn(
                name: "UpdatedById",
                table: "ContentFragments");
        }
    }
}
