using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Linq;

namespace ClinicaMaisSaude.API.Middleware
{
    /// <summary>
    /// Formato único de erro da API (ver docs/adr/0006): todo erro sai como application/problem+json
    /// (RFC 9457) com title, status, detail, traceId e "message". O "message" repete o detail porque é o
    /// campo que o portal e o app leem. Erros de validação trazem também "errors" (campo → mensagens).
    ///
    /// Esta customização roda para TODA resposta de erro escrita pelo IProblemDetailsService:
    /// exceções (GlobalExceptionHandler), validação do [ApiController], 401/403/404/429 sem corpo
    /// (UseStatusCodePages) e a conta bloqueada (ContaBloqueadaMiddleware).
    /// </summary>
    public static class ErroPadrao
    {
        public static void Customizar(ProblemDetailsContext contexto)
        {
            var problema = contexto.ProblemDetails;
            var status = problema.Status ?? contexto.HttpContext.Response.StatusCode;
            problema.Status = status;

            if (problema is HttpValidationProblemDetails validacao)
            {
                // Validação de entrada: o título padrão do ASP.NET vem em inglês.
                problema.Title = "Requisição inválida";
                problema.Detail ??= string.Join(" ", validacao.Errors.SelectMany(e => e.Value).Distinct());
            }
            else if (problema.Detail == null)
            {
                // Respostas que o framework gera sem texto (401, 403, 404, 429...).
                var (titulo, detalhe) = TextoPadrao(status);
                problema.Title = titulo;
                problema.Detail = detalhe;
            }

            problema.Extensions["message"] = problema.Detail;
            if (!problema.Extensions.ContainsKey("traceId"))
                problema.Extensions["traceId"] = Activity.Current?.Id ?? contexto.HttpContext.TraceIdentifier;
        }

        public static (string Titulo, string Detalhe) TextoPadrao(int status) => status switch
        {
            StatusCodes.Status400BadRequest => ("Requisição inválida", "A requisição tem dados inválidos."),
            StatusCodes.Status401Unauthorized => ("Não autorizado", "Você precisa entrar na sua conta para continuar."),
            StatusCodes.Status403Forbidden => ("Acesso negado", "Você não tem permissão para esta ação."),
            StatusCodes.Status404NotFound => ("Recurso não encontrado", "O endereço ou o registro pedido não existe."),
            StatusCodes.Status405MethodNotAllowed => ("Método não permitido", "Esta operação não é aceita neste endereço."),
            StatusCodes.Status415UnsupportedMediaType => ("Formato não suportado", "O formato dos dados enviados não é aceito."),
            StatusCodes.Status429TooManyRequests => ("Limite de requisições excedido", "Muitas tentativas seguidas. Aguarde um minuto e tente de novo."),
            >= 500 => ("Erro interno", "Ocorreu um erro interno. Tente novamente em instantes."),
            _ => ("Erro", "Não foi possível concluir a requisição."),
        };
    }
}
