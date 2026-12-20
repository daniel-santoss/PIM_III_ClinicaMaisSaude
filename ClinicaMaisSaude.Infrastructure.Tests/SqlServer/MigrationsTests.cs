using System.Linq;
using ClinicaMaisSaude.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ClinicaMaisSaude.Infrastructure.Tests.SqlServer
{
    // As migrations são a fonte da verdade do schema (docs/adr/0005).
    public class MigrationsTests
    {
        [Fact]
        public void Modelo_nao_tem_mudanca_sem_migration()
        {
            // Compara as entidades/configurações atuais com o snapshot da última migration. Falha quando
            // alguém muda o modelo e esquece o "dotnet ef migrations add". Não abre conexão com o banco.
            using var context = new ClinicaDbContext(new DbContextOptionsBuilder<ClinicaDbContext>()
                .UseSqlServer("Server=nao-conecta;Database=nao-conecta")
                .Options);

            Assert.False(context.Database.HasPendingModelChanges(),
                "O modelo mudou sem migration. Rode: dotnet ef migrations add <Nome> --project ClinicaMaisSaude.Infrastructure --startup-project ClinicaMaisSaude.API");
        }

        [FactSqlServer]
        public void Todas_as_migrations_rodam_num_banco_vazio()
        {
            using var banco = new BancoSqlServerTeste();

            Assert.Empty(banco.Context.Database.GetPendingMigrations());
            Assert.NotEmpty(banco.Context.Database.GetAppliedMigrations());
        }
    }
}
