using System;
using System.Threading;
using System.Threading.Tasks;
using ClinicaMaisSaude.Infrastructure.Data;
using ClinicaMaisSaude.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ClinicaMaisSaude.Infrastructure.Tests.Services
{
    // Relatórios são as consultas mais pesadas: se o usuário fecha a tela, a consulta para no banco.
    public class DashboardServiceCancelamentoTests
    {
        private static DashboardService Servico() =>
            new(new ClinicaDbContext(new DbContextOptionsBuilder<ClinicaDbContext>()
                .UseInMemoryDatabase($"dashboard-{Guid.NewGuid()}")
                .Options));

        [Fact]
        public async Task Estatisticas_param_quando_a_requisicao_e_cancelada()
        {
            var cancelado = new CancellationToken(canceled: true);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                Servico().ObterEstatisticasAsync(DateTime.Today.AddDays(-30), DateTime.Today, null, isAdmin: true,
                    cancellationToken: cancelado));
        }

        [Fact]
        public async Task Exportacao_em_pdf_para_quando_a_requisicao_e_cancelada()
        {
            var cancelado = new CancellationToken(canceled: true);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                Servico().GerarPdfAsync(DateTime.Today.AddDays(-30), DateTime.Today, cancellationToken: cancelado));
        }
    }
}
