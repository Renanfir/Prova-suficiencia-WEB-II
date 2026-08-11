# Decisões de implementação — RestAPIFurb

> Prova de suficiência de **Programação Web II** (FURB — CCEN / Departamento de Sistemas e Computação, 2026/2).
> Documento exigido pela especificação: *"gere `docs/DECISOES.md` listando cada decisão tomada e a justificativa em uma linha"*.

A especificação da prova determina que, onde houver mais de um caminho tecnicamente correto, o caminho escolhido seja registrado por escrito junto com o motivo da escolha. Este arquivo é esse registro. Cada linha das tabelas abaixo descreve **uma** decisão de implementação, a razão de ela ter sido tomada e o arquivo onde a escolha pode ser verificada no código-fonte — nada aqui é declaração de intenção, tudo já está implementado e é conferível.

O documento também tem função prática na **arguição oral**: como a nota só é validada com o código explicado linha a linha, ele funciona como índice de perguntas prováveis ("por que 200 e não 204 no DELETE?", "por que `Opcional<T>` e não `string?`", "por que `MigrateAsync` no Postgres e `EnsureCreatedAsync` nos testes?"). Todos os caminhos citados são relativos à raiz do repositório, e a seção final isola os quatro pontos em que o texto do enunciado prevaleceu deliberadamente sobre a convenção REST mais comum.

---

## 1. Stack e ferramentas

| Decisão | Justificativa (uma linha) | Onde ver no código |
|---|---|---|
| `TargetFramework` mantido em `net8.0` mesmo com SDK 10.0.302 na máquina | O SDK 10 compila para `net8.0` e o runtime 8.0.29 está instalado, então subir a versão contrariaria a stack obrigatória sem nenhum ganho. | `Directory.Build.props` (linha 9) |
| Arquivo de solução no formato clássico `.sln` em vez do `.slnx` gerado por padrão pelo SDK 10 | O formato clássico abre em versões mais antigas do Visual Studio, que é o ambiente provável da avaliação. | `RestAPIFurb.sln` (cabeçalho `Format Version 12.00`) |
| `Swashbuckle.AspNetCore` fixado em **6.9.0** | Essa linha usa `Microsoft.OpenApi` 1.6, ou seja, a mesma API dos trechos de código que o enunciado apresenta — o código do enunciado compila sem adaptação. | `src/RestAPIFurb.Api/RestAPIFurb.Api.csproj` (linha 15) |
| `System.IdentityModel.Tokens.Jwt` fixado em **7.7.3** | É exatamente a versão que o `JwtBearer` 8.0.29 traz como dependência transitiva, evitando conflito de versões de assembly em tempo de execução. | `src/RestAPIFurb.Infraestrutura/RestAPIFurb.Infraestrutura.csproj` (linha 21) |
| `Directory.Build.props` centralizando `TargetFramework`, `Nullable`, `ImplicitUsings` e `GenerateDocumentationFile` | Uma única fonte de verdade para os cinco projetos da solução evita divergência silenciosa de framework ou de nullability entre camadas. | `Directory.Build.props` (linhas 8–19) |
| Porta **5433** como padrão nos dois caminhos de execução (PostgreSQL local no `appsettings.json` e porta publicada pelo `docker-compose.yml`), com a string de conexão sobrescrevível por variável de ambiente | A mesma porta nas duas formas de rodar faz uma única string de conexão servir para ambas; e se até a 5433 estiver ocupada na máquina da avaliação, basta definir `ConnectionStrings__PostgreSql` — não é preciso editar código. | `src/RestAPIFurb.Api/appsettings.json` (linha 10); `docker-compose.yml` (linhas 14–21); `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoInjecaoDependencia.cs` (linhas 30–34) |

---

## 2. Contrato da API e status HTTP

| Decisão | Justificativa (uma linha) | Onde ver no código |
|---|---|---|
| `DELETE` responde **200 OK**, não 204 No Content | O enunciado especifica um corpo de resposta (`{"success":{"text":"equipamento removido"}}`) e 204, por definição, não pode ter corpo. | `src/RestAPIFurb.Api/Controllers/EquipamentosController.cs` (`Remover`, linhas 148–159, com o `LidarComRetornoDelete(...)` na linha 157); `src/RestAPIFurb.Api/Comum/AcoesBase.cs` (`LidarComRetornoDelete` responde `Ok(valor)`, e o `summary` do método registra o motivo); `src/RestAPIFurb.Aplicacao/Comum/Dto/MensagemSucessoDto.cs` (as constantes `TextoEquipamentoRemovido` e `TextoTipoRemovido`) |
| Criação do tipo `Opcional<T>` + `OpcionalJsonConverterFactory` | É o que distingue "campo ausente" (mantém o valor atual) de "campo enviado como `null`" (tentativa de remoção, proibida) no PUT parcial — um `string?` colapsaria os dois casos. | `src/RestAPIFurb.Aplicacao/Comum/Opcional.cs`; `src/RestAPIFurb.Aplicacao/Comum/OpcionalJsonConverterFactory.cs` (linhas 35–45); registro em `src/RestAPIFurb.Api/Program.cs` (linha 35) |
| Rota adicional `{id}` sem restrição de tipo, oculta no Swagger, devolvendo **400** para identificador não numérico | Sem ela o roteamento devolveria 404 para `/equipamentos/abc`, confundindo "recurso inexistente" com "requisição mal formada". | `src/RestAPIFurb.Api/Controllers/EquipamentosController.cs` (`IdentificadorNaoNumerico`, linhas 166–176, com `[ApiExplorerSettings(IgnoreApi = true)]` na linha 170) |
| `app.UseRouting()` chamado explicitamente **depois** de `app.UsePathBase()` | Garante que o prefixo `/RestAPIFurb` já tenha sido removido do caminho antes da comparação das rotas dos controllers. | `src/RestAPIFurb.Api/Program.cs` (linhas 62–70) |
| Chaves do dicionário `errors` normalizadas para camelCase, removendo o prefixo `$.` do System.Text.Json | Mantém a resposta de validação coerente com a política de serialização camelCase do restante da API. | `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoValidacaoModelo.cs` (`NormalizarChave`, linhas 92–115) |
| Serviços adicionais, permitidos pelo item 7 do enunciado: `/tipos` (GET, GET/{id}, POST, DELETE), `/auth` (registrar, login, eu, usuarios/{id}) e `/saude` | Tornam demonstráveis o 409 por integridade referencial, o 403 por perfil e a emissão/consumo do token, sem depender de dados criados na hora. | `src/RestAPIFurb.Api/Controllers/TiposEquipamentoController.cs`; `src/RestAPIFurb.Api/Controllers/AutenticacaoController.cs`; `src/RestAPIFurb.Api/Controllers/SaudeController.cs` |

---

## 3. Modelagem e persistência

| Decisão | Justificativa (uma linha) | Onde ver no código |
|---|---|---|
| O tipo 2 do seed mantém o nome **"audiovisual"** em minúsculas | É exatamente como o nome aparece no PDF do enunciado, e o JSON do `GET /equipamentos` precisa bater 1:1 com o esperado. | `src/RestAPIFurb.Api/Inicializacao/InicializadorBancoDados.cs` (linhas 76–80) |
| O seed insere os três equipamentos com **um `SaveChanges` cada**, sem informar chaves explícitas | Garante a geração dos ids 1, 2 e 3 na ordem do enunciado, de modo que o `POST` de exemplo ("Imp HP") receba o id 4. | `src/RestAPIFurb.Api/Inicializacao/InicializadorBancoDados.cs` (linhas 85–90 e `InserirEquipamentoAsync`, linhas 93–101) |
| O `setval` das sequences foi mantido como salvaguarda idempotente, executado apenas no Npgsql | Protege contra a armadilha clássica do PostgreSQL caso uma carga futura insira ids explícitos e dessincronize a sequence de identity. | `src/RestAPIFurb.Api/Inicializacao/InicializadorBancoDados.cs` (`SincronizarSequenciasAsync`, linhas 137–163) |
| Schema criado com `Database.MigrateAsync()` no PostgreSQL e com `EnsureCreatedAsync()` quando o provider não é Npgsql | Migrations são artefatos específicos do provider: as geradas para Npgsql (`timestamptz`, identity) não executariam no SQLite in-memory dos testes. | `src/RestAPIFurb.Api/Inicializacao/InicializadorBancoDados.cs` (`CriarEsquemaAsync`, linhas 47–62) |
| Índice composto `ix_equipamentos_nome_tipo` | Acelera a checagem de duplicidade nome+tipo e documenta a regra dentro do próprio schema gerado pelo ORM. | `src/RestAPIFurb.Infraestrutura/Configuracoes/EquipamentoConfiguracao.cs` (linhas 55–58) |
| Check constraint `ck_usuarios_perfil` no banco | Replica na terceira camada a validação de perfil que já existe no DTO (`[RegularExpression]`) e na entidade, atendendo ao requisito 6 de ponta a ponta. | `src/RestAPIFurb.Infraestrutura/Configuracoes/UsuarioConfiguracao.cs` (linhas 19–23) |
| `IUnidadeDeTrabalho` expõe apenas `SalvarAlteracoesAsync` | O `SaveChangesAsync` do EF Core já envolve todos os comandos pendentes em uma transação implícita, então expor `Begin/Commit/Rollback` seria cerimônia sem efeito. | `src/RestAPIFurb.Dominio/Repositorios/IUnidadeDeTrabalho.cs` (linha 15); `src/RestAPIFurb.Infraestrutura/Repositorios/UnidadeDeTrabalho.cs` (linhas 21–22) |

---

## 4. Segurança

| Decisão | Justificativa (uma linha) | Onde ver no código |
|---|---|---|
| `MapInboundClaims = false` com `NameClaimType` e `RoleClaimType` explícitos (`unique_name` e `role`) | Faz com que o nome da claim emitida seja o mesmo nome lido na validação, eliminando a fonte clássica de bug em `[Authorize(Roles = ...)]`. | `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoAutenticacao.cs` (linhas 41 e 60–61); `src/RestAPIFurb.Aplicacao/Seguranca/ClaimsJwt.cs` |
| Segundo usuário de seed com perfil **OPERADOR** | Permite demonstrar o 403 do `DELETE` imediatamente, sem precisar cadastrar um usuário durante a arguição. | `src/RestAPIFurb.Api/Inicializacao/InicializadorBancoDados.cs` (linhas 125–132) |
| Requisito de segurança do Swagger registrado **globalmente** com `AddSecurityRequirement`, como no enunciado | Segue o trecho de código da especificação; o cadeado aparece em todos os endpoints da UI, mas a exigência real continua sendo o atributo `[Authorize]` em cada action. | `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoSwagger.cs` (linhas 93–106) |
| Swagger habilitado em **todos** os ambientes, não apenas em `Development` | A URL da documentação será aberta diretamente durante a arguição, possivelmente fora do ambiente de desenvolvimento. | `src/RestAPIFurb.Api/Program.cs` (linhas 77–86) |
| O `Contact` do Swagger traz apenas nome e disciplina, sem e-mail pessoal | O documento OpenAPI é público; não há motivo para expor dado pessoal em uma entrega acadêmica. | `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoSwagger.cs` (linhas 44–47) |

---

## 5. Arquitetura e organização

| Decisão | Justificativa (uma linha) | Onde ver no código |
|---|---|---|
| DTOs de saída como `class` **selada com propriedades `init`** (não `record`), e requisições de entrada como `class` com DataAnnotations | Saída continua imutável depois de construída (é o que `init` garante), mas precisa **herdar** `EntidadeDtoBase` — de onde vem o `Id` que o `AcoesBase` lê para montar o `Location` — e precisa de `[JsonPropertyOrder]` para que o `id` continue sendo o primeiro campo do JSON; um `record` posicional não acomodaria as duas coisas com a mesma clareza. Entrada é `class` porque precisa de setters para o *model binding* e de atributos de validação. | `src/RestAPIFurb.Aplicacao/Equipamento/Dto/EquipamentoDto.cs` e `src/RestAPIFurb.Aplicacao/Comum/Dto/EntidadeDtoBase.cs` vs. `src/RestAPIFurb.Aplicacao/Equipamento/Requisicoes/CriarEquipamentoRequisicao.cs` |
| Mapeamento entidade ⇄ DTO **manual**, sem AutoMapper | Cada conversão pode ser explicada linha a linha na arguição, sem convenção implícita de biblioteca. | `src/RestAPIFurb.Aplicacao/Equipamento/Mapeadores/MapeadorEquipamento.cs`; `.../TipoEquipamento/Mapeadores/MapeadorTipoEquipamento.cs`; `.../Usuario/Mapeadores/MapeadorUsuario.cs` |
| Uma única `RegraDeNegocioException` com a flag `EhConflito` decidindo entre 409 e 400 | Mantém o domínio livre de qualquer referência a HTTP: quem conhece status code é apenas o middleware da camada de API. | `src/RestAPIFurb.Dominio/Excecoes/RegraDeNegocioException.cs` (linha 18); `src/RestAPIFurb.Api/Middlewares/MiddlewareTratamentoExcecoes.cs` (linhas 85–95) |
| `DbUpdateException` traduzida para **409 Conflict** | Cobre violação de índice único e de integridade referencial que escapem da verificação prévia em caso de concorrência entre duas requisições. | `src/RestAPIFurb.Api/Middlewares/MiddlewareTratamentoExcecoes.cs` (linhas 103–112) |
| O scaffold vazio do Visual Studio (template `WeatherForecast`) foi movido para `_scaffold-inicial-visual-studio/` e ignorado pelo git | Preserva o histórico local sem poluir a entrega com código de template que não faz parte do trabalho. | `.gitignore` (linhas 51–53); pasta `_scaffold-inicial-visual-studio/` |

---

## 6. Testes

| Decisão | Justificativa (uma linha) | Onde ver no código |
|---|---|---|
| `FluentAssertions` fixado na versão **6.12.2** | É a última linha sob licença Apache-2.0; a linha 8.x passou a exigir licença comercial, inadequada para uma entrega acadêmica. | `tests/RestAPIFurb.Testes/RestAPIFurb.Testes.csproj` (linha 24) |
| Testes de integração sobre **SQLite in-memory** (provider relacional) em vez do provider InMemory do EF | Sendo relacional, ele continua exercitando restrições de coluna, chaves estrangeiras e índices únicos — o InMemory ignoraria todos. | `tests/RestAPIFurb.Testes/RestAPIFurb.Testes.csproj` (linha 26); suporte no `InicializadorBancoDados` (linhas 47–62) |
| `Program` declarado como `public partial class` ao final do `Program.cs` | Sem isso a classe gerada pelas instruções de nível superior seria interna e o `WebApplicationFactory<Program>` não a alcançaria. | `src/RestAPIFurb.Api/Program.cs` (linhas 98–103) |

---

## 7. Encoding e repositório

| Decisão | Justificativa (uma linha) | Onde ver no código |
|---|---|---|
| Arquivos `.cs` gravados em **UTF-8 com BOM** e **CRLF** | É a exigência explícita da especificação e o padrão que o Visual Studio preserva sem reescrever o arquivo. | `.editorconfig` (linhas 14–16) |
| Conteúdo dos `.cs` restrito a ASCII — comentários e mensagens em português **sem acento** | Elimina por construção qualquer risco de mojibake (`Ã§`, `Ã£`, `ï¿½`) ao abrir o repositório em outra máquina ou editor. | Qualquer arquivo de `src/`, por exemplo `src/RestAPIFurb.Dominio/Entidades/Equipamento.cs` |
| Arquivos `.md` em UTF-8 **com** acentuação normal | Documentação é texto para leitura humana, e nenhum compilador depende dela — a legibilidade vem primeiro. | Este arquivo e os demais de `docs/` |
| `.gitignore` cobre `bin/`, `obj/`, `.vs/`, `appsettings.Production.json` e o scaffold inicial | Mantém o repositório com apenas o que é fonte, sem artefato de compilação nem arquivo de segredo. | `.gitignore` |

---

## 8. Ajustes decididos após a auditoria de conformidade

Antes de fechar a entrega, o projeto passou por uma auditoria que comparou item a item o código com a especificação e por um smoke test executado contra um PostgreSQL real. As decisões abaixo saíram dessa revisão.

| Decisão | Justificativa (uma linha) | Onde ver no código |
|---|---|---|
| Atributo de validação próprio `TamanhoTextoOpcionalAttribute` para o campo `nome` do `PUT` | `[StringLength]` receberia a struct `Opcional<string?>` em vez da string e falharia sempre; com o atributo próprio o `PUT` passa a responder 400 no **mesmo formato** do `POST` (`ValidationProblemDetails` com `errors.nome`) e a restrição volta a aparecer no Swagger. | `src/RestAPIFurb.Aplicacao/Comum/TamanhoTextoOpcionalAttribute.cs`; uso em `src/RestAPIFurb.Aplicacao/Equipamento/Requisicoes/AtualizarEquipamentoRequisicao.cs` |
| Chaves de `errors` descartam o segmento interno `valor` | O validador do MVC percorre a struct `Opcional<T>` e produziria `tipo.valor.id`, vazando um detalhe de implementação no contrato público; agora o cliente recebe `tipo.id`, o caminho que ele realmente enviou. | `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoValidacaoModelo.cs`, método `NormalizarChave` |
| `EquipamentoRepositorio.Atualizar` só chama `DbSet.Update()` quando a entidade está **desanexada** | A instância vem rastreada do `ObterPorIdAsync`; `Update()` incondicional marcaria todo o grafo como `Modified` — inclusive o `TipoEquipamento` carregado pelo `Include` — e o `PUT` emitiria um `UPDATE` inútil em `tipos_equipamento`. | `src/RestAPIFurb.Infraestrutura/Repositorios/EquipamentoRepositorio.cs` |
| `Dockerfile` copia o `Directory.Build.props` antes do `dotnet restore` | O `TargetFramework` existe **somente** nesse arquivo; sem ele o restore dentro da imagem falhava por framework não informado. | `Dockerfile` |
| `[JsonIgnore]` na propriedade calculada `NenhumCampoInformado` | É de uso interno do handler de atualização; sem o atributo ela aparecia no JSON e no schema do Swagger como se fosse um campo de entrada. | `src/RestAPIFurb.Aplicacao/Equipamento/Requisicoes/AtualizarEquipamentoRequisicao.cs` |
| 400 de identificador inválido centralizado em `FabricaProblemas.CriarIdentificadorInvalido` | A mesma checagem `id <= 0` valia para equipamentos, tipos e usuários; centralizar garante uma única mensagem para o mesmo erro nas três rotas. | `src/RestAPIFurb.Api/Comum/FabricaProblemas.cs` |
| Unicidade do nome do tipo garantida na **aplicação** (comparação sem diferenciar caixa) e no banco por índice único **sensível a caixa** | Fechar a regra no banco exigiria índice funcional sobre `lower(nome)` (ou o tipo `citext`), ambos com SQL específico do PostgreSQL, o que enfraqueceria a afirmação "o schema é gerado pelo ORM". A janela que sobra é apenas a de duas requisições simultâneas com grafias de caixa diferente — o índice ainda barra grafias idênticas. | `TipoEquipamentoRepositorio.ObterPorNomeAsync` (comparação) e `TipoEquipamentoConfiguracao.cs` (índice `uk_tipos_equipamento_nome`) |
| `System.IdentityModel.Tokens.Jwt` referenciado na **Infraestrutura**, e não na Aplicação como a tabela de pacotes da especificação sugere | A Aplicação declara os contratos `IGeradorTokenJwt`/`IServicoHashSenha` e a Infraestrutura os implementa: é a inversão de dependência levada a sério, e mantém a Aplicação livre de qualquer pacote de **infraestrutura**. (Depois da migração para o mediador ela passou a ter três `PackageReference`, mas todos são abstrações — `Mediator.Abstractions`, `FluentResults` e `Logging.Abstractions`; o projeto sem nenhum pacote é o **Domínio**. Ver seção 10.) | `src/RestAPIFurb.Infraestrutura/RestAPIFurb.Infraestrutura.csproj`; `src/RestAPIFurb.Aplicacao/RestAPIFurb.Aplicacao.csproj` |
| `Infraestrutura` referencia `Aplicacao` | Consequência direta da decisão acima: a camada externa implementa contratos das camadas internas, exatamente o sentido esperado das dependências. | `src/RestAPIFurb.Infraestrutura/RestAPIFurb.Infraestrutura.csproj` |
| Serviço `api` do compose implementado como `profiles: ["completo"]` em vez de "comentado" | Um serviço comentado não pode ser executado; com profile, `docker compose up -d` continua subindo só o banco e `docker compose --profile completo up -d` sobe banco + API. | `docker-compose.yml` |
| Porta publicada do Postgres parametrizada como `"${PORTA_POSTGRES:-5433}:5432"` | O padrão é a **5433** no host — a mesma porta do PostgreSQL local, mantendo as duas formas de rodar equivalentes (a porta interna do container continua sendo a 5432) — e quem precisar publicar em outra troca com uma variável de ambiente em vez de editar o repositório. A alternativa usual (`docker-compose.override.yml`) **não funciona** para esse caso: o Compose concatena listas de `ports`, então a 5433 continuaria sendo requisitada junto com a nova porta. | `docker-compose.yml` (linha 21) |

---

## 9. Decisões tomadas na preparação da apresentação

As três decisões abaixo são posteriores à auditoria da seção 8 e nasceram do ensaio da própria arguição: como o projeto seria executado no dia e o quanto de comentário o código precisa carregar para ser explicado linha a linha.

| Decisão | Justificativa (uma linha) | Onde ver no código |
|---|---|---|
| **PostgreSQL instalado localmente** como forma primária de execução, com o Docker Compose mantido no repositório como alternativa | A apresentação para a banca acontece sem depender do Docker (um serviço do Windows com inicialização automática é mais previsível do que um container), e o compose continua no repositório atendendo o item de organização do enunciado. | `src/RestAPIFurb.Api/appsettings.json` (linha 10); `docker-compose.yml` (mantido, com o serviço `api` no profile `completo`); seção "Como rodar" do `README.md` |
| **Porta 5433** como padrão do projeto (`appsettings.json` e compose), em vez da 5432 | A 5432 costuma já estar ocupada por outro PostgreSQL da máquina; com a 5433 as duas formas de rodar usam a mesma porta, então a string de conexão serve para ambas sem nenhuma alteração. | `src/RestAPIFurb.Api/appsettings.json` (linha 10); `docker-compose.yml` (linha 21) |
| Banco da aplicação chamado **`prova_suficiencia`** (e não `restapifurb`) | Alinha o repositório ao banco que já existe no ambiente de apresentação; sem isso o cliente gráfico apontaria para um banco e a API criaria outro, mostrando uma árvore vazia no DBeaver durante a arguição. O nome do container (`restapifurb-postgres`) e o path base da API (`/RestAPIFurb`) **não** mudaram — são coisas diferentes do nome do banco. | `src/RestAPIFurb.Api/appsettings.json` (linha 10); `docker-compose.yml` (`POSTGRES_DB` e `healthcheck`) |
| PostgreSQL **18** na instalação local, enquanto o compose continua na imagem `postgres:16-alpine` | O servidor local é o que roda na apresentação e a versão dele acompanha o instalador mais recente; a imagem 16 foi mantida porque é a que o enunciado indica e porque trocá-la invalidaria o volume de dados já existente. O schema é idêntico nas duas: as migrations não usam nada específico de versão. | `docker-compose.yml` (linha 8); seção "Instalação do PostgreSQL local" do `README.md` |
| **Remoção dos blocos `<remarks>`** de todos os arquivos `.cs` (92 blocos em 64 arquivos), mantendo `<summary>`, `<param>`, `<response>`, `<example>`, `<inheritdoc />` e os comentários `//` dentro dos métodos | Decisão do autor por um código mais enxuto para a leitura em banca: o *porquê* de cada trecho continua escrito nos comentários `//`, ao lado da linha que ele explica. O custo consciente é que o campo `description` das operações do Swagger ficou vazio (ele vinha do `<remarks>`), enquanto o `summary` de cada operação, os parâmetros e a descrição de cada status HTTP continuam documentados. Build com `-warnaserror`: 0 avisos; `dotnet test`: 127 testes verdes. | Qualquer arquivo de `src/`, por exemplo `src/RestAPIFurb.Api/Controllers/EquipamentosController.cs`; `docs/swagger.json` (operações com `summary`, sem `description`) |

---

## 10. Alinhamento com a arquitetura do sistema de trabalho (migração para o mediador)

A camada de aplicação foi migrada de **serviço + repositório** (`EquipamentoServico`, `TipoEquipamentoServico`,
`AutenticacaoServico`) para **controller fino → comando/consulta → handler → repositório**, o padrão do
sistema em que o autor trabalha no dia a dia. A migração tinha uma restrição dura: **o contrato HTTP não
podia mudar** — mesmas rotas, mesmos JSONs, mesmo header `Location`, mesmo corpo do `DELETE`, mesmos status
e mesmos `title`/`detail`. Os 127 testes que já existiam continuaram passando **sem que nenhuma asserção
fosse alterada** (só mudaram `using` e nomes de tipo), e outros 7 foram acrescentados sobre os handlers
novos. O que mudou é *quem* decide (um handler por caso de uso, em vez de um serviço com vários métodos) e
*como* o erro chega à camada de API (um `Result` com erro tipado, em vez de uma exceção).

### 10.1 O que foi adotado

| Decisão | Justificativa (uma linha) | Onde ver no código |
|---|---|---|
| Mediador `Mediator` (martinothamar) **3.0.2**, e explicitamente **não** MediatR | Três motivos somados: é o pacote usado no sistema de trabalho que serviu de referência; ele gera o despachante em tempo de **compilação** (*source generator*), então não há reflexão no caminho de execução e um handler faltando é erro de **build**, não exceção no primeiro request; e a licença é **MIT**, enquanto o MediatR passou a exigir licença comercial a partir da versão 12 — inaceitável em uma entrega acadêmica. | `src/RestAPIFurb.Aplicacao/RestAPIFurb.Aplicacao.csproj` (`Mediator.Abstractions`); `src/RestAPIFurb.Api/RestAPIFurb.Api.csproj` (`Mediator.SourceGenerator`, com `PrivateAssets=all` porque é ferramenta de build) |
| O gerador do mediador referenciado na **Api**, não na Aplicação | A Api é o assembly de **composição**: é o único que enxerga, ao mesmo tempo, todos os handlers a registrar. | `src/RestAPIFurb.Api/RestAPIFurb.Api.csproj` |
| `AddMediator` com `Namespace = "RestAPIFurb.Mediador"` e `ServiceLifetime.Scoped` | O namespace nomeia a classe gerada sem colidir com nenhum namespace do projeto; o tempo de vida *Scoped* acompanha o `DbContext` e a unidade de trabalho — um mediador por requisição, como um contexto por requisição. | `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoInjecaoDependencia.cs` (`AdicionarMediador`, linhas 63–78) |
| `FluentResults` **4.0.0** (MIT): erro de negócio virou **valor de retorno** (`Result<TDto>`) | Um 404 ou um 409 são desfechos **previstos** de um caso de uso, não eventos excepcionais: como resultado, eles ficam visíveis na assinatura do handler (`Task<Result<EquipamentoDto>>`), o chamador não pode esquecê-los por descuido e não se paga o custo de `throw` + stack trace no fluxo normal da API. | `src/RestAPIFurb.Aplicacao/Comum/Erros/ErrosDeAplicacao.cs`; qualquer handler, por exemplo `Equipamento/Comandos/ComandoCriarEquipamentoHandler.cs` |
| As **invariantes das entidades continuam lançando exceção** (`RegraDeNegocioException`), e não `Result` | São coisas diferentes: um caso de uso pode *decidir* recusar um pedido, mas uma entidade **não pode** aceitar um estado inválido e seguir existindo — ali a exceção é o mecanismo correto. Além disso, trocar para `Result` obrigaria o Domínio a referenciar `FluentResults`, quebrando a única camada que não tem nenhum `PackageReference`. Consequência assumida: existem **dois** caminhos de erro, e é por isso que o middleware de exceções continua no pipeline ao lado do `AcoesBase`. | `src/RestAPIFurb.Dominio/Entidades/Equipamento.cs` (`AlterarNome`); `src/RestAPIFurb.Dominio/RestAPIFurb.Dominio.csproj` (zero pacotes); `src/RestAPIFurb.Api/Middlewares/MiddlewareTratamentoExcecoes.cs` |
| `AcoesBase` como **ponto único** de tradução `Result` → status HTTP | Com a decisão "qual status para qual erro" em um só lugar, cada action fica com três linhas e **nenhuma** pode divergir do enunciado por descuido — é o guardião dos 25% do requisito 1. O `ObjectResult` com `ContentTypes` explícito preserva o `application/problem+json`, que o `[Produces("application/json")]` da classe sobrescreveria. | `src/RestAPIFurb.Api/Comum/AcoesBase.cs` (método `LidarComFalha`) |
| `AcoesBase` **não** carrega `[Authorize]`; a autorização fica por action | No mesmo recurso o enunciado mistura leitura anônima com escrita protegida, então uma base "privada" transformaria os GETs públicos em 401. O que a base carrega é `[ApiController]` (de onde vem o 400 automático de validação) e `[Produces]`. | `src/RestAPIFurb.Api/Comum/AcoesBase.cs`; `src/RestAPIFurb.Api/Controllers/EquipamentosController.cs` (`[AllowAnonymous]`, `[Authorize]` e `[Authorize(Roles = ...)]` action por action) |
| Dois **pipeline behaviors** registrados como *open generic*, na ordem log → validação | É o exemplo mais direto de responsabilidade transversal: nenhum handler tem uma linha de log ou de validação de formato, e ainda assim todos são registrados e validados. A ordem de registro é a ordem de execução (do mais externo para o mais interno), então o log envolve também as falhas de validação. | `src/RestAPIFurb.Aplicacao/Comum/Behaviors/RegistroLogBehavior.cs` e `ValidacaoDataAnnotationsBehavior.cs`; registro em `ConfiguracaoInjecaoDependencia.cs` (linhas 74–75) |
| O behavior de log **nunca serializa o payload** — só o nome do tipo, a duração e as mensagens de erro | Duas razões concretas: o comando de login carrega a senha em texto puro, que não pode ir para log; e serializar um `Opcional<T>` destruiria exatamente a informação que ele existe para preservar ("ausente" ≠ "nulo"). | `src/RestAPIFurb.Aplicacao/Comum/Behaviors/RegistroLogBehavior.cs` |
| Validação por DataAnnotations no pipeline como **opt-in**, via `IComandoComDadosValidaveis` | Consulta não tem corpo para validar; comando de exclusão também não. A interface deixa isso explícito em vez de tentar validar tudo e falhar em silêncio. | `src/RestAPIFurb.Aplicacao/Comum/Interfaces/IComandoComDadosValidaveis.cs`; `Comum/Comandos/ComandoBase.cs` |
| **Uma pasta por feature** (`Equipamento/`, `TipoEquipamento/`, `Usuario/`), cada uma com `Comandos/`, `Consultas/`, `Requisicoes/`, `Dto/`, `Mapeadores/` | Abrir a pasta do recurso mostra tudo o que ele faz; no arranjo anterior (`Dtos/`, `Servicos/`, `Mapeadores/`) era preciso visitar três pastas para entender um caso de uso. O que é infraestrutura do padrão fica em `Comum/`. | `src/RestAPIFurb.Aplicacao/` |
| Nomenclatura `Comando{Acao}{Entidade}` / `Consultar{Entidade}{Criterio}` / `{Mensagem}Handler`, entrada com sufixo `Requisicao` e saída com sufixo `Dto` | O nome do arquivo já diz o caso de uso e o papel da classe; o sufixo `RespostaDto` foi abandonado porque `Dto` (saída) contra `Requisicao` (entrada) distingue melhor os dois lados do contrato. | `src/RestAPIFurb.Aplicacao/Equipamento/Comandos/` e `Equipamento/Requisicoes/` |
| Mensagens (comandos e consultas) são **cascas vazias** que herdam bases genéricas | `ComandoCriarEquipamento` tem zero linha de corpo: o `Dados` vem de `ComandoCriarBase`, o `Id` vem de `ComandoAtualizarBase`/`ComandoExcluirBase`. Isso torna impossível uma mensagem "esquecer" o `Id` ou o objeto de dados, e concentra em um arquivo a decisão de que todo comando devolve `Result<TDto>`. | `src/RestAPIFurb.Aplicacao/Comum/Comandos/ComandoBase.cs`; `Comum/Consultas/ConsultaBase.cs` |
| Regras compartilhadas entre criar e atualizar em uma `static class` `ValidacoesEquipamento` | `ResolverTipoAsync` e `GarantirQueNaoHaDuplicidadeAsync` são idênticas nos dois handlers; duplicá-las abriria espaço para os dois caminhos divergirem, e as três mensagens do PUT precisam de um dono único (são elas que os testes de contrato comparam). | `src/RestAPIFurb.Aplicacao/Equipamento/Validacoes/ValidacoesEquipamento.cs` |
| `FabricaErros` como **origem única** de cada mensagem de erro | O texto do campo `detail` faz parte do contrato avaliado; com uma fábrica central, mudar uma mensagem é mudar uma linha, e os testes leem a mensagem da própria fábrica (se o texto mudar, o teste falha em vez de passar com o valor novo). | `src/RestAPIFurb.Aplicacao/Comum/Erros/FabricaErros.cs` |
| Filtros de query agrupados em `FiltroEquipamento`, com `[FromQuery(Name = "nome")]` / `[FromQuery(Name = "tipoId")]` | Sem `[FromQuery]` no parâmetro, o `[ApiController]` inferiria o objeto complexo como `[FromBody]` e um GET com corpo viraria 400/415; sem `Name`, os parâmetros publicados no Swagger seguiriam o nome C# (`Nome`, `TipoId`) e divergiriam da collection e do `docs/swagger.json`. | `src/RestAPIFurb.Api/Filtros/FiltroEquipamento.cs`; uso em `EquipamentosController.Listar` |
| **Construtores primários** nos handlers e nos controllers | É o padrão da casa e reduz o handler ao que importa: as dependências ficam na assinatura da classe, sem quatro linhas de campo privado e atribuição. | `src/RestAPIFurb.Aplicacao/Equipamento/Comandos/ComandoCriarEquipamentoHandler.cs`; `src/RestAPIFurb.Api/Controllers/EquipamentosController.cs` |
| Alias de tipo `using EquipamentoEntidade = RestAPIFurb.Dominio.Entidades.Equipamento;` dentro da feature | O namespace da feature (`RestAPIFurb.Aplicacao.Equipamento`) tem o mesmo nome da entidade, o que torna `Equipamento` ambíguo ali dentro. O alias resolve sem renomear a entidade nem a feature — e deixa explícito, na leitura, quando se está falando do modelo de domínio. | `src/RestAPIFurb.Aplicacao/Equipamento/Mapeadores/MapeadorEquipamento.cs` (linha 3); `Equipamento/Validacoes/ValidacoesEquipamento.cs` (linha 4) |
| Login modelado como **Comando** (`ComandoAutenticarUsuario`), não como Consulta | Autenticar **não** é ler um recurso: é uma operação com efeito — emite um token novo, com `jti` próprio e prazo de validade, e é o ponto natural de auditoria de acesso. Consulta, na separação comando/consulta, é leitura sem efeito. | `src/RestAPIFurb.Aplicacao/Usuario/Comandos/ComandoAutenticarUsuario.cs` e `...Handler.cs` |
| `GET /auth/eu` continua lendo a claim `sub` **no controller** | Quem sabe o que é `HttpContext` é a camada de API; o handler recebe apenas um inteiro e é o **mesmo** `ConsultarUsuarioPorId` usado por `GET /auth/usuarios/{id}`. Um handler que lesse `User.FindFirstValue` ficaria impossível de testar fora de uma requisição HTTP. | `src/RestAPIFurb.Api/Controllers/AutenticacaoController.cs` (`Eu`, linha 87) |
| `GET /saude` ficou **fora** do mediador | Não há dado a buscar nem regra a aplicar: um comando, um handler e duas passagens de pipeline para devolver `{"status":"ok"}` seriam cerimônia sem conteúdo. O controller herda `AcoesBase` (pelos atributos) e devolve o DTO direto. | `src/RestAPIFurb.Api/Controllers/SaudeController.cs` |
| **O repositório (DAO) foi mantido**, embora o sistema de trabalho de referência acesse o `DbContext` direto no handler | O requisito 5 do enunciado vale **15% da nota** e pede explicitamente a separação entre modelos e serviços de acesso a dados "como DAO" — remover o repositório para imitar o sistema de trabalho atacaria a nota. Há ganho técnico junto: o handler é testável contra um repositório real sobre SQLite (ou um duble) sem nenhum `DbContext` na assinatura. Nenhum handler conhece o EF Core. | `src/RestAPIFurb.Dominio/Repositorios/`; `src/RestAPIFurb.Infraestrutura/Repositorios/`; qualquer handler |
| Ids continuam `int` (o sistema de referência usa `long`) | O enunciado usa ids pequenos e sequenciais (1, 2, 3, 4) e o schema é gerado por este projeto; trocar para `long` mudaria a migration e o JSON sem nenhum benefício. | `src/RestAPIFurb.Dominio/Entidades/Equipamento.cs`; `src/RestAPIFurb.Aplicacao/Comum/Dto/EntidadeDtoBase.cs` |
| 7 testes novos sobre os handlers, elevando a suíte de **127 para 134** casos | A lógica saiu dos serviços e foi para os handlers; sem testes próprios, a parte mais nova do projeto seria a menos coberta. Os três handlers mais delicados (criar, atualizar com `Opcional<T>` e autenticar) passaram a ter teste direto, incluindo a prova de que o token **não** é emitido quando a senha está errada. | `tests/RestAPIFurb.Testes/Unitarios/ComandoCriarEquipamentoHandlerTestes.cs`, `ComandoAtualizarEquipamentoHandlerTestes.cs`, `ComandoAutenticarUsuarioHandlerTestes.cs`; ajudante em `tests/RestAPIFurb.Testes/Comum/AjudanteBancoEmMemoria.cs` |

### 10.2 O que existe no sistema de trabalho e foi deliberadamente deixado de fora

Imitar tudo seria pior do que imitar o que importa. Cada linha abaixo é uma coisa que **não** entrou, e o motivo:

| Padrão não adotado | Por que ficou de fora |
|---|---|
| `MediatR` (≥ 12) | Licença comercial — e não é o pacote do sistema de referência, que usa o `Mediator` do martinothamar. |
| Handler conversando com o `DbContext`/EF Core direto, sem repositório | É o que o sistema de trabalho faz, mas aqui atacaria os 15% do requisito 5, que pede a separação em DAO. Handler → `I*Repositorio` → `IUnidadeDeTrabalho`. |
| Controlador CRUD genérico com dez parâmetros de tipo | Há **um** recurso CRUD, e o contrato exige `Location` próprio, corpo próprio no DELETE e autorização por action: a base genérica custaria mais do que economiza e seria difícil de defender linha a linha. |
| `RetornoPadrao<T>` / envelope automático na resposta | Envolveria o corpo do POST e do PUT e **quebraria o JSON do enunciado** (25% da nota). Os helpers de `AcoesBase` devolvem o DTO **cru**. |
| `ControllerPrivado` / `ControllerPublico` / `ControllerWebhook` | Lá o controller inteiro compartilha uma policy; aqui o mesmo recurso mistura GET anônimo com escrita protegida, então a autorização é por action e existe uma base só (`AcoesBase`). |
| Fachada de dependências injetada nos handlers | Esconderia as dependências reais atrás de um objeto genérico; na arguição a resposta a "quem injeta o quê" precisa estar na **assinatura** do handler. |
| AutoMapper com `Profile` | O mapeamento manual foi mantido de propósito (decisão da seção 5): cada conversão é explicável sem convenção implícita. |
| Header de copyright de empresa no topo dos `.cs` | Marcar uma entrega acadêmica com copyright de empresa é errado, e o enunciado anula questões com indício de cópia. |
| Multi-tenancy / RLS / `grupo_economico` / soft delete / middleware de tenant | Proibidos pela especificação desta prova, e sem sentido em um serviço de um único recurso. |
| `FluentAssertions` 8, `xunit.v3`, Testcontainers, MassTransit, Hangfire, OpenTelemetry | Infra de produção ou licença paga: a suíte fica em xUnit 2.9.3 + FluentAssertions 6.12.2 (Apache-2.0) + SQLite in-memory. |
| Projeto `Contracts` separado e domínio anêmico (POCO sem comportamento) | Quatro camadas é o que o requisito 5 pede; e o requisito 6 pede entidades que validam a si mesmas, o que exige domínio **rico**, com invariantes. |
| Namespace `block-scoped`, `using` dentro do namespace, `this.` explícito | Puramente cosmético: mexeria em ~80 arquivos, com risco real de reencode (mojibake) contra a regra de encoding, e sem nenhum ganho para a avaliação. |

---

## Pontos em que o enunciado prevaleceu sobre a convenção

Em quatro pontos o texto do enunciado pede algo diferente do que a convenção REST mais comum recomendaria. Em todos eles a escolha foi **seguir o enunciado**, porque o contrato descrito no PDF é o que será conferido na avaliação — e, em cada caso, o comentário correspondente está no próprio código para que a decisão possa ser defendida oralmente.

| Ponto | Convenção usual | O que foi implementado | Por quê |
|---|---|---|---|
| Status do `DELETE` | **204 No Content**, sem corpo | **200 OK** com `{"success":{"text":"equipamento removido"}}` | O enunciado especifica um corpo de resposta, e um corpo exige 200 — 204 por definição não pode ter payload. Ver `EquipamentosController.cs` (`Remover`, linhas 141–162) e `MensagemSucessoDto.cs` (linhas 8–19). |
| Formato da listagem | Array no nível raiz: `[ { ... }, { ... } ]` | Envelope `{ "equipamentos": [ ... ] }` | O JSON do enunciado é literal e contratual; o envelope aparece na tabela do PDF e nos exemplos. Ver `src/RestAPIFurb.Aplicacao/Equipamento/Dto/ListaEquipamentosDto.cs` e `MapeadorEquipamento.ParaLista`. |
| Nome do tipo 2 | `Audiovisual`, capitalizado como os demais | **`audiovisual`**, em minúsculas | É exatamente a grafia do PDF; padronizar a caixa faria a resposta divergir do esperado. Ver `InicializadorBancoDados.cs` (linhas 76–80). |
| Semântica do `PUT` | `PUT` substitui o recurso inteiro; atualização parcial é papel do `PATCH` | `PUT` **parcial**: só os campos enviados mudam, e enviar `null` explícito resulta em 400 | O enunciado exige "passar SOMENTE as informações que foram alteradas" e "não é possível remover item específico" sob o verbo `PUT` — daí o `Opcional<T>`, que distingue ausente de nulo. Ver `src/RestAPIFurb.Aplicacao/Comum/Opcional.cs`, `Equipamento/Requisicoes/AtualizarEquipamentoRequisicao.cs` e o bloco "merge do PUT parcial" de `Equipamento/Comandos/ComandoAtualizarEquipamentoHandler.cs` (linhas 47–85). |
