using System.Reflection;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using RestAPIFurb.Aplicacao.Comum;
using RestAPIFurb.Aplicacao.Equipamento.Dto;
using RestAPIFurb.Aplicacao.Equipamento.Requisicoes;
using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Api.Configuracoes;

public static class ConfiguracaoSwagger
{
    public const string NomeDocumento = "v1";

    public const string EsquemaSeguranca = "Bearer";

    public static IServiceCollection AdicionarDocumentacaoSwagger(this IServiceCollection servicos)
    {
        servicos.AddEndpointsApiExplorer();

        servicos.AddSwaggerGen(opcoes =>
        {
            opcoes.SwaggerDoc(NomeDocumento, new OpenApiInfo
            {
                Title = "RestAPIFurb",
                Version = "v1",
            });

            IncluirComentariosXml(opcoes, Assembly.GetExecutingAssembly().GetName().Name);
            IncluirComentariosXml(opcoes, typeof(EquipamentoDto).Assembly.GetName().Name);

            // Sem estes mapeamentos, o Swagger descreveria Opcional<T> como um objeto
            // com as propriedades "definido" e "valor", que nao e o que o cliente
            // realmente envia. Aqui o schema volta a ser o tipo interno.
            opcoes.MapType<Opcional<string?>>(() => new OpenApiSchema
            {
                Type = "string",
                Nullable = true,

                // Os limites vem das mesmas constantes usadas pela entidade e pela
                // coluna: como o MapType substitui o schema inteiro, eles precisam ser
                // informados aqui para nao desaparecerem da documentacao.
                MinLength = Equipamento.TamanhoMinimoNome,
                MaxLength = Equipamento.TamanhoMaximoNome,
                Example = new OpenApiString("Notebook Dell G15"),
                Description = "Quando ausente, o nome atual e mantido. Enviar null resulta em HTTP 400.",
            });

            opcoes.MapType<Opcional<AtualizarTipoEquipamentoRequisicao?>>(() => new OpenApiSchema
            {
                Type = "object",
                Nullable = true,
                Description = "Quando ausente, o tipo atual e mantido. Enviar null resulta em HTTP 400.",
                Properties = new Dictionary<string, OpenApiSchema>
                {
                    ["id"] = new() { Type = "integer", Format = "int32", Nullable = true, Example = new OpenApiInteger(3) },
                    ["nome"] = new() { Type = "string", Nullable = true, Example = new OpenApiString("Impressora") },
                },
            });

            // Requisito 4: botao Authorize funcionando na UI.
            opcoes.AddSecurityDefinition(EsquemaSeguranca, new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Informe apenas o token JWT (o prefixo 'Bearer' e adicionado automaticamente).",
            });

            opcoes.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = EsquemaSeguranca,
                        },
                    },
                    Array.Empty<string>()
                },
            });

            // Faz o Swagger respeitar a anulabilidade das propriedades (C# nullable),
            // marcando corretamente o que e obrigatorio no schema.
            opcoes.SupportNonNullableReferenceTypes();
        });

        return servicos;
    }

    private static void IncluirComentariosXml(
        Swashbuckle.AspNetCore.SwaggerGen.SwaggerGenOptions opcoes,
        string? nomeAssembly)
    {
        if (string.IsNullOrWhiteSpace(nomeAssembly))
        {
            return;
        }

        var caminho = Path.Combine(AppContext.BaseDirectory, $"{nomeAssembly}.xml");

        // O arquivo so existe porque o csproj define GenerateDocumentationFile.
        // A verificacao evita quebrar a inicializacao em um publish sem o XML.
        if (File.Exists(caminho))
        {
            opcoes.IncludeXmlComments(caminho, includeControllerXmlComments: true);
        }
    }
}
