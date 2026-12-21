using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicaMaisSaude.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Fase27_PessoaObrigatoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // O valor padrão que o EF gera aqui (GUID zerado) foi retirado: ele trocaria "sem pessoa" por um
            // vínculo inválido. Se houver registro sem Pessoa, a migration para e diz o que corrigir.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM LoginPortal WHERE PessoaId IS NULL)
    OR EXISTS (SELECT 1 FROM Pacientes WHERE PessoaId IS NULL)
    OR EXISTS (SELECT 1 FROM Profissionais WHERE PessoaId IS NULL)
    THROW 50027, 'Fase27: ha login, paciente ou profissional sem PessoaId. Vincule a Pessoa antes de migrar.', 1;");

            migrationBuilder.AlterColumn<Guid>(
                name: "PessoaId",
                table: "Profissionais",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "PessoaId",
                table: "Pacientes",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "PessoaId",
                table: "LoginPortal",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "PessoaId",
                table: "Profissionais",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "PessoaId",
                table: "Pacientes",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "PessoaId",
                table: "LoginPortal",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");
        }
    }
}
