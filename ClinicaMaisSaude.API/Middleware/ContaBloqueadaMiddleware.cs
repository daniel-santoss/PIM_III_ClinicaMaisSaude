using ClinicaMaisSaude.Domain.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ClinicaMaisSaude.API.Middleware
{
    /// <summary>
    /// Barra, a cada requisição autenticada, a conta que foi bloqueada, banida ou desativada depois do login.
    /// Sem isso, o JWT ainda válido (até 15 min) continuaria funcionando. Roda entre UseAuthentication e
    /// UseAuthorization e responde 403 no formato de erro padrão da API.
    /// </summary>
    public class ContaBloqueadaMiddleware
    {
        public const string Mensagem = "Sua conta está bloqueada.";

        private readonly RequestDelegate _next;

        public ContaBloqueadaMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IUsuarioRepository usuarios, IProblemDetailsService problemas)
        {
            var id = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (context.User.Identity?.IsAuthenticated == true
                && Guid.TryParse(id, out var usuarioId)
                && !await usuarios.ContaLiberadaAsync(usuarioId, context.RequestAborted))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await problemas.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context,
                    ProblemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status403Forbidden,
                        Title = "Acesso negado",
                        Detail = Mensagem,
                    },
                });
                return;
            }

            await _next(context);
        }
    }
}
