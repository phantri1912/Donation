using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Donation.Migrations
{
    /// <inheritdoc />
    public partial class v5 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Feedback_FromUser",
                table: "Feedback");

            migrationBuilder.DropForeignKey(
                name: "FK_Feedback_ToUser",
                table: "Feedback");

            migrationBuilder.DropForeignKey(
                name: "FK_Feedback_Transaction",
                table: "Feedback");

            migrationBuilder.DropTable(
                name: "OrganizationBankAccount");

            migrationBuilder.DropTable(
                name: "TransactionProof");

            migrationBuilder.DropTable(
                name: "Transaction");

            migrationBuilder.DropTable(
                name: "TransactionStatus");

            migrationBuilder.DropIndex(
                name: "IX_Feedback_FromUserID",
                table: "Feedback");

            migrationBuilder.DropColumn(
                name: "FromUserID",
                table: "Feedback");

            migrationBuilder.RenameColumn(
                name: "TransactionID",
                table: "Feedback",
                newName: "UserID");

            migrationBuilder.RenameColumn(
                name: "ToUserID",
                table: "Feedback",
                newName: "ProjectId");

            migrationBuilder.RenameIndex(
                name: "IX_Feedback_TransactionID",
                table: "Feedback",
                newName: "IX_Feedback_UserID");

            migrationBuilder.RenameIndex(
                name: "IX_Feedback_ToUserID",
                table: "Feedback",
                newName: "IX_Feedback_ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_Feedback_ToUser",
                table: "Feedback",
                column: "UserID",
                principalTable: "UserAccount",
                principalColumn: "UserID");

            migrationBuilder.AddForeignKey(
                name: "FK_Feedback_Transaction",
                table: "Feedback",
                column: "ProjectId",
                principalTable: "Project",
                principalColumn: "ProjectID",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Feedback_ToUser",
                table: "Feedback");

            migrationBuilder.DropForeignKey(
                name: "FK_Feedback_Transaction",
                table: "Feedback");

            migrationBuilder.RenameColumn(
                name: "UserID",
                table: "Feedback",
                newName: "TransactionID");

            migrationBuilder.RenameColumn(
                name: "ProjectId",
                table: "Feedback",
                newName: "ToUserID");

            migrationBuilder.RenameIndex(
                name: "IX_Feedback_UserID",
                table: "Feedback",
                newName: "IX_Feedback_TransactionID");

            migrationBuilder.RenameIndex(
                name: "IX_Feedback_ProjectId",
                table: "Feedback",
                newName: "IX_Feedback_ToUserID");

            migrationBuilder.AddColumn<int>(
                name: "FromUserID",
                table: "Feedback",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "OrganizationBankAccount",
                columns: table => new
                {
                    OrgBankAccountID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationID = table.Column<int>(type: "int", nullable: false),
                    AccountHolder = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AccountNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Organiza__0DAFB86FA842F020", x => x.OrgBankAccountID);
                    table.ForeignKey(
                        name: "FK_OrgBank_Organization",
                        column: x => x.OrganizationID,
                        principalTable: "Organization",
                        principalColumn: "OrganizationID");
                });

            migrationBuilder.CreateTable(
                name: "TransactionStatus",
                columns: table => new
                {
                    TransactionStatusID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StatusName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Transact__57B5E1A31F5ECD8F", x => x.TransactionStatusID);
                });

            migrationBuilder.CreateTable(
                name: "Transaction",
                columns: table => new
                {
                    TransactionID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectID = table.Column<int>(type: "int", nullable: false),
                    TransactionStatusID = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConfirmCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Transact__55433A4B3EA3368F", x => x.TransactionID);
                    table.ForeignKey(
                        name: "FK_Transaction_Project",
                        column: x => x.ProjectID,
                        principalTable: "Project",
                        principalColumn: "ProjectID");
                    table.ForeignKey(
                        name: "FK_Transaction_Status",
                        column: x => x.TransactionStatusID,
                        principalTable: "TransactionStatus",
                        principalColumn: "TransactionStatusID");
                });

            migrationBuilder.CreateTable(
                name: "TransactionProof",
                columns: table => new
                {
                    ProofID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransactionID = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ProofImage = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Transact__E33C702C99336279", x => x.ProofID);
                    table.ForeignKey(
                        name: "FK_Proof_Transaction",
                        column: x => x.TransactionID,
                        principalTable: "Transaction",
                        principalColumn: "TransactionID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Feedback_FromUserID",
                table: "Feedback",
                column: "FromUserID");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationBankAccount_OrganizationID",
                table: "OrganizationBankAccount",
                column: "OrganizationID");

            migrationBuilder.CreateIndex(
                name: "IX_Transaction_Project",
                table: "Transaction",
                column: "ProjectID");

            migrationBuilder.CreateIndex(
                name: "IX_Transaction_TransactionStatusID",
                table: "Transaction",
                column: "TransactionStatusID");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionProof_TransactionID",
                table: "TransactionProof",
                column: "TransactionID");

            migrationBuilder.CreateIndex(
                name: "UQ__Transact__05E7698AE2148EE5",
                table: "TransactionStatus",
                column: "StatusName",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Feedback_FromUser",
                table: "Feedback",
                column: "FromUserID",
                principalTable: "UserAccount",
                principalColumn: "UserID");

            migrationBuilder.AddForeignKey(
                name: "FK_Feedback_ToUser",
                table: "Feedback",
                column: "ToUserID",
                principalTable: "UserAccount",
                principalColumn: "UserID");

            migrationBuilder.AddForeignKey(
                name: "FK_Feedback_Transaction",
                table: "Feedback",
                column: "TransactionID",
                principalTable: "Transaction",
                principalColumn: "TransactionID",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
