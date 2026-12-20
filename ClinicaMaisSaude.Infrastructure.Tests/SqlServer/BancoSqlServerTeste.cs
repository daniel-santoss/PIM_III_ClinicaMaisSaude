using System;
using System.Runtime.InteropServices;
using ClinicaMaisSaude.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ClinicaMaisSaude.Infrastructure.Tests.SqlServer
{
    /// <summary>
    /// Banco SQL Server de verdade para os testes que o EF InMemory não consegue rodar
    /// (ExecuteDelete, constraints, índices únicos) e para provar que as migrations rodam do zero.
    /// Conexão: variável de ambiente TESTES_SQLSERVER; sem ela, o LocalDB no Windows.
    /// Cada instância cria um banco descartável com nome único, aplica as migrations e o apaga no Dispose.
    /// </summary>
    public sealed class BancoSqlServerTeste : IDisposable
    {
        private const string VariavelConexao = "TESTES_SQLSERVER";
        private const string LocalDb = @"Server=(localdb)\mssqllocaldb;Integrated Security=true;TrustServerCertificate=true";

        public ClinicaDbContext Context { get; }

        public BancoSqlServerTeste()
        {
            var servidor = ConexaoDoServidor()
                ?? throw new InvalidOperationException($"Defina {VariavelConexao} para rodar os testes com SQL Server.");
            var conexao = $"{servidor};Database=ClinicaTestes_{Guid.NewGuid():N}";

            Context = new ClinicaDbContext(new DbContextOptionsBuilder<ClinicaDbContext>().UseSqlServer(conexao).Options);
            // As mesmas migrations que montam o banco de verdade, aplicadas do zero.
            Context.Database.Migrate();
        }

        /// <summary>Servidor configurado, ou null quando não há SQL Server disponível (o teste é pulado).</summary>
        public static string? ConexaoDoServidor()
        {
            var configurada = Environment.GetEnvironmentVariable(VariavelConexao);
            if (!string.IsNullOrWhiteSpace(configurada)) return configurada;
            return RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? LocalDb : null;
        }

        public void Dispose()
        {
            Context.Database.EnsureDeleted();
            Context.Dispose();
        }
    }

    /// <summary>
    /// [Fact] que precisa de SQL Server (LocalDB no Windows ou TESTES_SQLSERVER). Fora da CI, sem banco,
    /// o teste é pulado. Na CI (variável CI=true, definida pelo GitHub Actions) ele nunca é pulado: se o
    /// banco não estiver configurado, falha, para o problema não passar despercebido.
    /// </summary>
    public sealed class FactSqlServerAttribute : FactAttribute
    {
        public FactSqlServerAttribute()
        {
            var naCi = string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase);
            if (BancoSqlServerTeste.ConexaoDoServidor() == null && !naCi)
                Skip = "Sem SQL Server: defina TESTES_SQLSERVER (no Windows, usa o LocalDB).";
        }
    }
}
