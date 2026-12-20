using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace ClinicaMaisSaude.API.Middleware
{
    /// <summary>
    /// Cabeçalhos de segurança em todas as respostas da API. A API só devolve JSON, então a política
    /// pode ser a mais fechada: nada de scripts, nada de iframe, nada de adivinhar o tipo do conteúdo.
    /// O HSTS fica com o UseHsts() do Program.cs (só fora de Development).
    /// Os cabeçalhos entram no OnStarting para valer também nas respostas de erro: o UseExceptionHandler
    /// limpa os cabeçalhos antes de escrever o ProblemDetails.
    /// </summary>
    public class CabecalhosSegurancaMiddleware
    {
        // O Swagger UI (só em Development) é uma página com scripts e estilos próprios.
        private const string CspApi = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

        private readonly RequestDelegate _next;

        public CabecalhosSegurancaMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public Task InvokeAsync(HttpContext context)
        {
            context.Response.OnStarting(() =>
            {
                Aplicar(context.Request.Path, context.Response.Headers);
                return Task.CompletedTask;
            });
            return _next(context);
        }

        public static void Aplicar(PathString caminho, IHeaderDictionary cabecalhos)
        {
            cabecalhos["X-Content-Type-Options"] = "nosniff";
            cabecalhos["X-Frame-Options"] = "DENY";
            cabecalhos["Referrer-Policy"] = "no-referrer";
            cabecalhos["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

            if (!caminho.StartsWithSegments("/swagger"))
                cabecalhos["Content-Security-Policy"] = CspApi;
        }
    }
}
