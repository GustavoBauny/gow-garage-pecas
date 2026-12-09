// =============================================================================
// Bônus integração (INTEGRACAO.md) — Peças chamando os outros módulos.
//
// Tudo passa pelo OutrosModulos (Plataforma/): URL de Servicos__<Modulo>,
// timeout de 3 s, repassa o token do usuário e NUNCA lança exceção.
// Regra 5: se o outro módulo estiver fora, respondemos 200 com "aviso".
// =============================================================================
using System.Text.Json;
using Api.Plataforma;

namespace Api.Integracao;

public static class IntegracaoEndpoints
{
    private static readonly string[] Modulos = ["servicos", "orcamentos", "financeiro"];

    public static void MapIntegracao(this WebApplication app)
    {
        var integracao = app.MapGroup("/api/integracao").WithTags("Integração");

        // GET /api/integracao/modulos -> /healthz de cada outro módulo, em paralelo
        integracao.MapGet("/modulos", async (OutrosModulos outros) =>
        {
            var respostas = await Task.WhenAll(Modulos.Select(async modulo =>
            {
                var r = await outros.GetAsync<JsonElement?>(modulo, "healthz");
                return new { modulo, ok = r.Ok, aviso = r.Aviso };
            }));
            return Results.Ok(respostas);
        });

        // GET /api/integracao/servicos?busca=oleo -> serviços de mão de obra no módulo Serviços
        integracao.MapGet("/servicos", async (string? busca, OutrosModulos outros) =>
        {
            var r = await outros.GetAsync<JsonElement?>("servicos",
                $"api/servicos?busca={Uri.EscapeDataString(busca ?? "")}");

            JsonElement? itens = null;
            if (r.Ok && r.Dados is { ValueKind: JsonValueKind.Object } dados
                      && dados.TryGetProperty("itens", out var lista))
                itens = lista;

            return itens is not null
                ? Results.Ok(new { itens, aviso = (string?)null })
                : Results.Ok(new
                {
                    itens = Array.Empty<object>(),
                    aviso = $"Serviços indisponível — {r.Aviso ?? "resposta sem 'itens'"}",
                });
        });
    }
}
