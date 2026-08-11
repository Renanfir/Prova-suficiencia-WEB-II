# Mapa de requisitos — onde está cada ponto da prova

**Aluno:** Renan Rother · **Disciplina:** Programação Web II · **Professora:** Luciana
**FURB — CCEN / Departamento de Sistemas e Computação · 2026/2 · Prova de suficiência**

Este arquivo existe para uma finalidade única: permitir conferir **cada um dos 6 requisitos do enunciado em
menos de 60 segundos**, sem precisar navegar pelo código à procura da evidência.

**Antes de começar, deixe isto pronto (30 s, uma vez só):**

O banco é um **PostgreSQL instalado na máquina**, escutando na porta **5433** (serviço com inicialização
automática, portanto já costuma estar no ar — confira com `Get-Service postgresql-x64-18`). Não é preciso
criar banco nem tabela: na subida a aplicação cria o `prova_suficiencia`, aplica as migrations e roda o seed.

```bash
dotnet run --project "src/RestAPIFurb.Api"
```

Se preferir o banco em container, o `docker compose` continua no repositório como alternativa e publica a
mesma **5433** do host, então nada muda na configuração da aplicação:

```bash
docker compose up -d
```

```bash
TOKEN=$(curl -s -X POST http://localhost:8080/RestAPIFurb/auth/login \
  -H "Content-Type: application/json" \
  -d '{"login":"admin","senha":"Furb@2026"}' | jq -r .token)

TOKEN_OPERADOR=$(curl -s -X POST http://localhost:8080/RestAPIFurb/auth/login \
  -H "Content-Type: application/json" \
  -d '{"login":"operador","senha":"Furb@2026"}' | jq -r .token)
```

URL base: `http://localhost:8080/RestAPIFurb` · Swagger: `http://localhost:8080/RestAPIFurb/swagger`

---

## Resumo dos 100%

| # | Requisito | Peso | Evidência em uma linha |
|---|---|---|---|
| 1 | REST + JSON + status HTTP corretos | **25%** | 5 rotas do enunciado + 8 status alcançáveis, todos em `ProblemDetails` (RFC 7807) |
| 2 | Persistência em BD relacional via ORM, tabelas/atributos gerados pelo framework | **25%** | `\d equipamentos` no psql + `__EFMigrationsHistory`: nenhum SQL manual no repositório |
| 3 | Serviço protegido por token (OAuth/JWT) | **15%** | `POST /equipamentos` sem token → 401; com token → 201; `DELETE` como operador → 403 |
| 4 | Documentação Swagger | **15%** | `/RestAPIFurb/swagger` com botão **Authorize** funcional e todos os status documentados |
| 5 | Arquitetura em camadas separando modelos dos serviços (DAO) | **15%** | 4 projetos; `Dominio` sem nenhum `PackageReference`; controller fino → comando/consulta → handler → repositório (DAO) |
| 6 | Todos os atributos das classes modelo validados | **5%** | Mesma regra em 3 camadas: DataAnnotation no DTO, invariante na entidade, restrição no banco |

---

## Requisito 1 — REST + JSON + códigos de status HTTP corretos

| Item (peso) | Onde está | Como demonstrar em 60s |
|---|---|---|
| **1. REST + JSON + status HTTP (25%)** | `src/RestAPIFurb.Api/Controllers/EquipamentosController.cs` — as 5 rotas do enunciado (`Listar`, `ObterPorId`, `Criar`, `Atualizar`, `Remover`), cada action com os `[ProducesResponseType]` de todos os status possíveis.<br><br>`src/RestAPIFurb.Api/Comum/AcoesBase.cs` — método `LidarComFalha`: a **tabela erro → status** da aplicação (`EntidadeNaoExiste` → 404, `Conflito` → 409, `CredenciaisInvalidas` → 401, `AcaoProibida` → 403, qualquer outro → 400) e os helpers `LidarComRetornoGet/Post/Put/Delete/Ok`.<br><br>`src/RestAPIFurb.Api/Middlewares/MiddlewareTratamentoExcecoes.cs` — método `MontarProblema` (linha 77): traduz em status HTTP o que chega como **exceção** (invariante de entidade → 400/409, `DbUpdateException` → 409, resto → 500).<br><br>`src/RestAPIFurb.Api/Comum/FabricaProblemas.cs` — monta todo erro em RFC 7807 (`type`/`title`/`status`/`detail`/`instance`/`traceId`), servido como `application/problem+json`, tanto para o `AcoesBase` quanto para o middleware.<br><br>`src/RestAPIFurb.Aplicacao/Equipamento/Dto/ListaEquipamentosDto.cs` e `src/RestAPIFurb.Aplicacao/Comum/Dto/MensagemSucessoDto.cs` — envelopes literais do enunciado: `{"equipamentos":[...]}` e `{"success":{"text":"equipamento removido"}}`.<br><br>`src/RestAPIFurb.Api/Program.cs` linha 62 — `app.UsePathBase("/RestAPIFurb")` garante a URL base contratual. | **1)** `curl -s http://localhost:8080/RestAPIFurb/equipamentos` → **200** com o JSON idêntico ao PDF (envelope `equipamentos`, `tipo` aninhado, `audiovisual` em minúsculas).<br>**2)** Rode em sequência os 8 comandos da **tabela de status** abaixo, lendo o código de retorno de cada um (`curl -i`, primeira linha).<br>**3)** Mostre que todo erro tem a mesma forma: `curl -s http://localhost:8080/RestAPIFurb/equipamentos/999` devolve `ProblemDetails` com `traceId`, e a mesma falha aparece registrada como aviso no terminal onde a API está rodando (o `MiddlewareTratamentoExcecoes` loga status, método, caminho e detalhe). |

### Cada status HTTP e a requisição exata que o produz

Todos os comandos são copiáveis. Use `-i` para ver a linha de status.

| Status | Requisição exata | Resultado |
|---|---|---|
| **200 OK** | `curl -i http://localhost:8080/RestAPIFurb/equipamentos` | Envelope `{"equipamentos":[...]}` com os 3 itens do seed. Também 200: `GET /equipamentos/1`, `PUT` bem-sucedido, `DELETE` bem-sucedido, `POST /auth/login` correto. |
| **201 Created** | `curl -i -X POST http://localhost:8080/RestAPIFurb/equipamentos -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"nome":"Imp HP","tipo":{"id":3,"nome":"Impressora"}}'` | `201` + header `Location: .../RestAPIFurb/equipamentos/4`, corpo `{"id":4,...}` — igual ao PDF. |
| **400 Bad Request** | `curl -i -X POST http://localhost:8080/RestAPIFurb/equipamentos -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"nome":"","tipo":{"id":3}}'` | `ValidationProblemDetails` com `errors.nome`. Outros 400: `PUT` com `{}` ("Informe ao menos um campo para atualizacao."), `PUT` com `{"nome":null}` ("Nao e permitido remover atributos do equipamento."), `GET /equipamentos/0` (id ≤ 0) e `GET /equipamentos/abc` (id não numérico, tratado pela action `IdentificadorNaoNumerico`). |
| **401 Unauthorized** | `curl -i -X POST http://localhost:8080/RestAPIFurb/equipamentos -H "Content-Type: application/json" -d '{"nome":"Imp HP","tipo":{"id":3}}'` | Sem header `Authorization`. Também 401: `POST /auth/login` com senha errada (mensagem genérica "Login ou senha invalidos.") e qualquer rota protegida com token forjado ou expirado. |
| **403 Forbidden** | `curl -i -X DELETE http://localhost:8080/RestAPIFurb/equipamentos/3 -H "Authorization: Bearer $TOKEN_OPERADOR"` | Token **válido**, perfil `OPERADOR` insuficiente. É a diferença entre autenticação (401) e autorização (403). |
| **404 Not Found** | `curl -i http://localhost:8080/RestAPIFurb/equipamentos/999` | Também 404: `POST /equipamentos` com `{"tipo":{"id":999}}` ("Tipo de equipamento nao encontrado.") e `PUT /equipamentos/999`. |
| **409 Conflict** | `curl -i -X POST http://localhost:8080/RestAPIFurb/equipamentos -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"nome":"Notebook Dell","tipo":{"id":1}}'` | Mesmo nome + mesmo tipo que o registro do seed. Também 409: `POST /tipos` com `{"nome":"Computador"}` (nome já existe) e `DELETE /tipos/1` com `$TOKEN` de admin (o tipo tem equipamentos vinculados → "Nao e possivel remover um tipo com equipamentos vinculados."). |
| **500 Internal Server Error** | Derrube o banco e então `curl -i http://localhost:8080/RestAPIFurb/equipamentos`. Com o PostgreSQL local: `Stop-Service postgresql-x64-18`; na alternativa Docker: `docker compose stop postgres` | Falha de conexão não prevista cai no `_` do `MontarProblema` → 500 genérico, sem vazar stack trace em produção (em Development o detalhe aparece, de propósito). Depois: `Start-Service postgresql-x64-18` (ou `docker compose start postgres`). |

---

## Requisito 2 — Persistência em banco relacional via ORM

| Item (peso) | Onde está | Como demonstrar em 60s |
|---|---|---|
| **2. ORM + nomenclatura de BD (25%)** | `src/RestAPIFurb.Infraestrutura/Contexto/ContextoRestApiFurb.cs` — `DbContext` com `ApplyConfigurationsFromAssembly` (linha 35).<br><br>`src/RestAPIFurb.Infraestrutura/Configuracoes/EquipamentoConfiguracao.cs` — `ToTable("equipamentos")` (linha 16), `HasKey(...).HasName("pk_equipamentos")` (linha 17), colunas snake_case, FK `fk_equipamentos_tipos_equipamento` com `OnDelete(DeleteBehavior.Restrict)` (linhas 45-49).<br><br>`TipoEquipamentoConfiguracao.cs` — índice único `uk_tipos_equipamento_nome` (linhas 32-34).<br><br>`UsuarioConfiguracao.cs` — os índices únicos `uk_usuarios_email` e `uk_usuarios_login` (linhas 60-66) e a check constraint `ck_usuarios_perfil` (linhas 19-23).<br><br>`src/RestAPIFurb.Infraestrutura/Migrations/20260809142000_CriacaoEsquemaInicial.cs` — **o schema inteiro gerado pelo EF** (`CreateTable`, `CreateIndex`, `ForeignKey`).<br><br>`src/RestAPIFurb.Api/Inicializacao/InicializadorBancoDados.cs` — `MigrateAsync()` na subida + seed idempotente + `setval` das sequences. | **1)** `psql -h localhost -p 5433 -U postgres -d prova_suficiencia -c "\d equipamentos"` → mostra `nome character varying(120) not null`, FK `fk_equipamentos_tipos_equipamento` e os índices. (Na alternativa Docker, o mesmo comando sem cliente instalado: `docker exec -it restapifurb-postgres psql -U postgres -d prova_suficiencia -c "\d equipamentos"`.)<br>**2)** `... -c 'SELECT * FROM "__EFMigrationsHistory";'` → prova de que o schema foi aplicado pela **migration**, não por script manual.<br>**3)** Diga a frase-chave: **classe no singular** (`Equipamento`, `TipoEquipamento`, `Usuario`) e **tabela no plural** (`equipamentos`, `tipos_equipamento`, `usuarios`), colunas em snake_case — tudo declarado à mão em `IEntityTypeConfiguration<T>`, sem pacote de convenção automática, para que o mapeamento seja visível.<br>**4)** Se questionada onde está o SQL de criação: não existe — não há nenhum arquivo `.sql` no repositório, e `git grep -n "CreateTable" -- "*.cs"` só encontra a migration gerada pelo EF. |

### Nomenclatura: classe (singular) → tabela (plural)

| Classe | Tabela | Colunas | Restrições nomeadas |
|---|---|---|---|
| `Equipamento` | `equipamentos` | `id`, `nome`, `tipo_equipamento_id`, `data_criacao`, `data_atualizacao` | `pk_equipamentos`, `fk_equipamentos_tipos_equipamento` (RESTRICT), `ix_equipamentos_nome`, `ix_equipamentos_nome_tipo` |
| `TipoEquipamento` | `tipos_equipamento` | `id`, `nome` | `pk_tipos_equipamento`, `uk_tipos_equipamento_nome` (único) |
| `Usuario` | `usuarios` | `id`, `nome`, `email`, `login`, `senha_hash`, `perfil`, `data_criacao` | `pk_usuarios`, `uk_usuarios_email`, `uk_usuarios_login`, `ck_usuarios_perfil` (check) |

---

## Requisito 3 — Serviço protegido por token JWT

| Item (peso) | Onde está | Como demonstrar em 60s |
|---|---|---|
| **3. Token JWT (15%)** | `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoAutenticacao.cs` — `AddJwtBearer` com `TokenValidationParameters` (linha 43): valida emissor, audiência, tempo de vida e assinatura, com `ClockSkew = TimeSpan.Zero`; eventos `OnChallenge`/`OnForbidden` devolvem 401/403 em `ProblemDetails`.<br><br>`src/RestAPIFurb.Infraestrutura/Seguranca/GeradorTokenJwt.cs` — emissão HS256 com as claims `sub`, `unique_name`, `email`, `role`, `jti` e `exp`.<br><br>`src/RestAPIFurb.Infraestrutura/Seguranca/ServicoHashSenha.cs` — BCrypt com work factor 11 (nunca senha em texto puro).<br><br>`src/RestAPIFurb.Api/Controllers/EquipamentosController.cs` — `[Authorize]` no POST (linha 83) e no PUT (linha 110); `[Authorize(Roles = PerfisUsuario.Administrador)]` no DELETE (linha 142).<br><br>`src/RestAPIFurb.Api/Controllers/AutenticacaoController.cs` — `/auth/registrar`, `/auth/login`, `/auth/eu` (lê o `id` da claim `sub` na linha 87 e o entrega à consulta `ConsultarUsuarioPorId`: quem conhece `HttpContext` é a camada de API, não o handler).<br><br>`src/RestAPIFurb.Infraestrutura/Seguranca/OpcoesJwt.cs` — chave mínima de 32 bytes, sobrescrevível por `Jwt__ChaveSecreta`. | **1)** `POST /equipamentos` **sem** token → **401**.<br>**2)** `POST /auth/login` com `admin`/`Furb@2026` → **200** com `{"token","tipo":"Bearer","expiraEm"}`.<br>**3)** Repita o `POST /equipamentos` com `-H "Authorization: Bearer $TOKEN"` → **201**. A única diferença entre 401 e 201 foi o header.<br>**4)** `GET /auth/eu` com o token → 200 com o usuário: o `id` **não** veio da rota nem do corpo, veio da claim `sub` do token já verificado.<br>**5)** `DELETE /equipamentos/3` com `$TOKEN_OPERADOR` → **403**; com `$TOKEN` (admin) → **200**. Mesma rota, mesmo esquema, perfis diferentes.<br>**6)** Cole o token em `jwt.io` (ou apenas fale): o payload é legível porque JWT é **assinado**, não criptografado — por isso senha e hash nunca entram nele. |

### Matriz de autorização

| Endpoint | Autorização | Status sem token | Status com token de `OPERADOR` |
|---|---|---|---|
| `GET /equipamentos`, `GET /equipamentos/{id}`, `GET /tipos`, `GET /tipos/{id}`, `GET /saude` | anônimo | 200 | 200 |
| `POST /equipamentos`, `PUT /equipamentos/{id}`, `POST /tipos` | `[Authorize]` | **401** | 201 / 200 / 201 |
| `DELETE /equipamentos/{id}`, `DELETE /tipos/{id}` | `[Authorize(Roles = "ADMINISTRADOR")]` | **401** | **403** |
| `GET /auth/eu` | `[Authorize]` | **401** | 200 |
| `GET /auth/usuarios/{id}` | `[Authorize(Roles = "ADMINISTRADOR")]` | **401** | **403** |

---

## Requisito 4 — Documentação Swagger

| Item (peso) | Onde está | Como demonstrar em 60s |
|---|---|---|
| **4. Swagger (15%)** | `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoSwagger.cs` — `SwaggerDoc("v1", ...)` com `Title`/`Version`/`Description` (citando a disciplina, a instituição e o aluno) e `Contact`; `AddSecurityDefinition("Bearer", ...)` (linha 84) e `AddSecurityRequirement` (linha 94) — é isso que faz o botão **Authorize** funcionar; `IncluirComentariosXml` para os assemblies da **Api** e da **Aplicacao** (linhas 51-52, chamando `IncludeXmlComments`); `MapType<Opcional<string?>>` e `MapType<Opcional<AtualizarTipoEquipamentoRequisicao?>>` (linhas 57-81) para o Swagger descrever o PUT parcial como o cliente realmente o envia.<br><br>`Directory.Build.props` — `<GenerateDocumentationFile>true</GenerateDocumentationFile>` e `<NoWarn>$(NoWarn);1591</NoWarn>` (linhas 17-18): é daqui que vêm os XML docs.<br><br>`src/RestAPIFurb.Api/Program.cs` linhas 79-86 — `UseSwagger`/`UseSwaggerUI` habilitados em **todos** os ambientes, com endpoint relativo para funcionar sob o path base.<br><br>Todos os controllers — cada action com `/// <summary>`, `/// <param>`, `/// <response code="...">` e um `[ProducesResponseType]` por status possível. | **1)** Abra **http://localhost:8080/RestAPIFurb/swagger**: os 4 grupos (Equipamentos, TiposEquipamento, Autenticacao, Saude), cada operação com o seu resumo (`summary`), os parâmetros e os exemplos vindos dos XML docs (`Imp HP`, `Notebook Dell G15`, `Furb@2026`). A descrição geral da API — instituição, disciplina e o passo a passo do **Authorize** — vem do `Description` do `SwaggerDoc`.<br>**2)** Expanda `POST /equipamentos`: aparecem os códigos **201, 400, 401, 404, 409, 500**, cada um com o texto do `<response>` correspondente e o schema da resposta.<br>**3)** Clique em **Authorize** (cadeado no topo), cole o token do login e confirme; execute o `POST /equipamentos` direto pela UI → **201**. A autenticação é testável sem Postman.<br>**4)** Mostre `GET /RestAPIFurb/swagger/v1/swagger.json`: o contrato OpenAPI 3 é **gerado do código**, não escrito à mão — documentação e implementação não podem divergir. |

---

## Requisito 5 — Arquitetura em camadas separando modelos dos serviços (DAO)

| Item (peso) | Onde está | Como demonstrar em 60s |
|---|---|---|
| **5. Camadas / DAO (15%)** | **Modelos (entidades ricas) no Domínio:** `src/RestAPIFurb.Dominio/Entidades/Equipamento.cs`, `TipoEquipamento.cs`, `Usuario.cs`.<br><br>**Interfaces (contratos) no Domínio:** `src/RestAPIFurb.Dominio/Repositorios/IEquipamentoRepositorio.cs`, `ITipoEquipamentoRepositorio.cs`, `IUsuarioRepositorio.cs`, `IUnidadeDeTrabalho.cs`.<br><br>**Implementações (DAO) na Infraestrutura:** `src/RestAPIFurb.Infraestrutura/Repositorios/EquipamentoRepositorio.cs`, `TipoEquipamentoRepositorio.cs`, `UsuarioRepositorio.cs`, `UnidadeDeTrabalho.cs`.<br><br>**Regra de negócio isolada na Aplicação — um handler por caso de uso:** `src/RestAPIFurb.Aplicacao/Equipamento/Comandos/ComandoCriarEquipamentoHandler.cs`, `ComandoAtualizarEquipamentoHandler.cs` (merge do PUT parcial), `ComandoExcluirEquipamentoHandler.cs`; `src/RestAPIFurb.Aplicacao/Equipamento/Consultas/ConsultarEquipamentosPorFiltroHandler.cs`, `ConsultarEquipamentoPorIdHandler.cs`; mais as features `TipoEquipamento/` e `Usuario/` com a mesma anatomia. As regras compartilhadas entre criar e atualizar (resolução do tipo → 404, duplicidade → 409, mensagens do PUT) estão em `src/RestAPIFurb.Aplicacao/Equipamento/Validacoes/ValidacoesEquipamento.cs`, e cada mensagem de erro tem origem única em `src/RestAPIFurb.Aplicacao/Comum/Erros/FabricaErros.cs`.<br><br>**Controllers finos na Api:** `src/RestAPIFurb.Api/Controllers/EquipamentosController.cs` recebe **apenas** `IMediator` no construtor primário e herda `src/RestAPIFurb.Api/Comum/AcoesBase.cs`, que é o ponto único de tradução `Result` → status HTTP.<br><br>**Transversal, sem tocar em nenhum handler:** `src/RestAPIFurb.Aplicacao/Comum/Behaviors/RegistroLogBehavior.cs` e `ValidacaoDataAnnotationsBehavior.cs`.<br><br>**Grafo de dependências:** `src/RestAPIFurb.Dominio/RestAPIFurb.Dominio.csproj` — **zero** `PackageReference`; `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoInjecaoDependencia.cs` linhas 41-44 (interface → implementação) e o método privado `AdicionarMediador` (linhas 63-78). | **1)** Abra `RestAPIFurb.Dominio.csproj`: **nenhum** `PackageReference`. O núcleo não conhece EF Core, ASP.NET nem JSON. Se aparecer um pacote ali, a regra de dependência foi quebrada.<br>**2)** Abra `EquipamentosController.cs`, action `Criar`: **três linhas** — monta o comando, despacha pelo mediador, traduz o resultado. Nenhum `using` de EF, nenhuma entidade na assinatura, nenhum repositório, nenhum `try/catch`. A única dependência do controller é `IMediator`.<br>**3)** Abra `EquipamentoRepositorio.cs` (o DAO): apenas `ListarAsync`, `ObterPorIdAsync`, `ExisteComNomeETipoAsync`, `Adicionar`, `Atualizar`, `Remover`. **Nenhum `if` de regra de negócio.**<br>**4)** Abra `ComandoCriarEquipamentoHandler.cs` e `ComandoAtualizarEquipamentoHandler.cs`: é aqui que estão as decisões (404 de tipo, 409 de duplicado, merge do PUT parcial), e elas chegam ao controller como `Result.Fail(new EntidadeNaoExiste(...))` — não como exceção. Frase-chave: *o controller escolhe o status, o **handler** decide, o repositório só fala com o banco*.<br>**5)** Mostre `ConfiguracaoInjecaoDependencia.cs`: à esquerda sempre a **interface**, à direita a **implementação** — inversão de dependência em 4 linhas. E note o que **não** está lá: nenhum handler é registrado à mão, porque o gerador do Mediator escreve esses registros em tempo de compilação.<br>**6)** Feche com o argumento mais forte: trocar "serviço de aplicação" por "comando + handler" **não alterou um único arquivo** de `RestAPIFurb.Infraestrutura`. Se as camadas não estivessem desacopladas, teria alterado. |

### Camadas, responsabilidades e o que cada uma proíbe

| Camada | Contém | **Não** pode conter |
|---|---|---|
| `RestAPIFurb.Dominio` | Entidades (com invariantes), interfaces de repositório, exceções de negócio | EF Core, ASP.NET, DTO, JSON, HTTP — nenhum pacote externo |
| `RestAPIFurb.Aplicacao` | Comandos e consultas (as mensagens), um handler por caso de uso, behaviors do pipeline, requisições de entrada, DTOs de saída, mapeadores, erros tipados, `Opcional<T>`, contratos de segurança | Acesso direto ao `DbContext`, `HttpContext`, status HTTP, `IActionResult` |
| `RestAPIFurb.Infraestrutura` | `DbContext`, `IEntityTypeConfiguration<T>`, repositórios (DAO), migrations, BCrypt, emissão de JWT | Regra de negócio |
| `RestAPIFurb.Api` | Controllers finos, `AcoesBase` (tradução `Result` → HTTP), filtros de query, middleware de erros, DI, Swagger, autenticação, seed | Regra de negócio, entidades de domínio na assinatura das actions |

Direção das setas: `Api → Aplicacao → Dominio ← Infraestrutura`, com `Infraestrutura → Aplicacao`
apenas para implementar `IServicoHashSenha` e `IGeradorTokenJwt`. O Domínio não referencia ninguém.

As duas fronteiras que a banca pode testar apontando o dedo em uma linha: **um handler nunca recebe
`HttpContext`** (o `GET /auth/eu` prova isso — a claim `sub` é lida no controller e só o número inteiro
chega à consulta) e **um controller nunca recebe um repositório** (a única dependência de
`EquipamentosController`, `TiposEquipamentoController` e `AutenticacaoController` é `IMediator`).

---

## Requisito 6 — Todos os atributos das classes modelo validados

| Item (peso) | Onde está | Como demonstrar em 60s |
|---|---|---|
| **6. Validações (5%)** | **Camada 1 — DataAnnotations nas requisições de entrada:** `src/RestAPIFurb.Aplicacao/Equipamento/Requisicoes/CriarEquipamentoRequisicao.cs` (inclui `IValidatableObject` para a regra que depende de duas propriedades), `CriarTipoEquipamentoRequisicao.cs`, `AtualizarEquipamentoRequisicao.cs`, `AtualizarTipoEquipamentoRequisicao.cs`, `src/RestAPIFurb.Aplicacao/TipoEquipamento/Requisicoes/NovoTipoEquipamentoRequisicao.cs`, `src/RestAPIFurb.Aplicacao/Usuario/Requisicoes/RegistrarUsuarioRequisicao.cs`, `AutenticarUsuarioRequisicao.cs`. As mesmas anotações são reavaliadas dentro do pipeline por `src/RestAPIFurb.Aplicacao/Comum/Behaviors/ValidacaoDataAnnotationsBehavior.cs`, que protege quem despachar um comando por código, sem passar por HTTP.<br><br>**Camada 2 — invariantes nas entidades:** `Equipamento.AlterarNome` (linha 62) e `AlterarTipo` (linha 78); `TipoEquipamento.AlterarNome` (linha 54); `Usuario.ExigirTexto` / `ExigirEmail` / `ExigirPerfil` (linhas 68-117). Todas lançam `RegraDeNegocioException`.<br><br>**Camada 3 — restrições no banco geradas pelo ORM:** `EquipamentoConfiguracao.cs`, `TipoEquipamentoConfiguracao.cs`, `UsuarioConfiguracao.cs` (`IsRequired`, `HasMaxLength`, `IsUnique`, `HasCheckConstraint`).<br><br>**Resposta 400 padronizada:** `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoValidacaoModelo.cs` linha 18 — `InvalidModelStateResponseFactory` devolve `ValidationProblemDetails` com `errors` em camelCase e `traceId`. | **1)** `curl -s -X POST http://localhost:8080/RestAPIFurb/equipamentos -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"nome":"A","tipo":{}}'` → **400** com `errors.nome` ("O nome deve ter entre 2 e 120 caracteres.") e `errors.tipo` ("Informe o id ou o nome do tipo do equipamento.").<br>**2)** `curl -s -X POST http://localhost:8080/RestAPIFurb/auth/registrar -H "Content-Type: application/json" -d '{"nome":"X","email":"nao-e-email","login":"a b","senha":"123","perfil":"CHEFE"}'` → **400** com **cinco** entradas em `errors`: nome, email, login, senha e perfil.<br>**3)** Abra o Swagger no schema `CriarEquipamentoRequisicao`: `minLength`/`maxLength` aparecem sozinhos — vêm das DataAnnotations, não de texto escrito à mão.<br>**4)** Mostre a tabela abaixo e diga a frase-chave: *a mesma regra existe em três camadas, então ela vale mesmo se alguém burlar o DTO, chamar a entidade direto ou inserir por SQL*. |

### A mesma validação nas três camadas

| Atributo | Camada 1 — DataAnnotation na requisição de entrada | Camada 2 — Invariante na entidade | Camada 3 — Restrição no banco (gerada pelo ORM) |
|---|---|---|---|
| **Nome do equipamento** | `CriarEquipamentoRequisicao.Nome`: `[Required]` + `[StringLength(120, MinimumLength = 2)]` (constantes `Equipamento.TamanhoMaximoNome` / `TamanhoMinimoNome`) | `Equipamento.AlterarNome` (linha 62): aplica `Trim`, exige 2–120 caracteres e lança `RegraDeNegocioException` → 400. O único caminho para o campo é esse método (`private set`). | `EquipamentoConfiguracao` linhas 23-26: `HasColumnName("nome").HasMaxLength(120).IsRequired()` → `nome character varying(120) NOT NULL` |
| **Nome do tipo** | `NovoTipoEquipamentoRequisicao.Nome`: `[Required]` + `[StringLength(80, MinimumLength = 2)]`; `CriarTipoEquipamentoRequisicao.Nome` e `AtualizarTipoEquipamentoRequisicao.Nome`: mesmo `[StringLength]` | `TipoEquipamento.AlterarNome` (linha 54): `Trim` + 2–80 caracteres → `RegraDeNegocioException` | `TipoEquipamentoConfiguracao` linhas 24-34: `HasMaxLength(80).IsRequired()` **+ índice único** `uk_tipos_equipamento_nome` → `nome character varying(80) NOT NULL UNIQUE` |
| **E-mail do usuário** | `RegistrarUsuarioRequisicao.Email`: `[Required]` + `[EmailAddress]` + `[StringLength(160)]` | `Usuario.ExigirEmail` (linha 86): obrigatório, ≤ 160 caracteres, exige `@` em posição válida e proíbe espaço → `RegraDeNegocioException` | `UsuarioConfiguracao` linhas 36-39 e 60-62: `HasMaxLength(160).IsRequired()` + `IsUnique()` `uk_usuarios_email` → `email character varying(160) NOT NULL UNIQUE` |
| **Senha** | `RegistrarUsuarioRequisicao.Senha`: `[Required]` + `[StringLength(100, MinimumLength = 8)]` + `[RegularExpression(@"^(?=.*[A-Za-z])(?=.*[0-9]).{8,100}$")]` (política: ≥ 8 caracteres, com ao menos 1 letra e 1 número) | A entidade **nunca recebe a senha em texto puro** — só o hash: `Usuario.ExigirTexto(senhaHash, "hash da senha", 200)` garante que o hash exista e caiba na coluna. O hash é produzido por `ServicoHashSenha` (BCrypt, work factor 11). | `UsuarioConfiguracao` linhas 46-49: `senha_hash character varying(200) NOT NULL`. Não existe coluna de senha em texto puro — a impossibilidade é estrutural. |
| **Perfil** | `RegistrarUsuarioRequisicao.Perfil`: `[Required]` + `[RegularExpression("^(ADMINISTRADOR\|OPERADOR)$")]` (constante `PerfisUsuario.ExpressaoRegularPerfilValido`) | `Usuario.ExigirPerfil` (linha 106): normaliza para maiúsculas e valida com `PerfisUsuario.EhValido` → `RegraDeNegocioException` | `UsuarioConfiguracao` linhas 19-23: **check constraint** `ck_usuarios_perfil` → `perfil IN ('ADMINISTRADOR', 'OPERADOR')`, mais `HasMaxLength(20).IsRequired()` |

### Demais atributos cobertos

| Atributo | Validação |
|---|---|
| `id` de rota (`{id}`) | Restrição `:int` na rota + verificação `id > 0` herdada de `AcoesBase.ValidarIdentificador` → 400; id não numérico cai na action `IdentificadorNaoNumerico` → 400 |
| `tipo.id` no corpo | `CriarTipoEquipamentoRequisicao.Id`: `[Range(0, int.MaxValue)]`; `AtualizarTipoEquipamentoRequisicao.Id`: `[Range(1, int.MaxValue)]` |
| `Login` do usuário | `[Required]` + `[StringLength(60, MinimumLength = 3)]` + `[RegularExpression("^[A-Za-z0-9._-]+$")]`; entidade `ExigirTexto`; banco `varchar(60) NOT NULL UNIQUE` (`uk_usuarios_login`) |
| `Nome` do usuário | `[Required]` + `[StringLength(120, MinimumLength = 2)]`; entidade `ExigirTexto`; banco `varchar(120) NOT NULL` |
| `tipo_equipamento_id` | `IsRequired()` + FK `fk_equipamentos_tipos_equipamento` com `ON DELETE RESTRICT`; no handler, via `ValidacoesEquipamento.ResolverTipoAsync`, tipo inexistente → 404 |
| `DataCriacao` / `DataAtualizacao` | Atribuídas apenas pela entidade (`DateTime.UtcNow`), nunca pelo cliente; banco: `data_criacao NOT NULL`, `data_atualizacao` nulo permitido |
| Corpo do `PUT` | `Opcional<T>` + `AtualizarEquipamentoRequisicao.NenhumCampoInformado`, lidos no `ComandoAtualizarEquipamentoHandler`: `{}` → 400; campo `null` → 400 |

---

## Checklist final de demonstração (ordem sugerida, ~5 minutos)

| # | Ação | Requisito evidenciado |
|---|---|---|
| 1 | `dotnet run --project "src/RestAPIFurb.Api"` com o PostgreSQL local na 5433 (ou `docker compose up -d` antes, na alternativa em container) | Execução em 1 comando |
| 2 | `GET /equipamentos` → JSON idêntico ao PDF | 1 |
| 3 | `psql`: `\d equipamentos` + `SELECT * FROM "__EFMigrationsHistory"` | 2 |
| 4 | `POST /equipamentos` sem token → 401; com token → 201 | 3 |
| 5 | `DELETE /equipamentos/3` como operador → 403; como admin → 200 com `{"success":{"text":"equipamento removido"}}` | 1 e 3 |
| 6 | Swagger: botão **Authorize** + `POST` executado pela UI | 4 |
| 7 | `RestAPIFurb.Dominio.csproj` sem `PackageReference` + a trilha de um caso de uso: `EquipamentosController.Criar` (3 linhas) → `ComandoCriarEquipamento` → `ComandoCriarEquipamentoHandler` → `EquipamentoRepositorio` (DAO) | 5 |
| 8 | `POST /auth/registrar` com 5 campos inválidos → 400 com 5 entradas em `errors` | 6 |
| 9 | `PUT` com `{}` → 400 e com `{"nome":null}` → 400 (`Opcional<T>`) | 1 e 6 |
| 10 | `dotnet test` → **134** casos verdes (127 de contrato e domínio + 7 sobre os handlers novos) | Todos |

**Documentos complementares:** [`ARGUICAO.md`](ARGUICAO.md) (perguntas e respostas da arguição),
[`DECISOES.md`](DECISOES.md) (decisões e justificativas), [`../README.md`](../README.md) (execução e
endpoints) e [`../colecao/`](../colecao/) (collection do Postman e `requisicoes.http`).
