using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Migrations
{
    /// <inheritdoc />
    public partial class AddVeterinarianUserAndCancelled : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Veterinarians",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Veterinarians_UserId",
                table: "Veterinarians",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Veterinarians_AspNetUsers_UserId",
                table: "Veterinarians",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Veterinarians_AspNetUsers_UserId",
                table: "Veterinarians");

            migrationBuilder.DropIndex(
                name: "IX_Veterinarians_UserId",
                table: "Veterinarians");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Veterinarians");
        }
    }
}
