using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicaMaisSaude.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Fase28_HistoricoRealizadoPorFK : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_AgendamentoHistoricos_RealizadoPor",
                table: "AgendamentoHistoricos",
                column: "RealizadoPor");

            migrationBuilder.AddForeignKey(
                name: "FK_AgendamentoHistoricos_LoginPortal_RealizadoPor",
                table: "AgendamentoHistoricos",
                column: "RealizadoPor",
                principalTable: "LoginPortal",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AgendamentoHistoricos_LoginPortal_RealizadoPor",
                table: "AgendamentoHistoricos");

            migrationBuilder.DropIndex(
                name: "IX_AgendamentoHistoricos_RealizadoPor",
                table: "AgendamentoHistoricos");
        }
    }
}
