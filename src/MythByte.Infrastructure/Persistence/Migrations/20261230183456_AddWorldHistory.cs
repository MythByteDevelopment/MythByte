using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MythByte.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWorldHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorldChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorldChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorldChanges_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorldChanges_WorldDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "WorldDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorldEdits",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChangeId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    X = table.Column<int>(type: "integer", nullable: false),
                    Y = table.Column<int>(type: "integer", nullable: false),
                    Length = table.Column<int>(type: "integer", nullable: false),
                    FromX = table.Column<int>(type: "integer", nullable: true),
                    FromY = table.Column<int>(type: "integer", nullable: true),
                    Before = table.Column<string>(type: "text", nullable: true),
                    After = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorldEdits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorldEdits_WorldChanges_ChangeId",
                        column: x => x.ChangeId,
                        principalTable: "WorldChanges",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorldChanges_DocumentId_Sequence",
                table: "WorldChanges",
                columns: new[] { "DocumentId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "IX_WorldChanges_DocumentId_UserId_CreatedAt",
                table: "WorldChanges",
                columns: new[] { "DocumentId", "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WorldChanges_UserId",
                table: "WorldChanges",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_WorldEdits_ChangeId",
                table: "WorldEdits",
                column: "ChangeId");

            migrationBuilder.CreateIndex(
                name: "IX_WorldEdits_DocumentId_Kind_Number",
                table: "WorldEdits",
                columns: new[] { "DocumentId", "Kind", "Number" });

            migrationBuilder.CreateIndex(
                name: "IX_WorldEdits_DocumentId_Kind_Y_X",
                table: "WorldEdits",
                columns: new[] { "DocumentId", "Kind", "Y", "X" });

            migrationBuilder.CreateIndex(
                name: "IX_WorldEdits_DocumentId_Sequence",
                table: "WorldEdits",
                columns: new[] { "DocumentId", "Sequence" });

            migrationBuilder.Sql("""
                INSERT INTO "WorldChanges" ("Id", "DocumentId", "UserId", "Kind", "Sequence", "CreatedAt", "UpdatedAt")
                SELECT gen_random_uuid(), "Id", "EditorId", 'Created', 1, "CreatedAt", "CreatedAt"
                FROM "WorldDocuments"
                WHERE "Version" = 1
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorldEdits");

            migrationBuilder.DropTable(
                name: "WorldChanges");
        }
    }
}
