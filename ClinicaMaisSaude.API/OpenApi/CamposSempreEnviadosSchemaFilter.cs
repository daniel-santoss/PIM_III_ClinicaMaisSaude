using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Collections;
using System.Reflection;
using System.Text.Json.Serialization;

namespace ClinicaMaisSaude.API.OpenApi
{
    /// <summary>
    /// Marca como obrigatórios ("required") os campos que a API sempre envia nas respostas (docs/adr/0013).
    /// Sem isso, o openapi.json não diz que o campo vem sempre, e os tipos TypeScript gerados saem todos
    /// opcionais (<c>nome?: string</c>), o que esconde do front um campo que sumiu do back.
    /// <list type="bullet">
    /// <item>Campos com <c>[JsonIgnore(Condition = WhenWritingNull)]</c> continuam opcionais: podem não vir.</item>
    /// <item>Tipos usados como corpo de requisição (e os tipos dentro deles) ficam como estão: lá quem
    /// pode omitir o campo é o cliente.</item>
    /// <item>"Obrigatório" diz que a chave vem no JSON; se o valor pode ser null é outra informação
    /// (<c>nullable</c>), que o Swashbuckle já preenche.</item>
    /// </list>
    /// </summary>
    public sealed class CamposSempreEnviadosSchemaFilter : ISchemaFilter
    {
        private static readonly Lazy<HashSet<Type>> TiposDeRequisicao = new(MapearTiposDeRequisicao);

        public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
        {
            if (schema is not OpenApiSchema objeto || objeto.Properties is not { Count: > 0 } propriedades)
                return;
            if (TiposDeRequisicao.Value.Contains(context.Type))
                return;

            foreach (var propriedade in context.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (PodeSerOmitida(propriedade))
                    continue;

                var nome = NomeNoJson(propriedade);
                var chave = propriedades.Keys.FirstOrDefault(k => string.Equals(k, nome, StringComparison.OrdinalIgnoreCase));
                if (chave != null)
                    (objeto.Required ??= new HashSet<string>()).Add(chave);
            }
        }

        private static bool PodeSerOmitida(PropertyInfo propriedade) =>
            propriedade.GetCustomAttribute<JsonIgnoreAttribute>() is { } ignorar && ignorar.Condition != JsonIgnoreCondition.Never;

        private static string NomeNoJson(PropertyInfo propriedade) =>
            propriedade.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? propriedade.Name;

        // Tipos que chegam no corpo de alguma ação ([FromBody]) e todos os tipos das propriedades deles.
        private static HashSet<Type> MapearTiposDeRequisicao()
        {
            var corpos = typeof(CamposSempreEnviadosSchemaFilter).Assembly.GetTypes()
                .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .SelectMany(m => m.GetParameters())
                .Where(p => p.GetCustomAttribute<FromBodyAttribute>() != null)
                .Select(p => p.ParameterType);

            var tipos = new HashSet<Type>();
            foreach (var tipo in corpos)
                Visitar(tipo, tipos);
            return tipos;
        }

        private static void Visitar(Type tipo, HashSet<Type> tipos)
        {
            tipo = Nullable.GetUnderlyingType(tipo) ?? tipo;
            if (tipo.IsPrimitive || tipo.IsEnum || tipo == typeof(string) || tipo.Namespace?.StartsWith("System") == true && !tipo.IsGenericType)
                return;

            if (tipo.IsArray)
            {
                Visitar(tipo.GetElementType()!, tipos);
                return;
            }
            if (tipo.IsGenericType && typeof(IEnumerable).IsAssignableFrom(tipo))
            {
                foreach (var argumento in tipo.GetGenericArguments())
                    Visitar(argumento, tipos);
                return;
            }
            if (!tipos.Add(tipo))
                return;

            foreach (var propriedade in tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                Visitar(propriedade.PropertyType, tipos);
        }
    }
}
