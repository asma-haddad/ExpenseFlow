using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseFlow.Infrastructure.Migrations
{
    public partial class Saas : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Company",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(
                        type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(
                        type: "timestamp with time zone", nullable: true),
                    DeletedAt = table.Column<DateTime>(
                        type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsValid = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Company", x => x.Id);
                });

            // الأعمدة مؤقتًا بتقبل NULL حتى نربط السجلات القديمة بالشركة.
            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "User",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Expense",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Department",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                INSERT INTO "Company" ("Id", "CreatedAt", "IsValid")
                VALUES ('b672d16e-6a50-4fa9-9b76-7e369f7822a1', CURRENT_TIMESTAMP, TRUE);

                UPDATE "User"
                SET "CompanyId" = 'b672d16e-6a50-4fa9-9b76-7e369f7822a1'
                WHERE "CompanyId" IS NULL;

                UPDATE "Expense"
                SET "CompanyId" = 'b672d16e-6a50-4fa9-9b76-7e369f7822a1'
                WHERE "CompanyId" IS NULL;

                UPDATE "Department"
                SET "CompanyId" = 'b672d16e-6a50-4fa9-9b76-7e369f7822a1'
                WHERE "CompanyId" IS NULL;

                ALTER TABLE "User" ALTER COLUMN "CompanyId" SET NOT NULL;
                ALTER TABLE "Expense" ALTER COLUMN "CompanyId" SET NOT NULL;
                ALTER TABLE "Department" ALTER COLUMN "CompanyId" SET NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_User_CompanyId",
                table: "User",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Expense_CompanyId",
                table: "Expense",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Department_CompanyId",
                table: "Department",
                column: "CompanyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Department_Company_CompanyId",
                table: "Department",
                column: "CompanyId",
                principalTable: "Company",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Expense_Company_CompanyId",
                table: "Expense",
                column: "CompanyId",
                principalTable: "Company",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_User_Company_CompanyId",
                table: "User",
                column: "CompanyId",
                principalTable: "Company",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Department_Company_CompanyId",
                table: "Department");

            migrationBuilder.DropForeignKey(
                name: "FK_Expense_Company_CompanyId",
                table: "Expense");

            migrationBuilder.DropForeignKey(
                name: "FK_User_Company_CompanyId",
                table: "User");

            migrationBuilder.DropIndex(
                name: "IX_User_CompanyId",
                table: "User");

            migrationBuilder.DropIndex(
                name: "IX_Expense_CompanyId",
                table: "Expense");

            migrationBuilder.DropIndex(
                name: "IX_Department_CompanyId",
                table: "Department");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "User");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Expense");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Department");

            migrationBuilder.DropTable(name: "Company");
        }
    }
}