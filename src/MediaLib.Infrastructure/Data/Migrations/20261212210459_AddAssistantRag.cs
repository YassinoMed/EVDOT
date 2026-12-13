using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediaLib.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAssistantRag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssistantConversations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UtilisateurId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Titre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CreeLe = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MisAJourLe = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EstArchivee = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistantConversations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssistantConversations_AspNetUsers_UtilisateurId",
                        column: x => x.UtilisateurId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssistantIndexChunks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TypeSource = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SourceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Titre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Contenu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ContenuHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Vecteur = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MisAJourLe = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Actif = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistantIndexChunks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssistantIndexStates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DerniereIndexation = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    NombreChunks = table.Column<int>(type: "int", nullable: false),
                    Statut = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DerniereErreur = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistantIndexStates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssistantReports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UtilisateurId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Motif = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Statut = table.Column<int>(type: "int", nullable: false),
                    CreeLe = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    TraiteLe = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    TraitePar = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Decision = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistantReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssistantReports_AspNetUsers_UtilisateurId",
                        column: x => x.UtilisateurId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssistantMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    Contenu = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    CreeLe = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Fournisseur = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Modele = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    JetonsEntree = table.Column<int>(type: "int", nullable: true),
                    JetonsSortie = table.Column<int>(type: "int", nullable: true),
                    LatenceMs = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistantMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssistantMessages_AssistantConversations_ConversationId",
                        column: x => x.ConversationId,
                        principalTable: "AssistantConversations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssistantCitations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChunkId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TypeSource = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SourceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Titre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Extrait = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Score = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistantCitations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssistantCitations_AssistantMessages_MessageId",
                        column: x => x.MessageId,
                        principalTable: "AssistantMessages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssistantCitations_MessageId",
                table: "AssistantCitations",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_AssistantConversations_UtilisateurId_Maj",
                table: "AssistantConversations",
                columns: new[] { "UtilisateurId", "MisAJourLe" });

            migrationBuilder.CreateIndex(
                name: "IX_AssistantIndexChunks_Actif",
                table: "AssistantIndexChunks",
                column: "Actif");

            migrationBuilder.CreateIndex(
                name: "UX_AssistantIndexChunks_Source",
                table: "AssistantIndexChunks",
                columns: new[] { "TypeSource", "SourceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssistantMessages_Conversation_Date",
                table: "AssistantMessages",
                columns: new[] { "ConversationId", "CreeLe" });

            migrationBuilder.CreateIndex(
                name: "IX_AssistantMessages_Role_Date",
                table: "AssistantMessages",
                columns: new[] { "Role", "CreeLe" });

            migrationBuilder.CreateIndex(
                name: "IX_AssistantReports_MessageId",
                table: "AssistantReports",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_AssistantReports_Statut_Date",
                table: "AssistantReports",
                columns: new[] { "Statut", "CreeLe" });

            migrationBuilder.CreateIndex(
                name: "IX_AssistantReports_UtilisateurId",
                table: "AssistantReports",
                column: "UtilisateurId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssistantCitations");

            migrationBuilder.DropTable(
                name: "AssistantIndexChunks");

            migrationBuilder.DropTable(
                name: "AssistantIndexStates");

            migrationBuilder.DropTable(
                name: "AssistantReports");

            migrationBuilder.DropTable(
                name: "AssistantMessages");

            migrationBuilder.DropTable(
                name: "AssistantConversations");
        }
    }
}
