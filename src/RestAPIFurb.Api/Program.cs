using System.Text.Json;
using RestAPIFurb.Api.Configuracoes;
using RestAPIFurb.Api.Inicializacao;
using RestAPIFurb.Api.Middlewares;
using RestAPIFurb.Aplicacao.Comum;

// ---------------------------------------------------------------------------
// RestAPIFurb - prova de suficiencia de Programacao Web II (FURB, 2026/2).
//
// Este arquivo e a composicao da aplicacao: registra os servicos no container e
// monta o pipeline HTTP. Nenhuma regra de negocio mora aqui.
//
// URL base exigida pelo enunciado: http://localhost:8080/RestAPIFurb/
// Swagger UI:                      http://localhost:8080/RestAPIFurb/swagger
// ---------------------------------------------------------------------------

// Nome da politica de CORS liberada apenas em desenvolvimento.
const string PoliticaCorsDesenvolvimento = "desenvolvimento";

// Prefixo de caminho exigido pelo enunciado.
const string CaminhoBase = "/RestAPIFurb";

var construtor = WebApplication.CreateBuilder(args);

// =========================== SERVICOS ======================================

construtor.Services
          .AddControllers()
          .AddJsonOptions(opcoes =>
          {
              // Contrato do enunciado em camelCase: "tipoEquipamentoId", "expiraEm"...
              opcoes.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;

              // Ensina o serializador a lidar com Opcional<T>, base do PUT parcial.
              opcoes.JsonSerializerOptions.Converters.Add(new OpcionalJsonConverterFactory());
          });

// 400 automatico do [ApiController] no mesmo formato ProblemDetails dos outros erros.
construtor.Services.AdicionarRespostaDeValidacaoPadronizada();

// Contexto do EF Core, repositorios (DAO), casos de uso e seguranca.
construtor.Services.AdicionarInjecaoDependencia(construtor.Configuration);

// Requisito 3: autenticacao por token JWT + autorizacao por perfil.
construtor.Services.AdicionarAutenticacaoJwt(construtor.Configuration);

// Requisito 4: documentacao OpenAPI/Swagger.
construtor.Services.AdicionarDocumentacaoSwagger();

construtor.Services.AddCors(opcoes =>
    opcoes.AddPolicy(PoliticaCorsDesenvolvimento, politica =>
        politica.AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader()));

var app = construtor.Build();

// =========================== PIPELINE ======================================

// Prefixo exigido pelo enunciado. Precisa vir antes do roteamento: e ele que
// remove "/RestAPIFurb" do caminho antes das rotas serem comparadas.
app.UsePathBase(CaminhoBase);

// Primeiro middleware efetivo: qualquer excecao levantada adiante e convertida
// aqui em ProblemDetails com o status correto.
app.UseMiddleware<MiddlewareTratamentoExcecoes>();

// UseRouting e chamado explicitamente (e nao deixado para a insercao automatica do
// WebApplication) para garantir que o roteamento aconteca depois do UsePathBase.
app.UseRouting();

if (app.Environment.IsDevelopment())
{
    app.UseCors(PoliticaCorsDesenvolvimento);
}

// Swagger fica habilitado em todos os ambientes de proposito: a URL sera aberta
// diretamente durante a arguicao.
app.UseSwagger(opcoes => opcoes.RouteTemplate = "swagger/{documentName}/swagger.json");
app.UseSwaggerUI(opcoes =>
{
    // Caminho RELATIVO para continuar funcionando sob o path base.
    opcoes.SwaggerEndpoint($"{ConfiguracaoSwagger.NomeDocumento}/swagger.json", "RestAPIFurb v1");
    opcoes.RoutePrefix = "swagger";
    opcoes.DocumentTitle = "RestAPIFurb - Programacao Web II";
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Cria/migra o schema pelo ORM e aplica a carga inicial do enunciado.
await InicializadorBancoDados.ExecutarAsync(app.Services);

app.Run();

public partial class Program
{
}
