using ClinicaMaisSaude.Application.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ClinicaMaisSaude.API.Middleware
{
    /// <summary>
    /// Captura qualquer exceção não tratada e a transforma em erro no formato padrão da API
    /// (ver ErroPadrao e docs/adr/0006), com o status HTTP correto. Só o 500 não mapeado usa um
    /// texto genérico, para nunca vazar detalhe interno; os demais mostram a mensagem da exceção
    /// (inclusive o prefixo "PERMANENT_BAN:", que o front interpreta).
    /// </summary>
    public class GlobalExceptionHandler : IExceptionHandler
    {
        /// <summary>Status usado (convenção do nginx) quando o cliente fecha a conexão antes da resposta.</summary>
        public const int StatusClienteDesistiu = 499;

        private readonly ILogger<GlobalExceptionHandler> _logger;
        private readonly IProblemDetailsService _problemas;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemas)
        {
            _logger = logger;
            _problemas = problemas;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            // O cliente desistiu (fechou a tela, cancelou o download): a consulta foi interrompida de
            // propósito. Não é erro do sistema e não há para quem responder.
            if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
            {
                _logger.LogInformation("Requisição cancelada pelo cliente.");
                httpContext.Response.StatusCode = StatusClienteDesistiu;
                return true;
            }

            var (status, title, detail) = Mapear(exception);

            if (status >= 500)
                _logger.LogError(exception, "Erro não tratado: {Message}", exception.Message);
            else
                _logger.LogWarning("{ExceptionType}: {Message}", exception.GetType().Name, exception.Message);

            httpContext.Response.StatusCode = status;
            return await _problemas.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = new ProblemDetails
                {
                    Status = status,
                    Title = title,
                    Detail = detail ?? ErroPadrao.TextoPadrao(status).Detalhe,
                },
            });
        }

        // O terceiro item é o detalhe seguro exibido ao usuário; null significa "usar o texto genérico"
        // (reservado ao 500 não mapeado, para não vazar detalhe interno).
        public static (int Status, string Title, string? Detail) Mapear(Exception exception) => exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Recurso não encontrado", exception.Message),
            ValidationException => (StatusCodes.Status400BadRequest, "Requisição inválida", exception.Message),
            BusinessRuleException => (StatusCodes.Status400BadRequest, "Regra de negócio violada", exception.Message),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Acesso negado", exception.Message),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Não autorizado", exception.Message),
            ConflictException => (StatusCodes.Status409Conflict, "Conflito de concorrência", exception.Message),
            RateLimitExceededException => (StatusCodes.Status429TooManyRequests, "Limite de requisições excedido", exception.Message),
            ServiceUnavailableException => (StatusCodes.Status503ServiceUnavailable, "Serviço indisponível", exception.Message),

            // Falha de conexão com o banco (ex.: LocalDB instável no dev) chega como SqlException CRUA.
            // Mensagem fixa e segura (não expõe SqlException.Message, que traz servidor/rede internos).
            // Violações de constraint chegam como DbUpdateException e permanecem 500 (sinalizam bug real).
            SqlException => (StatusCodes.Status503ServiceUnavailable, "Banco de dados indisponível",
                "Banco de dados temporariamente indisponível. Tente novamente em instantes."),

            // Exceções de framework já lançadas no código atual, mapeadas para bons status
            // enquanto os demais services não migram para as exceções tipadas.
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Recurso não encontrado", exception.Message),
            ArgumentException => (StatusCodes.Status400BadRequest, "Requisição inválida", exception.Message),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Não autorizado", exception.Message),

            _ => (StatusCodes.Status500InternalServerError, "Erro interno", null)
        };
    }
}
