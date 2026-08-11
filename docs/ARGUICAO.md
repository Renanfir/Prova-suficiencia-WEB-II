# Roteiro de estudo para a arguição oral — RestAPIFurb

Prova de suficiência de **Programação Web II** (FURB — CCEN / Departamento de Sistemas e Computação, 2026/2).
Arguição com a professora Luciana em **13/08/2026**.

Este documento tem duas partes: (A) o **roteiro de demonstração**, na ordem exata em que as telas devem
ser mostradas, e (B) as **perguntas prováveis com resposta e o arquivo onde a resposta se materializa**.

Referências rápidas:

| O quê | Valor |
|---|---|
| URL base | `http://localhost:8080/RestAPIFurb` |
| Swagger UI | `http://localhost:8080/RestAPIFurb/swagger` |
| Swagger JSON | `http://localhost:8080/RestAPIFurb/swagger/v1/swagger.json` |
| Usuário administrador | login `admin` / senha `Furb@2026` |
| Usuário operador (para o 403) | login `operador` / senha `Furb@2026` |
| Banco (DBeaver / pgAdmin / `psql`) | host `localhost`, porta **5433**, banco `prova_suficiencia`, usuário `postgres`, senha `postgres` |
| Serviço do PostgreSQL local | `postgresql-x64-18` (inicialização automática: já está no ar quando a máquina liga) |
| Container do banco (só na alternativa Docker) | `restapifurb-postgres`, publicando a mesma **5433** do host |

---

# A. Roteiro de demonstração em 10 minutos

Antes de começar: confirme que o **PostgreSQL local está no ar na porta 5433**
(`Get-Service postgresql-x64-18`), deixe o Swagger aberto, o Postman com a collection carregada, o
**DBeaver já conectado** ao banco `prova_suficiencia` e o editor aberto na árvore de projetos. **Não** deixe o
token para pegar na hora — pegue de novo só na etapa 7, que é justamente a que prova o requisito 3.

| # | Tempo | Ação | O que dizer / qual requisito prova |
|---|---|---|---|
| **1** | 0:00 | Mostrar o serviço `postgresql-x64-18` no ar (`Get-Service postgresql-x64-18`) e a conexão do DBeaver aberta em `localhost:5433` → banco `prova_suficiencia`, ainda **sem** rodar nada da API | "O PostgreSQL é local, escuta na **5433** e sobe junto com a máquina. O banco existe, mas o schema **não** é criado por SQL manual — quem cria as tabelas é o EF." (string de conexão em `src/RestAPIFurb.Api/appsettings.json`) |
| **2** | 0:30 | `dotnet run --project src/RestAPIFurb.Api` e apontar no log as linhas *"Aplicando migrations do Entity Framework no PostgreSQL"* e *"Inserindo a carga inicial de tipos e equipamentos do enunciado"* | Requisito 2: quem cria as tabelas é o EF (`src/RestAPIFurb.Api/Inicializacao/InicializadorBancoDados.cs`) |
| **3** | 1:00 | `GET http://localhost:8080/RestAPIFurb/saude` → `{"status":"ok"}` | Prova em um segundo que a porta é 8080 e que o prefixo `/RestAPIFurb` está ativo |
| **4** | 1:20 | `GET /RestAPIFurb/equipamentos` | Requisito 1: o JSON sai **idêntico** ao do enunciado, com o envelope `equipamentos` |
| **5** | 2:00 | `psql -h localhost -p 5433 -U postgres -d prova_suficiencia -c "\d equipamentos"` — ou, no DBeaver já aberto, a tabela `equipamentos` com suas colunas e índices | Requisito 2: tabela no plural, colunas em snake_case, `pk_equipamentos`, `fk_equipamentos_tipos_equipamento`, `ix_equipamentos_nome`. Vale abrir `__EFMigrationsHistory`: é a prova de que o schema veio da migration |
| **6** | 3:00 | Abrir o Swagger e mostrar os 4 grupos de endpoints, um `ProducesResponseType` expandido e o botão **Authorize** | Requisito 4 (`src/RestAPIFurb.Api/Configuracoes/ConfiguracaoSwagger.cs`) |
| **7** | 4:00 | `POST /equipamentos` **sem token** → **401** | Requisito 3, primeira metade: o serviço está realmente fechado |
| **8** | 4:30 | `POST /auth/login` com `{"login":"admin","senha":"Furb@2026"}` → copiar o `token`, clicar em **Authorize**, colar | Mostre o corpo `{ token, tipo: "Bearer", expiraEm }` |
| **9** | 5:00 | `POST /equipamentos` com `{"nome":"Imp HP","tipo":{"id":3,"nome":"Impressora"}}` → **201**, `id: 4`, header `Location: /RestAPIFurb/equipamentos/4` | Requisito 1 + 3: mesmo corpo do PDF, mesmo id do PDF |
| **10** | 5:40 | `PUT /equipamentos/1` com `{"nome":"Notebook Dell G15"}` → **200** com o **tipo inalterado**. Em seguida `{}` → **400** e `{"nome":null}` → **400** | O ponto mais delicado do enunciado: atualização parcial sem permitir remoção de atributo |
| **11** | 6:40 | Trilha de erros: repetir o POST do passo 9 → **409**; `GET /equipamentos/999` → **404**; `GET /equipamentos/abc` → **400** | Requisito 1: todos os status são alcançáveis, todos em ProblemDetails |
| **12** | 7:30 | Login como `operador`, `DELETE /equipamentos/4` → **403**. Voltar para `admin`, mesmo DELETE → **200** com `{"success":{"text":"equipamento removido"}}` | Diferença entre autenticação (401) e autorização (403), no mesmo endpoint |
| **13** | 8:20 | `DELETE /tipos/1` → **409** ("Nao e possivel remover um tipo com equipamentos vinculados.") | Integridade referencial: `DeleteBehavior.Restrict` + regra de negócio |
| **14** | 8:50 | Mostrar a árvore `src/`, abrir `src/RestAPIFurb.Dominio/RestAPIFurb.Dominio.csproj` (zero `PackageReference`) e percorrer **um** caso de uso de ponta a ponta: `EquipamentosController.Criar` (3 linhas) → `ComandoCriarEquipamento` → `ComandoCriarEquipamentoHandler` → `EquipamentoRepositorio` | Requisito 5: camadas com dependências apontando para dentro, controller fino e DAO |
| **15** | 9:20 | `POST /equipamentos` com `{"nome":"A","tipo":{"id":1}}` → **400** com `errors.nome` | Requisito 6: validação com mensagem em português |
| **16** | 9:50 | Se sobrar tempo: `dotnet test` | Testes de integração cobrindo a tabela de cenários |

Dois detalhes que evitam susto no passo 1:

- **Se a demonstração começar de uma máquina limpa**, o banco `prova_suficiencia` ainda não existe — e não
  precisa: `Database.MigrateAsync()` cria o banco, aplica a migration e o seed roda em seguida (foi
  verificado na prática). No cliente gráfico, conecte primeiro ao banco de manutenção `postgres` e troque
  para `prova_suficiencia` depois do passo 2.
- **Se a máquina não tiver o PostgreSQL local**, o passo 1 vira `docker compose up -d` (container
  `restapifurb-postgres`), que publica a **mesma porta 5433** do host — a string de conexão não muda e os
  passos 2 a 16 seguem idênticos. Nesse caso o `psql` do passo 5 pode ser chamado sem cliente instalado:
  `docker exec -it restapifurb-postgres psql -U postgres -d prova_suficiencia -c "\d equipamentos"`.

**Fechamento sugerido (uma frase):** "Cada um dos seis requisitos tem um arquivo dono — o mapa está em
`docs/MAPA-REQUISITOS.md`."

---

# B. Perguntas prováveis e respostas

## 1. REST e status HTTP

### Q1. Por que o DELETE devolve 200 e não 204?

Porque **204 No Content, por definição, não pode ter corpo de resposta**, e o enunciado especifica um
corpo literal: `{"success":{"text":"equipamento removido"}}`. Corpo exige um status que permita corpo,
logo 200 OK. Se o enunciado não pedisse esse corpo, o padrão REST usual seria 204.
No código isso aparece em três lugares: a action `Remover` de
`src/RestAPIFurb.Api/Controllers/EquipamentosController.cs` declara
`[ProducesResponseType(typeof(MensagemSucessoDto), StatusCodes.Status200OK)]`; o helper
`LidarComRetornoDelete` de `src/RestAPIFurb.Api/Comum/AcoesBase.cs` responde `Ok(valor)` — 200 **com**
corpo — e o `summary` do método registra exatamente este motivo; e o DTO
`src/RestAPIFurb.Aplicacao/Comum/Dto/MensagemSucessoDto.cs` fixa o formato literal do enunciado em
constantes (`TextoEquipamentoRemovido = "equipamento removido"`). Quem produz o objeto é o
`ComandoExcluirEquipamentoHandler`, que devolve `Result<MensagemSucessoDto>`. A justificativa está
registrada em `docs/DECISOES.md`.

### Q2. Qual a diferença entre PUT e PATCH e por que o PUT desta API é parcial?

Na semântica HTTP, **PUT substitui o recurso inteiro** (o corpo é a nova representação completa) e
**PATCH aplica um conjunto de modificações** (RFC 5789, normalmente com JSON Patch ou JSON Merge Patch).
Pela teoria, atualização parcial deveria ser PATCH. Aqui o verbo é PUT porque **o enunciado fixa o verbo
e, ao mesmo tempo, exige "passar SOMENTE as informações que foram alteradas"**. O contrato do enunciado
prevalece; a implementação faz um *merge* explícito em
`src/RestAPIFurb.Aplicacao/Equipamento/Comandos/ComandoAtualizarEquipamentoHandler.cs`, no bloco marcado
pelo comentário "merge do PUT parcial" (linhas 47–85).
Se a professora perguntar o que eu faria em um projeto real: manteria `PATCH` com `Opcional<T>` e um
`PUT` de substituição total ao lado.

### Q3. Como o `Opcional<T>` distingue campo ausente de campo enviado como `null`? Por que um `string?` não resolveria?

Um `string?` não resolve porque nos dois casos a propriedade termina valendo `null` — a informação
"a chave existia no JSON" é perdida no *model binding*. O truque está no `System.Text.Json`:
**o método `Read` de um conversor só é chamado quando a propriedade existe no documento**. Então:

| Corpo recebido | `Nome.Definido` | `Nome.Valor` | Resultado |
|---|---|---|---|
| `{"tipo":{"id":2}}` | `false` | — | mantém o nome atual |
| `{"nome":"Notebook Dell G15"}` | `true` | `"Notebook..."` | aplica o novo nome |
| `{"nome":null}` | `true` | `null` | **400** — "Nao e permitido remover atributos do equipamento." |
| `{}` | `false` (ambos) | — | **400** — "Informe ao menos um campo para atualizacao." |

Arquivos: `src/RestAPIFurb.Aplicacao/Comum/Opcional.cs` (a `readonly struct`, cujo `default` já significa
"não informado"), `src/RestAPIFurb.Aplicacao/Comum/OpcionalJsonConverterFactory.cs` (o conversor) e
`src/RestAPIFurb.Aplicacao/Equipamento/Requisicoes/AtualizarEquipamentoRequisicao.cs` (as duas
propriedades `Opcional<>` e a propriedade `NenhumCampoInformado`). O conversor é registrado em
`src/RestAPIFurb.Api/Program.cs`, junto com a política camelCase. Quem **lê** `Definido`/`Valor` é um único
arquivo, o `ComandoAtualizarEquipamentoHandler` — ver também a Q60.

### Q4. Por que a lista vazia devolve 200 e não 404?

Porque o recurso pedido é **a coleção**, e a coleção existe — ela apenas não tem itens. 404 significa
"este recurso não existe", o que seria falso e, pior, faria o cliente tratar um estado normal como erro.
A resposta é `200` com `{"equipamentos":[]}`. O comentário em
`src/RestAPIFurb.Aplicacao/Equipamento/Consultas/ConsultarEquipamentosPorFiltroHandler.cs` diz exatamente
isso ("404 aqui seria erro conceitual"), e a action `Listar` em
`src/RestAPIFurb.Api/Controllers/EquipamentosController.cs` declara **um único**
`ProducesResponseType(..., Status200OK)` — não existe 404 previsto para a coleção.

### Q5. Por que `/equipamentos/abc` devolve 400 e `/equipamentos/999` devolve 404?

São erros diferentes: `abc` é uma **requisição mal formada** (o cliente enviou algo que não é um
identificador), enquanto `999` é uma requisição bem formada para um **recurso que não existe**.
A rota principal é `[HttpGet("{id:int}")]`; sem tratamento, `abc` simplesmente não casaria e o ASP.NET
devolveria 404, confundindo os dois casos. Por isso existe a action `IdentificadorNaoNumerico`
(rota `{id}` sem restrição, com `[ApiExplorerSettings(IgnoreApi = true)]`) em
`src/RestAPIFurb.Api/Controllers/EquipamentosController.cs`, que responde 400. Ids `<= 0` caem em
`ValidarIdentificador`, herdado de `src/RestAPIFurb.Api/Comum/AcoesBase.cs`, que também devolve 400 —
**antes** de o mediador ser acionado e, portanto, antes de qualquer acesso ao banco. Esse é um detalhe de
fronteira que vale dizer: um id inválido é erro de **requisição**, então nem chega a existir um caso de uso
para ele.

### Q6. O que é ProblemDetails / RFC 7807?

É o formato padronizado de resposta de erro para APIs HTTP: um JSON com `type` (URI que identifica o tipo
do problema), `title` (rótulo curto e estável), `status`, `detail` (mensagem específica daquela
ocorrência) e `instance` (a URL que falhou), servido com o content type `application/problem+json`.
Nesta API todo erro passa por `src/RestAPIFurb.Api/Comum/FabricaProblemas.cs` — chamada pelos dois únicos
tradutores de erro que existem, o `AcoesBase` (para os `Result` falhos dos handlers) e o
`MiddlewareTratamentoExcecoes` (para o que chega como exceção) —, que ainda acrescenta uma
extensão `traceId` (de `Activity.Current?.Id`) para cruzar o erro visto pelo cliente com a linha do log
do servidor. Erros de validação usam a subclasse `ValidationProblemDetails`, que adiciona o dicionário
`errors` por campo.

### Q7. Por que o POST devolve o header `Location`? Como ele é gerado?

Porque 201 Created significa "criei um recurso novo" e o cliente precisa saber **onde** ele está.
A action chama `LidarComRetornoPost(resultado, nameof(ObterPorId))`, e é o `AcoesBase` que executa
`CreatedAtAction(nomeAcaoLeitura, new { id = resultado.Value.Id }, resultado.Value)`; o ASP.NET resolve a
rota da action de leitura e monta `Location: /RestAPIFurb/equipamentos/4` — já com o path base, porque
`UsePathBase` guardou o prefixo em `Request.PathBase`. Detalhe que costuma render pergunta: o helper é
restrito a `where T : EntidadeDtoBase`, e é essa restrição que permite ler o `Id` do DTO **sem** conhecer o
tipo concreto da resposta. Está em `src/RestAPIFurb.Api/Comum/AcoesBase.cs` e em
`src/RestAPIFurb.Api/Controllers/EquipamentosController.cs` (`Criar`); o mesmo padrão aparece em
`TiposEquipamentoController.Criar` e em `AutenticacaoController.Registrar`.

### Q8. Por que a resposta não traz `dataCriacao` e `dataAtualizacao`, se as colunas existem?

Porque são coisas diferentes: as colunas atendem a regra de negócio de auditoria mínima, e o **contrato
JSON do enunciado tem exatamente três campos** (`id`, `nome`, `tipo`). Se o controller serializasse a
entidade, os dois campos vazariam e o JSON deixaria de bater com o PDF. É justamente por isso que existe
um DTO de resposta: `src/RestAPIFurb.Aplicacao/Equipamento/Dto/EquipamentoDto.cs` — uma classe selada com
exatamente três propriedades (`Id`, herdado de `EntidadeDtoBase`, mais `Nome` e `Tipo`), cujo `summary` fixa
o formato do enunciado; não existe propriedade onde `dataCriacao` pudesse entrar. As propriedades existem na entidade
`src/RestAPIFurb.Dominio/Entidades/Equipamento.cs` (`DataCriacao`, `DataAtualizacao`) e são mapeadas em
`src/RestAPIFurb.Infraestrutura/Configuracoes/EquipamentoConfiguracao.cs`.

### Q9. Quais status a API alcança e onde cada um nasce?

| Status | Onde nasce |
|---|---|
| 200 | `LidarComRetornoGet` / `Put` / `Delete` / `Ok` do `AcoesBase` (GET, PUT, DELETE, login) |
| 201 | `LidarComRetornoPost` do `AcoesBase`, que chama `CreatedAtAction(...)` (POST de equipamento, tipo e usuário) |
| 400 | quatro origens: `InvalidModelStateResponseFactory` (DataAnnotations); erro tipado `RequisicaoInvalida` devolvido por um handler (corpo de PUT vazio, campo anulado, tipo não identificável); `RegraDeNegocioException` lançada por uma invariante de entidade; e `ValidarIdentificador` / `IdentificadorNaoNumerico`, no próprio controller |
| 401 | `JwtBearerEvents.OnChallenge` (token ausente, inválido ou expirado) e o erro tipado `CredenciaisInvalidas` (login/senha errados) |
| 403 | `JwtBearerEvents.OnForbidden`, disparado por `[Authorize(Roles = ...)]` |
| 404 | erro tipado `EntidadeNaoExiste`, criado por `FabricaErros` |
| 409 | erro tipado `Conflito` e, como rede de segurança, `DbUpdateException` |
| 500 | Ramo `_ =>` do `MiddlewareTratamentoExcecoes`, com mensagem genérica fora de Development |

Há **dois** tradutores, e a divisão é proposital: o que o handler **decide** volta como `Result` falho e é
traduzido pela tabela `erro → status` do método `LidarComFalha`, em
`src/RestAPIFurb.Api/Comum/AcoesBase.cs`; o que **estoura** (invariante de entidade, violação de índice
único, falha inesperada) sobe como exceção e é traduzido pelo `switch` de expressão do método
`MontarProblema`, em `src/RestAPIFurb.Api/Middlewares/MiddlewareTratamentoExcecoes.cs`. Os dois montam o
corpo pela mesma `FabricaProblemas`, e é por isso que o formato do erro é idêntico nos dois caminhos.

---

## 2. ORM e banco

### Q10. O que o EF gerou na migration? Mostre a relação entre a classe de configuração e o SQL.

A migration `src/RestAPIFurb.Infraestrutura/Migrations/20260809142000_CriacaoEsquemaInicial.cs` é gerada a
partir do modelo, e o modelo é montado pelas classes `IEntityTypeConfiguration<T>`. A correspondência é
linha a linha:

| Em `EquipamentoConfiguracao.cs` | Na migration |
|---|---|
| `ToTable("equipamentos")` | `CreateTable(name: "equipamentos", ...)` |
| `HasKey(e => e.Id).HasName("pk_equipamentos")` | `table.PrimaryKey("pk_equipamentos", x => x.id)` |
| `Property(e => e.Nome).HasColumnName("nome").HasMaxLength(120).IsRequired()` | `nome = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false)` |
| `Property(e => e.DataCriacao).HasColumnName("data_criacao")` | `data_criacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)` |
| `HasOne(...).HasConstraintName("fk_equipamentos_tipos_equipamento").OnDelete(DeleteBehavior.Restrict)` | `table.ForeignKey(name: "fk_equipamentos_tipos_equipamento", ..., onDelete: ReferentialAction.Restrict)` |
| `HasIndex(e => e.Nome).HasDatabaseName("ix_equipamentos_nome")` | `CreateIndex(name: "ix_equipamentos_nome", ...)` |
| `ValueGeneratedOnAdd()` | `.Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn)` |

Detalhe honesto para citar antes de ser perguntado: o índice `IX_equipamentos_tipo_equipamento_id` **não**
foi escrito por mim — o EF cria automaticamente um índice sobre a coluna de FK. Os índices com nome em
minúsculas (`ix_`, `uk_`) são os que eu nomeei explicitamente.

### Q11. Como fica a nomenclatura de banco e por que ela é declarada à mão?

| Classe (singular) | Tabela (plural) |
|---|---|
| `Equipamento` | `equipamentos` |
| `TipoEquipamento` | `tipos_equipamento` |
| `Usuario` | `usuarios` |

Colunas em snake_case (`tipo_equipamento_id`, `senha_hash`, `data_criacao`). Não usei nenhum pacote de
convenção automática de nomes: cada mapeamento está escrito em
`src/RestAPIFurb.Infraestrutura/Configuracoes/` (um arquivo por entidade), aplicados de uma vez por
`ApplyConfigurationsFromAssembly(...)` em `src/RestAPIFurb.Infraestrutura/Contexto/ContextoRestApiFurb.cs`.
A razão é exatamente esta arguição: o mapeamento precisa ser visível e defensável, não mágico.

### Q12. O que é o `Include` e o que aconteceria sem ele?

`Include(e => e.Tipo)` diz ao EF para trazer o tipo na **mesma consulta**, com um JOIN. Sem ele, a
propriedade de navegação `Tipo` viria `null` (o EF Core não faz *lazy loading* sem o pacote de proxies) e
o mapeador falharia — de propósito: `src/RestAPIFurb.Aplicacao/Equipamento/Mapeadores/MapeadorEquipamento.cs` lança
`InvalidOperationException` com a mensagem "Verifique se a consulta usa Include(e => e.Tipo)". É uma falha
de programação, não erro do cliente, então virou 500 e não uma exceção de negócio. Os dois métodos de
leitura de `src/RestAPIFurb.Infraestrutura/Repositorios/EquipamentoRepositorio.cs` usam `Include`, porque
o contrato JSON exige o objeto `tipo` aninhado.

### Q13. Por que `AsNoTracking` na listagem e sem `AsNoTracking` no obter por id?

`AsNoTracking` desliga o *change tracker*: o EF não guarda um instantâneo de cada entidade para comparar
depois. Na listagem isso é puro ganho (menos memória, menos trabalho) porque os objetos só serão
serializados e descartados. Já `ObterPorIdAsync` alimenta o PUT e o DELETE: ali eu **preciso** que a
instância esteja rastreada, para que `SaveChangesAsync` descubra o que mudou e gere o `UPDATE`/`DELETE`
correto. Está comentado assim em `src/RestAPIFurb.Infraestrutura/Repositorios/EquipamentoRepositorio.cs`
e declarado no contrato `src/RestAPIFurb.Dominio/Repositorios/IEquipamentoRepositorio.cs`.
`ExisteComNomeETipoAsync` também usa `AsNoTracking`, por ser só uma verificação.

### Q14. Por que o seed insere um equipamento por vez e para que serve o `setval`?

Um `SaveChangesAsync` por equipamento garante a **ordem** de geração dos ids (1, 2, 3) sem eu precisar
informar chaves explicitamente — assim o POST de exemplo do enunciado ("Imp HP") recebe o id 4, igual ao
PDF. O `setval` é a defesa contra a armadilha clássica do PostgreSQL: se algum dia alguém inserir ids
explícitos (seed ou carga manual), a *sequence* de identity continua no valor antigo e o próximo INSERT
falha com violação de chave primária. O comando
`SELECT setval(pg_get_serial_sequence('<tabela>','id'), COALESCE((SELECT MAX(id) FROM <tabela>), 1))`
realinha a sequence com o maior id existente; é idempotente e barato, então roda sempre.
Tudo em `src/RestAPIFurb.Api/Inicializacao/InicializadorBancoDados.cs` (métodos
`SemearTiposEEquipamentosAsync` e `SincronizarSequenciasAsync`). O seed inteiro é idempotente: cada bloco
só insere se a tabela estiver vazia.

### Q15. Como o `DeleteBehavior.Restrict` aparece no banco e o que ele impede?

Na configuração é `OnDelete(DeleteBehavior.Restrict)`; na migration virou
`onDelete: ReferentialAction.Restrict`; no PostgreSQL isso é a FK
`fk_equipamentos_tipos_equipamento` **sem** `ON DELETE CASCADE` — ou seja, o banco recusa apagar um tipo
que ainda tem equipamentos. Isso impede a perda silenciosa de dados: sem `Restrict`, apagar o tipo
"Computador" levaria embora dois equipamentos. A API valida antes, em
`src/RestAPIFurb.Aplicacao/TipoEquipamento/Comandos/ComandoExcluirTipoEquipamentoHandler.cs` (consulta
`PossuiEquipamentosVinculadosAsync` e devolve `Result.Fail(FabricaErros.TipoComEquipamentosVinculados())`,
que o `AcoesBase` traduz para 409 com mensagem útil); a FK é a garantia final, válida até para quem mexer no
banco por fora da API.

### Q16. Por que existe um índice único no nome do tipo, se o handler já verifica duplicidade?

Porque verificação em código e restrição no banco resolvem problemas diferentes. A verificação prévia em
`ComandoCriarTipoEquipamentoHandler` existe para devolver **409 com uma mensagem clara**
("Ja existe um tipo de equipamento chamado 'X'."). O índice `uk_tipos_equipamento_nome`, declarado em
`src/RestAPIFurb.Infraestrutura/Configuracoes/TipoEquipamentoConfiguracao.cs`, é a rede de segurança:
duas requisições simultâneas podem passar pela verificação, mas só uma sobrevive ao `INSERT`. A segunda
estoura `DbUpdateException`, que o middleware traduz para 409 também.

### Q17. O `SaveChanges` é transacional? Onde isso importa neste projeto?

Sim: `SaveChangesAsync` envolve todos os comandos pendentes em uma transação implícita — ou tudo é
gravado, ou nada. Isso importa no `POST /equipamentos` quando o tipo é informado **só por nome** e não
existe: o handler cria o tipo e o equipamento e chama **um único**
`unidadeDeTrabalho.SalvarAlteracoesAsync(...)`. As duas tabelas são gravadas juntas; se o equipamento
falhasse, o tipo não ficaria órfão. Ver
`src/RestAPIFurb.Aplicacao/Equipamento/Comandos/ComandoCriarEquipamentoHandler.cs` com
`src/RestAPIFurb.Aplicacao/Equipamento/Validacoes/ValidacoesEquipamento.cs` (`ResolverTipoAsync`) e
`src/RestAPIFurb.Infraestrutura/Repositorios/UnidadeDeTrabalho.cs`.

---

## 3. Autenticação e JWT

### Q18. Como o JWT é validado a cada requisição e por que ele não precisa de sessão no servidor?

O token é **autocontido**: ele carrega as próprias informações do usuário e uma assinatura HMAC-SHA256
calculada com o segredo do servidor. A cada requisição, o middleware do `AddJwtBearer` lê o header
`Authorization: Bearer <token>`, **recalcula a assinatura** com o mesmo segredo e compara; depois confere
emissor, audiência e validade. Se tudo confere, ele monta o `ClaimsPrincipal` a partir das claims do
próprio token. Como nada disso consulta banco nem memória compartilhada, **não existe sessão no
servidor** — qualquer instância da API valida qualquer token, o que torna o serviço escalável
horizontalmente. Configuração em `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoAutenticacao.cs`
(`TokenValidationParameters` com `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`,
`ValidateIssuerSigningKey` e `ClockSkew = TimeSpan.Zero`).

### Q19. O que vai dentro do token? Dá para ler o conteúdo? O que não pode ir nele?

Vão cinco claims, montadas em `src/RestAPIFurb.Infraestrutura/Seguranca/GeradorTokenJwt.cs`:

| Claim | Conteúdo | Para que serve |
|---|---|---|
| `sub` | id do usuário | `GET /auth/eu` descobre quem chama sem receber id nenhum |
| `unique_name` | login | `NameClaimType`, aparece em `User.Identity.Name` |
| `email` | e-mail | informação de apoio |
| `role` | `ADMINISTRADOR` ou `OPERADOR` | é a claim que `[Authorize(Roles = ...)]` consulta |
| `jti` | GUID único do token | permitiria uma lista de revogação futura sem mudar o formato |

Mais `iss`, `aud`, `nbf` e `exp`, preenchidos pelo `JwtSecurityToken`.
**Sim, dá para ler**: o payload é apenas Base64Url, não criptografia — cole o token em `jwt.io` e ele
aparece inteiro. A assinatura garante **integridade e autenticidade**, não sigilo. Por isso **nunca** vão
ali senha, hash de senha ou qualquer dado sensível — e é isso que a lista de `Claim` de
`GeradorTokenJwt.Gerar` mostra na prática: só id, login, e-mail, perfil e `jti`. O método recebe a entidade
`Usuario` inteira, mas **não lê** `SenhaHash` em nenhum ponto.

### Q20. Qual a diferença entre 401 e 403 e onde cada um acontece nesta API?

**401 Unauthorized** = "não sei quem você é" (na prática: falha de *autenticação*). **403 Forbidden** =
"sei quem você é, e você não tem permissão" (falha de *autorização*).

| Situação | Status | Onde |
|---|---|---|
| `POST /equipamentos` sem header `Authorization` | 401 | `JwtBearerEvents.OnChallenge` |
| Token expirado, forjado ou com assinatura inválida | 401 | idem |
| `POST /auth/login` com senha errada | 401 | erro tipado `CredenciaisInvalidas` devolvido pelo `ComandoAutenticarUsuarioHandler` → traduzido pelo `AcoesBase` |
| Token válido de `OPERADOR` em `DELETE /equipamentos/{id}` | 403 | `[Authorize(Roles = PerfisUsuario.Administrador)]` → `OnForbidden` |

Os dois eventos estão em `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoAutenticacao.cs`; sem eles o
ASP.NET devolveria 401/403 com **corpo vazio**, e a API perderia a uniformidade do ProblemDetails.
O usuário `operador` existe no seed exatamente para tornar o 403 demonstrável.

### Q21. Por que BCrypt e não SHA-256? O que é salt e fator de trabalho?

SHA-256 foi projetado para ser **rápido** — e velocidade é justamente o que ajuda quem faz força bruta:
uma GPU testa bilhões de SHA-256 por segundo. BCrypt é **deliberadamente lento** e tem **fator de
trabalho** (custo) ajustável: cada incremento **dobra** o tempo de calcular um hash. Aqui o fator é 11
(`FatorDeTrabalho` em `src/RestAPIFurb.Infraestrutura/Seguranca/ServicoHashSenha.cs`).
**Salt** é um valor aleatório concatenado à senha antes do hash: com salt, duas pessoas com a senha
`Furb@2026` produzem hashes **diferentes**, o que inutiliza *rainbow tables*. No BCrypt o salt e o fator
ficam gravados dentro da própria string do hash (formato `$2a$11$...`), então a verificação não precisa de
nenhuma coluna extra na tabela.

### Q22. Por que o login errado devolve uma mensagem genérica?

Porque responder "login não existe" e "senha incorreta" de formas diferentes permitiria **enumerar
usuários**: um atacante descobriria quais logins existem só olhando a mensagem. Em
`src/RestAPIFurb.Aplicacao/Usuario/Comandos/ComandoAutenticarUsuarioHandler.cs` as duas situações caem no
**mesmo** `if` e devolvem o **mesmo** `Result.Fail(FabricaErros.CredenciaisInvalidas())`, que resulta em 401
com "Login ou senha invalidos." — a mensagem tem origem única na fábrica de erros.
No mesmo espírito, `ServicoHashSenha.Verificar` retorna `false` (401) em vez de estourar 500 quando o
hash armazenado está corrompido.

### Q23. Por que `ClockSkew = TimeSpan.Zero`?

O padrão do ASP.NET Core é uma tolerância de **5 minutos** de diferença de relógio, o que significa que um
token expirado continuaria sendo aceito por até cinco minutos. Com `ClockSkew = TimeSpan.Zero` a expiração
é exata: um segundo depois do `exp`, o token é recusado com 401. Isso é o que torna o cenário
"token expirado → 401" testável de forma determinística. Em
`src/RestAPIFurb.Api/Configuracoes/ConfiguracaoAutenticacao.cs`.

### Q24. Como `[Authorize(Roles = "ADMINISTRADOR")]` sabe qual claim olhar?

Por duas peças que precisam combinar. Na emissão, o perfil vai na claim `role`
(`ClaimsJwt.Perfil` em `src/RestAPIFurb.Aplicacao/Seguranca/ClaimsJwt.cs`). Na validação,
`TokenValidationParameters.RoleClaimType = ClaimsJwt.Perfil` e, principalmente,
`MapInboundClaims = false` — sem isso o ASP.NET traduziria os nomes curtos do JWT para as URIs longas do
WS-Federation (`http://schemas.microsoft.com/ws/2008/06/identity/claims/role`), e o nome que sai na
emissão deixaria de ser o nome que chega na leitura. É uma origem clássica de bug de autorização
("por que meu `[Authorize(Roles=...)]` sempre dá 403?").

### Q25. O perfil é `string` e não `enum`. Por quê?

Por dois motivos práticos. (1) `[Authorize(Roles = ...)]` exige uma **expressão constante em tempo de
compilação**, o que um membro de enum não satisfaz sem conversão — daí as `const string` de
`src/RestAPIFurb.Dominio/Entidades/PerfisUsuario.cs`, usadas literalmente no atributo
(`[Authorize(Roles = PerfisUsuario.Administrador)]`, no `DELETE` de `EquipamentosController`).
(2) O valor gravado na coluna `perfil` fica legível ao inspecionar a tabela no DBeaver ou no `psql`, o que
ajuda na demonstração. A segurança não é perdida: o valor é validado no DTO
(`[RegularExpression("^(ADMINISTRADOR|OPERADOR)$")]`), na entidade (`Usuario.ExigirPerfil`) e no banco
(check constraint `ck_usuarios_perfil`).

---

## 4. Swagger

### Q26. Como o Swagger sabe os status possíveis e os exemplos de cada campo?

Nada é escrito à mão no arquivo OpenAPI — ele é **derivado do código** por quatro caminhos:

| Fonte no código | O que aparece na UI |
|---|---|
| `[ProducesResponseType(typeof(X), StatusCodes.Status409Conflict)]` | a lista de respostas possíveis e o schema de cada uma |
| `/// <summary>`, `/// <param>`, `/// <response code="...">` | o título da operação, a descrição de cada parâmetro e o texto de cada status |
| `/// <example>Imp HP</example>` nos DTOs | o valor pré-preenchido no "Try it out" |
| DataAnnotations (`[Required]`, `[StringLength]`, `[Range]`) | `required`, `minLength`/`maxLength`, `minimum` no schema |

Os XML docs só existem porque `Directory.Build.props` define
`<GenerateDocumentationFile>true</GenerateDocumentationFile>` (com `<NoWarn>$(NoWarn);1591</NoWarn>`), e
são carregados por `IncluirComentariosXml` para **dois** assemblies — o da Api (controllers) e o da
Aplicação (DTOs) — em `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoSwagger.cs`.

Detalhe honesto para dizer antes de ser perguntado: no documento OpenAPI atual cada operação tem
`summary`, `parameters` com descrição, `requestBody` com exemplos e a descrição de **cada** status em
`responses` — mas o campo `description` da operação está vazio, porque ele é alimentado pelo bloco
`<remarks>` do XML doc, e nenhuma action declara um. Abra `docs/swagger.json` no `PUT /equipamentos/{id}` e confira:
existe o `summary` "Atualiza parcialmente um equipamento.", existe a descrição do parâmetro `id` e existem
as descrições em português dos cinco status escritos com `<response>` (200, 400, 401, 404 e 409 — o 500 sai
com o texto padrão "Internal Server Error") — e não existe `description` no nível da operação.
As explicações longas
migraram para este documento e para `docs/DECISOES.md`; os comentários `//` dentro dos métodos continuam
no código.

### Q27. Como o botão **Authorize** funciona?

`AddSecurityDefinition("Bearer", ...)` declara um esquema `SecuritySchemeType.Http` com
`Scheme = "bearer"` e `BearerFormat = "JWT"`, e `AddSecurityRequirement(...)` aplica esse esquema aos
endpoints. Resultado: a UI mostra o cadeado, e o token colado passa a ser enviado como
`Authorization: Bearer <token>` automaticamente em toda requisição — o prefixo `Bearer` é adicionado pela
própria UI, então só se cola o token puro. Em
`src/RestAPIFurb.Api/Configuracoes/ConfiguracaoSwagger.cs`. A descrição do documento
(`OpenApiInfo.Description`) traz o passo a passo de 4 linhas para a professora seguir sozinha.

### Q28. Por que o `Opcional<T>` precisou de um `MapType` no Swagger?

Porque, por reflexão, o Swashbuckle descreveria `Opcional<string?>` como um **objeto com as propriedades
`definido` e `valor`** — que não é nada parecido com o que o cliente realmente envia
(`{"nome":"Notebook Dell G15"}`). Os dois `opcoes.MapType<...>(...)` em
`src/RestAPIFurb.Api/Configuracoes/ConfiguracaoSwagger.cs` substituem o schema pelo tipo interno (string /
objeto `{id, nome}`) e aproveitam para documentar a semântica: *"Quando ausente, o valor atual é mantido.
Enviar null resulta em HTTP 400."*

### Q29. Por que o Swagger está habilitado fora de `Development` e por que o endpoint é relativo?

Habilitado sempre **de propósito**: a professora vai abrir a URL diretamente, e um `if (IsDevelopment())`
faria a página desaparecer em qualquer publicação. O `SwaggerEndpoint` usa caminho **relativo**
(`"v1/swagger.json"`, montado a partir de `ConfiguracaoSwagger.NomeDocumento`) porque um caminho absoluto
como `/swagger/v1/swagger.json` ignoraria o `UsePathBase` e a UI carregaria vazia sob `/RestAPIFurb`.
Ver o bloco `app.UseSwagger`/`app.UseSwaggerUI` em `src/RestAPIFurb.Api/Program.cs`.

---

## 5. Arquitetura e camadas

### Q30. Por que o controller recebe e devolve DTO e nunca a entidade?

Quatro razões concretas, todas verificáveis neste projeto:
1. **Contrato**: a entidade tem `DataCriacao`/`DataAtualizacao`; o JSON do enunciado não pode ter. O DTO
   define exatamente `id`, `nome`, `tipo` (`EquipamentoDto`).
2. **Segurança**: `Usuario` tem `SenhaHash`. Serializar a entidade vazaria o hash; `UsuarioDto`
   não tem esse campo.
3. **Encapsulamento**: as entidades têm `private set` e só mudam por métodos (`AlterarNome`,
   `AlterarTipo`); um desserializador precisaria de setters públicos, o que destruiria as invariantes.
4. **Acoplamento**: mudar a tabela deixaria de quebrar o contrato público da API.

Vale distinguir os dois lados: o que **entra** é uma `*Requisicao` (classe com DataAnnotations, em
`Equipamento/Requisicoes/`) e o que **sai** é um `*Dto` (classe selada de propriedades `init`, em
`Equipamento/Dto/`). A tradução é manual (sem AutoMapper, para não haver mágica na arguição) em
`src/RestAPIFurb.Aplicacao/Equipamento/Mapeadores/MapeadorEquipamento.cs`,
`TipoEquipamento/Mapeadores/MapeadorTipoEquipamento.cs` e `Usuario/Mapeadores/MapeadorUsuario.cs`.
Nenhuma assinatura de action em `EquipamentosController` menciona `Equipamento` — e nenhum handler devolve
entidade: a assinatura deles é `Result<EquipamentoDto>`.

### Q31. O que é DAO/repositório e qual problema resolve? Qual a diferença entre repositório e unidade de trabalho?

**Repositório (DAO)** é o objeto que concentra o acesso a dados de um agregado: ele responde "quais são?",
"existe?", "guarde isso" e **nada mais** — nenhuma regra de negócio. O problema que resolve é
acoplamento: sem ele, `ComandoCriarEquipamentoHandler` teria `DbContext`, LINQ e `Include` no meio das
regras, e trocar de ORM ou testar sem banco exigiria reescrever a regra.

A diferença é o **escopo da responsabilidade**:

| | Repositório | Unidade de trabalho |
|---|---|---|
| Escopo | um agregado (`Equipamento`) | a requisição inteira |
| Faz | consulta e marca intenções (`Add`/`Update`/`Remove`) | confirma tudo de uma vez (`SaveChangesAsync`) |
| Sem ele | regra de negócio conheceria SQL | cada repositório salvaria sozinho, sem atomicidade entre tabelas |

Interfaces em `src/RestAPIFurb.Dominio/Repositorios/` (`IEquipamentoRepositorio`, `IUnidadeDeTrabalho`);
implementações em `src/RestAPIFurb.Infraestrutura/Repositorios/`. Ponto-chave: **a interface fica no
Domínio e a implementação na Infraestrutura** — é a inversão de dependência que permite ao Domínio
ignorar o EF.

### Q32. Por que o Domínio não referencia nada? O que aconteceria se ele referenciasse o EF?

`src/RestAPIFurb.Dominio/RestAPIFurb.Dominio.csproj` **não tem um único `PackageReference`** — o comentário
no arquivo diz que, se aparecer um, a regra de dependência foi violada. As consequências de referenciar o
EF ali seriam: (1) a regra de negócio passaria a depender de uma decisão de infraestrutura, e trocar
PostgreSQL por outro banco viraria alteração de domínio; (2) o Domínio ficaria intestável sem o EF
carregado; (3) a seta de dependência inverteria — em vez de `Infraestrutura → Domínio`, o Domínio
começaria a conhecer quem deveria servi-lo. É exatamente por isso que
`RegraDeNegocioException` carrega uma flag `EhConflito` em vez de um status HTTP: o Domínio não conhece
HTTP, e quem traduz é o middleware da Api.

### Q33. Por que a Infraestrutura referencia a Aplicação?

Porque duas interfaces implementadas na Infraestrutura são **declaradas na Aplicação**:
`IServicoHashSenha` e `IGeradorTokenJwt` (em `src/RestAPIFurb.Aplicacao/Seguranca/`). Elas vivem ali
porque quem as consome é um caso de uso — `ComandoRegistrarUsuarioHandler` precisa "gerar hash" e
`ComandoAutenticarUsuarioHandler` precisa "verificar hash" e "emitir token", ambos sem saber que existem
BCrypt e `JwtSecurityTokenHandler`. As implementações
(`ServicoHashSenha`, `GeradorTokenJwt`) são detalhes técnicos, logo Infraestrutura. A seta continua
apontando **para dentro** (`Infraestrutura → Aplicação → Domínio`); o que não existe, e não pode existir,
é a seta contrária. Confira em `src/RestAPIFurb.Infraestrutura/RestAPIFurb.Infraestrutura.csproj`.

### Q34. Como o `UsePathBase` produz a URL `/RestAPIFurb` e por que `UseRouting` vem depois dele?

`app.UsePathBase("/RestAPIFurb")` **recorta** o prefixo de `Request.Path` e o guarda em
`Request.PathBase`. A partir daí, uma chamada a `/RestAPIFurb/equipamentos` chega ao roteamento como
`/equipamentos` — que é exatamente o `[Route("equipamentos")]` do controller. É por isso que nenhuma rota
repete o prefixo.

A ordem importa porque o roteamento compara o caminho **como ele está naquele momento**: se `UseRouting`
rodasse antes, ele veria `/RestAPIFurb/equipamentos` e não casaria nada (404 em tudo). Como o
`WebApplication` insere `UseRouting` automaticamente quando ele não é chamado, `src/RestAPIFurb.Api/Program.cs`
o chama **explicitamente** depois do `UsePathBase`, justamente para não depender dessa inserção
automática. O `PathBase` preservado também é o que faz o header `Location` e o campo `instance` do
ProblemDetails saírem com o prefixo correto (`FabricaProblemas.Criar` concatena `PathBase + Path`).

### Q35. O que é injeção de dependência e qual o tempo de vida de cada serviço registrado?

Injeção de dependência é entregar a uma classe, pelo construtor, as colaborações de que ela precisa, em
vez de ela mesma instanciá-las. Aqui todo construtor recebe **interfaces**, nunca classes concretas — é o
que permite testar `ComandoCriarEquipamentoHandler` com repositórios sobre SQLite (ou dubles) e trocar a
implementação sem tocar na regra. O registro está em
`src/RestAPIFurb.Api/Configuracoes/ConfiguracaoInjecaoDependencia.cs`:

| Serviço | Tempo de vida | Por quê |
|---|---|---|
| `ContextoRestApiFurb` | **Scoped** (via `AddDbContext`) | o `DbContext` tem estado (change tracker) e **não** é thread-safe; um por requisição |
| `IEquipamentoRepositorio`, `ITipoEquipamentoRepositorio`, `IUsuarioRepositorio`, `IUnidadeDeTrabalho` | **Scoped** | dependem do contexto; se fossem Singleton, prenderiam um contexto morto (*captive dependency*) |
| `IMediator` e **todos os handlers** | **Scoped** (`opcoes.ServiceLifetime = ServiceLifetime.Scoped` no `AddMediator`) | dependem dos repositórios, logo o escopo tem de acompanhar o do `DbContext`. Nenhum handler aparece no arquivo: quem escreve esses registros é o gerador de código do Mediator, em tempo de compilação |
| `IPipelineBehavior<,>` → `RegistroLogBehavior<,>` e `ValidacaoDataAnnotationsBehavior<,>` | **Scoped**, registrados como *open generic* | são resolvidos uma vez por mensagem despachada, e a **ordem de registro é a ordem de execução** (log por fora, validação por dentro) |
| `IServicoHashSenha`, `IGeradorTokenJwt` | **Singleton** | são funções puras sobre configuração imutável, sem estado por requisição — criar um por requisição seria desperdício |

Detalhe importante: `InicializadorBancoDados.ExecutarAsync` cria um `CreateScope()` explícito, porque o
provedor **raiz** não pode resolver serviços Scoped diretamente.

Se a pergunta vier na forma "onde estão registrados os serviços de aplicação?", a resposta é que **eles não
existem mais**: no lugar dos três `AddScoped<I*Servico, *Servico>` há uma linha só, `AdicionarMediador()`.

### Q36. Onde exatamente está a regra de negócio? Prove que o controller não tem nenhuma.

Cada regra está no **handler do caso de uso a que ela pertence**, dentro de
`src/RestAPIFurb.Aplicacao/Equipamento/`, e o que é comum a dois handlers está em um arquivo só:

| Regra | Arquivo |
|---|---|
| 400 para corpo de PUT vazio e para campo enviado como `null` | `Comandos/ComandoAtualizarEquipamentoHandler.cs`, bloco "merge do PUT parcial" (linhas 47–85) |
| As três mensagens do PUT (`MensagemPutVazio`, `MensagemRemocaoProibida`, `MensagemTipoNaoIdentificado`) | `Validacoes/ValidacoesEquipamento.cs`, constantes no topo da classe |
| Tabela de resolução do tipo do enunciado: 404 para `tipo.id` inexistente, reaproveitar/criar por nome, 400 quando o tipo não é identificável | `Validacoes/ValidacoesEquipamento.cs`, método `ResolverTipoAsync`, com os três ramos comentados |
| 409 de nome repetido no mesmo tipo | `Validacoes/ValidacoesEquipamento.cs`, `GarantirQueNaoHaDuplicidadeAsync`, chamado pelos handlers de criar e de atualizar |
| Texto de cada mensagem de erro | `Comum/Erros/FabricaErros.cs` |

A prova de que o controller não tem regra é a própria contagem de linhas: a action `Criar` tem **três** —
montar o comando, `mediador.Send(...)`, `LidarComRetornoPost(...)`. Ele não tem `if` de negócio, não tem
repositório e nem `try/catch`: as exceções sobem até o `MiddlewareTratamentoExcecoes` e as falhas previstas
voltam como `Result`, traduzido pelo `AcoesBase`. As únicas decisões que sobraram no controller são
estritamente HTTP: `ValidarIdentificador` (id `<= 0` é erro de requisição, não de negócio),
`IdentificadorNaoNumerico`, a escolha do status e, no POST, o nome da action que monta o `Location`.

Ganho concreto da mudança em relação ao serviço anterior: um serviço com cinco métodos tinha, no
construtor, a **união** das dependências de todos eles. Agora cada handler declara só o que usa —
`ConsultarEquipamentosPorFiltroHandler` recebe **um** repositório, enquanto
`ComandoCriarEquipamentoHandler` recebe dois mais a unidade de trabalho. A assinatura passou a dizer a
verdade sobre o que o caso de uso toca.

---

## 6. Validações

### Q37. Onde ficam as validações e por que em mais de uma camada?

Em três frentes, de propósito — cada uma protege contra uma falha diferente:

| Camada | Exemplo | Protege contra |
|---|---|---|
| **Requisição** (DataAnnotations) | `[StringLength(Equipamento.TamanhoMaximoNome, MinimumLength = Equipamento.TamanhoMinimoNome)]` em `CriarEquipamentoRequisicao.Nome` | entrada errada do cliente; devolve **400** com `errors` e documenta o schema no Swagger |
| **Entidade** (invariantes) | `Equipamento.AlterarNome` lança `RegraDeNegocioException` | alguém criar a entidade por outro caminho (seed, teste, novo caso de uso) e burlar a requisição |
| **Banco** (ORM) | `HasMaxLength(120)`, `IsRequired()`, `uk_tipos_equipamento_nome`, `ck_usuarios_perfil` | escrita concorrente e qualquer acesso feito **por fora** da API |

Há ainda uma **quarta passagem**, que não é uma camada nova e sim a mesma regra reavaliada em outro ponto:
`ValidacaoDataAnnotationsBehavior` roda as mesmas anotações dentro do pipeline do mediador. Para uma
requisição HTTP ela é redundante (o `[ApiController]` já barrou antes da action); ela existe para o caso de
alguém despachar um comando **por código**, sem passar por HTTP — ver a Q57.

O valor está na **consistência entre as três**: `Equipamento.TamanhoMaximoNome = 120` é a mesma constante
usada no `[StringLength]` do DTO e no `HasMaxLength` da configuração EF — não há três números soltos que
possam divergir. O perfil do usuário é o caso mais completo: regex no DTO, `ExigirPerfil` na entidade e
check constraint no banco.

### Q38. Como o 400 automático do `[ApiController]` funciona e por que ele foi personalizado?

`[ApiController]` liga a validação automática do `ModelState`: se qualquer DataAnnotation falhar, a action
**nem é executada** e o framework devolve 400 com `ValidationProblemDetails`. O padrão, porém, vem com
título em inglês, sem `traceId` e com as chaves do dicionário `errors` em PascalCase (`"Nome"`), o que
brigaria com o resto do JSON em camelCase. Por isso
`src/RestAPIFurb.Api/Configuracoes/ConfiguracaoValidacaoModelo.cs` substitui
`ApiBehaviorOptions.InvalidModelStateResponseFactory`: título em português, `traceId`, `instance` com
`PathBase`, content type `application/problem+json` e as chaves normalizadas para camelCase (o método
`NormalizarChave` também remove o prefixo `$.` que o System.Text.Json usa em erros de desserialização).

### Q39. E uma regra que depende de dois campos ao mesmo tempo?

DataAnnotations avaliam uma propriedade por vez, então não dão conta de *"o tipo pode vir por `id` **ou**
por `nome`, mas não pode vir vazio"*. Para isso a requisição implementa `IValidatableObject`:
`CriarEquipamentoRequisicao.Validate(...)` (em
`src/RestAPIFurb.Aplicacao/Equipamento/Requisicoes/CriarEquipamentoRequisicao.cs`) verifica
`Tipo.Id > 0` e `Tipo.Nome` preenchido e, se nenhum dos dois vier, devolve o `ValidationResult`
"Informe o id ou o nome do tipo do equipamento." associado ao campo `Tipo` — que sai como **400** no mesmo
dicionário `errors`. A mesma regra existe na camada de aplicação
(`ValidacoesEquipamento.MensagemTipoNaoIdentificado`, devolvida por `ResolverTipoAsync`), para o caminho do
PUT, que não passa por essa requisição.

---

## 7. Perguntas difíceis e pegadinhas

### Q40. O que acontece se dois usuários criarem o mesmo equipamento ao mesmo tempo?

Existe uma janela de corrida real: as duas requisições podem passar por
`ValidacoesEquipamento.GarantirQueNaoHaDuplicidadeAsync` antes de qualquer uma gravar, porque a verificação
e o `INSERT` não são atômicos. A resposta honesta tem duas camadas:
1. **Neste projeto**, `nome + tipo_equipamento_id` tem um índice **não único**
   (`ix_equipamentos_nome_tipo`), que acelera a checagem e documenta a regra, mas não a impõe. Logo, no
   pior caso, os dois inserts passam e ficam dois equipamentos iguais.
2. **Nos casos em que a restrição existe no banco** — nome de tipo (`uk_tipos_equipamento_nome`), login e
   e-mail de usuário (`uk_usuarios_login`, `uk_usuarios_email`) — o segundo `INSERT` falha, o EF lança
   `DbUpdateException` e o `MiddlewareTratamentoExcecoes` traduz para **409 Conflict**. Esse caminho está
   comentado explicitamente no middleware como "rede de segurança".

Se a professora perguntar como eu fecharia a janela do item 1: trocaria `ix_equipamentos_nome_tipo` por um
índice **único** sobre uma coluna normalizada (`lower(nome)` + `tipo_equipamento_id`) — a verificação
prévia continuaria existindo só para dar mensagem melhor. Escolhi não fazer isso porque o enunciado trata
a duplicidade como regra de negócio (409 devolvido pelo handler) e um único sobre `nome` cru bloquearia
"Notebook Dell" e "notebook dell" de formas inconsistentes com a comparação case-insensitive da aplicação.

### Q41. Por que os testes usam SQLite e não PostgreSQL? Qual a limitação dessa escolha?

Por velocidade e independência: `Microsoft.EntityFrameworkCore.Sqlite` in-memory sobe em milissegundos e
não exige nem PostgreSQL instalado nem Docker, então `dotnet test` roda em qualquer máquina — mesmo sem
nada escutando na porta 5433. E, por ser **relacional**, ele continua
exercitando o que importa: chaves, FKs, `NOT NULL`, tamanho de coluna e índices únicos — o que um provider
InMemory puro não faria.

A limitação é que **migrations são específicas do provider**: a migration gerada para Npgsql usa
`timestamp with time zone` e identity do PostgreSQL, e não executaria no SQLite. Por isso
`InicializadorBancoDados.CriarEsquemaAsync` verifica `contexto.Database.IsNpgsql()`: no PostgreSQL chama
`MigrateAsync()`, e nos demais casos cria o schema do modelo com `EnsureCreatedAsync()`. Consequência
honesta: **os testes validam o modelo, não a migration**. O `setval` também é ignorado fora do Npgsql
(`SincronizarSequenciasAsync` retorna imediatamente). A migration é validada de outra forma — subindo a
aplicação contra o Postgres real, que é o passo 2 do roteiro de demonstração.

### Q42. Se a professora pedir para adicionar um campo novo no equipamento (ex.: `patrimonio`), quais arquivos mudam e em que ordem?

De dentro para fora, seguindo a direção das dependências:

| # | Arquivo | O que fazer |
|---|---|---|
| 1 | `src/RestAPIFurb.Dominio/Entidades/Equipamento.cs` | propriedade com `private set`, constante de tamanho, validação no construtor/método `Alterar...` |
| 2 | `src/RestAPIFurb.Infraestrutura/Configuracoes/EquipamentoConfiguracao.cs` | `Property(...).HasColumnName("patrimonio").HasMaxLength(...)` |
| 3 | `Migrations/` | `dotnet ef migrations add AdicionaPatrimonioAoEquipamento --project src/RestAPIFurb.Infraestrutura --startup-project src/RestAPIFurb.Api` |
| 4 | `src/RestAPIFurb.Aplicacao/Equipamento/Requisicoes/CriarEquipamentoRequisicao.cs` e `AtualizarEquipamentoRequisicao.cs` | campo com DataAnnotations; no de atualização, `Opcional<string?>` (e incluir em `NenhumCampoInformado`) |
| 5 | `src/RestAPIFurb.Aplicacao/Equipamento/Dto/EquipamentoDto.cs` | **só se o campo deve aparecer na resposta** — cuidado, isso muda o contrato do enunciado |
| 6 | `src/RestAPIFurb.Aplicacao/Equipamento/Mapeadores/MapeadorEquipamento.cs` | passar o novo campo |
| 7 | `src/RestAPIFurb.Aplicacao/Equipamento/Comandos/ComandoCriarEquipamentoHandler.cs` e `ComandoAtualizarEquipamentoHandler.cs` | aplicar na criação e no merge do PUT (e, se a regra for compartilhada, em `Equipamento/Validacoes/ValidacoesEquipamento.cs`) |
| 8 | `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoSwagger.cs` | um `MapType` novo, **apenas** se o tipo de `Opcional<T>` for inédito |
| 9 | `tests/RestAPIFurb.Testes/` | cenário novo |

Nem o controller nem o comando (`ComandoCriarEquipamento`) mudam: o controller continua entregando a
requisição inteira ao mediador, e a mensagem é uma casca que só declara o par entrada/saída. Isso é a
melhor prova de que as camadas estão no lugar certo — a mudança para de subir na fronteira da aplicação.

### Q43. Esta API é RESTful de verdade?

Ela cumpre a maior parte dos princípios: recursos identificados por URI, verbos com a semântica correta,
representação em JSON, comunicação sem estado (JWT autocontido, sem sessão), status codes usados como
parte do contrato e erros padronizados por RFC 7807. Duas ressalvas que eu mesmo levanto:
1. **Não há HATEOAS** (nível 3 do modelo de maturidade de Richardson) — a resposta não traz links de
   navegação. Ficaria fora do contrato do enunciado, que fixa os campos do JSON.
2. **O envelope `{"equipamentos":[...]}`** não é o mais idiomático (o usual seria devolver o array direto),
   e o `{"success":{"text":"..."}}` do DELETE menos ainda. Ambos vêm literalmente do enunciado, e
   contrato especificado prevalece sobre gosto pessoal. Está registrado em `docs/DECISOES.md`.

### Q44. O PUT desta API é idempotente? E o POST?

**Idempotente** significa que repetir a mesma requisição não muda o resultado além da primeira vez.
O PUT aqui é idempotente no estado observável: enviar `{"nome":"Notebook Dell G15"}` dez vezes deixa o
equipamento no mesmo estado, e a resposta é a mesma. A única coisa que muda é a coluna de auditoria
`data_atualizacao`, atualizada por `equipamento.RegistrarAtualizacao()` a cada chamada bem-sucedida — e
ela não aparece na representação, então o recurso visto pelo cliente é idêntico.
O **POST não é idempotente** por definição (cada chamada tenta criar um recurso novo); aqui a segunda
chamada idêntica devolve **409**, o que é o comportamento desejável, não uma violação.
O DELETE é idempotente na teoria REST, mas nesta API a segunda chamada devolve **404** — comportamento
comum e defensável, porque o enunciado pede um corpo de confirmação que só faz sentido quando algo foi
realmente removido.

### Q45. A chave JWT está no `appsettings.json`. Isso não é uma falha de segurança?

Em produção, sim — e é por isso que a chave versionada é **explicitamente de desenvolvimento**
(`"troque-esta-chave-por-uma-com-no-minimo-32-bytes-1234567890"`). O código já está preparado para o jeito
certo: `OpcoesJwt` é vinculada por `IOptions` à seção `Jwt`, e qualquer propriedade pode ser sobrescrita
por variável de ambiente com separador duplo de sublinhado (`Jwt__ChaveSecreta`), sem recompilar nem
versionar segredo. O projeto da Api também declara um `UserSecretsId`, para uso do `dotnet user-secrets`
em desenvolvimento. Além disso, `OpcoesJwt.Validar()` roda na **inicialização** e derruba a aplicação se a
chave tiver menos de 32 bytes — falhar cedo é melhor que descobrir no primeiro login.

### Q46. Por que `tipo.id` inexistente no POST é **404** e não 400?

Porque o `id` está **sintaticamente correto** — é um inteiro positivo, passa por todas as
DataAnnotations. O problema é semântico: o recurso referenciado não existe. 400 significaria "não
entendi sua requisição", o que seria enganoso. A regra vem da tabela de comportamento do enunciado e está
em `ValidacoesEquipamento.ResolverTipoAsync`: `id > 0` obriga o tipo a existir, senão
`Result.Fail(FabricaErros.TipoEquipamentoNaoEncontrado())` — um erro `EntidadeNaoExiste`, que o `AcoesBase`
traduz para 404 com "Tipo de equipamento nao encontrado.".
Note o contraste com o caso "sem `id` e sem `nome`", que é **400** — aí a requisição realmente não
identifica nada.

### Q47. No POST, se eu mandar `tipo.id = 1` e `tipo.nome = "Impressora"`, qual nome vale?

Vale o **nome persistido** do tipo 1 ("Computador"); o nome enviado no corpo é ignorado. O `id` é a
identidade do recurso e tem precedência — `ResolverTipoAsync` retorna cedo no ramo `if (id is > 0)` e nem
olha o nome (o comentário do ramo é "id informado: precisa existir, senao 404"). Isso evita um bug sutil:
aceitar o nome do corpo permitiria "renomear" um tipo por acidente, via POST de equipamento.
O Swagger mostra da action `Criar` o `summary`, os parâmetros, o exemplo do corpo e a descrição de cada
status — inclusive o 404 "O `tipo.id` informado nao existe." —, mas a precedência entre `id` e `nome` não
está escrita lá: ela está na tabela "Regras de resolução do tipo no `POST /equipamentos`" do `README.md` e
no próprio `ResolverTipoAsync`.

### Q48. Se o `equipamento` já está rastreado pelo change tracker, por que o handler chama `equipamentos.Atualizar(...)`?

Porque o contrato do repositório é explícito: quem lê o handler vê "alterei e mandei atualizar", sem
precisar saber que o EF detecta mudanças sozinho. Tecnicamente, como `ObterPorIdAsync` devolve a
instância **rastreada**, o `SaveChangesAsync` já geraria o `UPDATE` mesmo sem essa chamada — e a
implementação foi escrita justamente com isso em mente: em
`src/RestAPIFurb.Infraestrutura/Repositorios/EquipamentoRepositorio.cs`, o método `Atualizar` só chama
`_contexto.Equipamentos.Update(...)` **quando a entidade está `Detached`**. O comentário ali explica o
motivo: chamar `Update()` incondicionalmente marcaria todo o grafo como `Modified` — incluindo o
`TipoEquipamento` trazido pelo `Include` — e o PUT emitiria um `UPDATE` inútil em `tipos_equipamento`.
Ou seja, no caminho normal a chamada do handler é um *no-op* deliberado, mantido por dois motivos:
simetria com `Adicionar`/`Remover` (a interface fica compreensível de fora) e robustez, porque o código
continua correto se algum dia a leitura passar a usar `AsNoTracking` — e é o `if` do repositório que
garante que essa simetria não custa um UPDATE a mais.

### Q49. Por que o `GET /equipamentos` não é paginado?

Porque o enunciado fixa o JSON de resposta como `{"equipamentos":[...]}`, sem campos de paginação, e
qualquer envelope com `total`/`pagina` quebraria a comparação 1:1 com o PDF. Em um sistema real eu
paginaria (`?pagina=&tamanho=`), devolvendo o total em header ou em um envelope acordado com o cliente.
O que existe hoje, como meio-termo dentro do contrato, são os **filtros opcionais** `?nome=` e `?tipoId=`,
implementados em `EquipamentoRepositorio.ListarAsync` e documentados no Swagger como parâmetros de query —
suficientes para reduzir o volume sem alterar o formato da resposta.

### Q50. O que acontece se o token expirar no meio da demonstração?

A próxima requisição protegida devolve **401** com o ProblemDetails "Token JWT ausente, invalido ou
expirado. Autentique-se em POST /auth/login e reenvie o header Authorization: Bearer <token>." — a
mensagem foi escrita justamente para dizer o que fazer. O tempo de vida é de **60 minutos**
(`Jwt:MinutosExpiracao` no `appsettings.json`), e o campo `expiraEm` da resposta do login mostra o
instante exato em UTC. Como `ClockSkew` é zero, não há tolerância: basta refazer o login e clicar em
**Authorize** de novo.

### Q51. Por que o tipo "audiovisual" está em minúsculas no seed?

Porque é **exatamente** como aparece no enunciado, e o requisito 1 é avaliado pelo JSON bater com o PDF.
Deixar "Audiovisual" seria mais bonito e faria a resposta do `GET /equipamentos` divergir do documento
oficial. A decisão está comentada em `InicializadorBancoDados.SemearTiposEEquipamentosAsync`
("de propósito: é exatamente como aparece no enunciado") e registrada em `docs/DECISOES.md`.
Como a busca de tipo por nome é case-insensitive (`TipoEquipamentoRepositorio.ObterPorNomeAsync` compara
com `ToLower()`), a caixa do seed não cria tipos duplicados depois.

### Q52. Onde está a transação? Você não usou `BeginTransaction` em nenhum lugar.

Não usei porque não precisa: `SaveChangesAsync` já abre uma transação implícita, envia todos os comandos
pendentes e faz commit — se qualquer um falhar, tudo é desfeito. O contrato diz isso com todas as letras
no `summary` de `src/RestAPIFurb.Dominio/Repositorios/IUnidadeDeTrabalho.cs` ("confirma, em uma unica
transacao, todas as alteracoes acumuladas pelos repositorios durante a requisicao"), e a implementação em
`src/RestAPIFurb.Infraestrutura/Repositorios/UnidadeDeTrabalho.cs` é uma linha só:
`_contexto.SaveChangesAsync(cancelamento)`. A `IUnidadeDeTrabalho` existe para
**expressar esse limite transacional no domínio** e para manter os handlers livres de
`DbContext`. Um `BeginTransaction` explícito só seria necessário se eu precisasse abranger vários
`SaveChanges` ou escolher um nível de isolamento específico — não é o caso de nenhuma operação desta API.

### Q53. Você não criou o banco nem as tabelas na mão. Como eles apareceram? E por que a porta é 5433?

Na apresentação o PostgreSQL é **local** (serviço `postgresql-x64-18`, com inicialização automática) e
escuta na **5433**. Nada é preparado à mão: na subida, `InicializadorBancoDados.CriarEsquemaAsync` chama
`contexto.Database.MigrateAsync()` e o provider Npgsql **cria o banco `prova_suficiencia` quando ele não existe**,
aplica a migration `20260809142000_CriacaoEsquemaInicial` e devolve o controle para o seed — que é
idempotente (cada bloco só insere se a tabela estiver vazia). Isso foi verificado na prática: com o servidor
da 5433 no ar e **sem** o banco `prova_suficiencia`, um `dotnet run` cria banco, tabelas e carga inicial de uma
vez. É o que sustenta o requisito 2: **não existe script SQL de criação no repositório**.

A porta **5433** é deliberada. A 5432 é a que qualquer outro PostgreSQL já instalado na máquina ocupa, e um
serviço concorrente ali faria a subida falhar por um motivo que não tem nada a ver com o projeto. Por isso
`src/RestAPIFurb.Api/appsettings.json` traz
`Host=localhost;Port=5433;Database=prova_suficiencia;Username=postgres;Password=postgres`, e o
`docker-compose.yml` — mantido como alternativa — publica `"${PORTA_POSTGRES:-5433}:5432"`: a **mesma 5433**
no host, a 5432 padrão dentro do container. As duas formas de rodar ficam equivalentes e a configuração da
aplicação não muda. Se até a 5433 estiver ocupada, nada precisa ser editado: `ConnectionStrings__PostgreSql`
sobrescreve a string de conexão e `PORTA_POSTGRES` troca a porta publicada pelo container.

---

## 8. Mediador, comandos, consultas e pipeline

### Q54. O que é o padrão mediador e que problema ele resolve? Por que trocar o serviço por um handler?

**Mediador** é um intermediário: em vez de o controller chamar diretamente a classe que executa o trabalho,
ele entrega uma **mensagem** ("crie este equipamento") a um despachante, e o despachante encontra o único
objeto capaz de tratá-la. Consequência prática: o controller passa a depender de **uma** abstração
(`IMediator`) em vez de uma interface por recurso, e quem executa não precisa ser conhecido por quem pede.

O problema concreto que isso resolveu aqui é o crescimento do serviço de aplicação. `EquipamentoServico`
tinha cinco métodos (listar, obter, criar, atualizar, remover) e, no construtor, a **união** das
dependências de todos eles: quem lia o método de listagem via três dependências injetadas e não sabia
quais eram usadas ali. Depois da migração, cada caso de uso é uma classe:
`ConsultarEquipamentosPorFiltroHandler` recebe **um** repositório;
`ComandoCriarEquipamentoHandler` recebe dois mais a unidade de trabalho. A assinatura passou a dizer a
verdade, e um caso de uso novo é um arquivo novo — não uma alteração em um arquivo que já funciona.

O segundo ganho é o **pipeline**: com um ponto único de despacho, dá para envolver *todos* os casos de uso
com log e validação sem tocar em nenhum deles (Q57).

Ver `src/RestAPIFurb.Api/Controllers/EquipamentosController.cs` (recebe só `IMediator`) e
`src/RestAPIFurb.Aplicacao/Equipamento/Comandos/`.

### Q55. Por que o pacote `Mediator` (martinothamar) e não o MediatR, que é o mais conhecido?

Três motivos, na ordem em que pesaram:

1. **Licença.** O MediatR passou a exigir licença **comercial** a partir da versão 12. Uma entrega
   acadêmica não pode depender de pacote pago. O `Mediator` do martinothamar é **MIT**, como o
   `FluentResults`.
2. **Como ele encontra os handlers.** O MediatR varre os assemblies por **reflexão** em tempo de execução;
   o `Mediator` é um *source generator*: ele lê os `IRequestHandler` durante o **build** e escreve o código
   de despacho e o `AddMediator`. Isso muda a natureza do erro "esqueci de escrever o handler" — em vez de
   uma exceção no primeiro request, é uma falha de compilação (Q62).
3. **É o pacote usado no sistema em que eu trabalho**, e a arquitetura deste projeto foi deliberadamente
   alinhada a ele. A assinatura do handler reflete isso: o retorno é `ValueTask<Result<T>>`, não
   `Task<T>` — `ValueTask` evita alocar um objeto de tarefa quando o resultado já está pronto.

Ver `src/RestAPIFurb.Aplicacao/RestAPIFurb.Aplicacao.csproj` (`Mediator.Abstractions 3.0.2`) e
`src/RestAPIFurb.Api/RestAPIFurb.Api.csproj` (`Mediator.SourceGenerator 3.0.2`, com `PrivateAssets=all`
porque é ferramenta de build e não vai para o pacote publicado).

### Q56. O que é CQRS? Qual a diferença entre um comando e uma consulta neste projeto?

CQRS (*Command Query Responsibility Segregation*) é separar as operações que **mudam** estado das que
apenas **leem** estado. Não exige dois bancos nem dois modelos — na sua forma mínima, que é a usada aqui, é
uma separação de **responsabilidade no código**.

| | Comando | Consulta |
|---|---|---|
| Prefixo do nome | `Comando...` (`ComandoCriarEquipamento`) | `Consultar...` (`ConsultarEquipamentoPorId`) |
| Muda estado? | sim | não |
| Chama `IUnidadeDeTrabalho`? | sim, uma vez ao final | **nunca** |
| Tem objeto de dados (`Dados`)? | sim, uma `*Requisicao` validada por DataAnnotations | não: o insumo é o `Id` ou os filtros |
| Validação no pipeline | sim (implementa `IComandoComDadosValidaveis`) | não há corpo para validar |
| Verbos HTTP | POST, PUT, DELETE | GET |

A separação é verificável em um segundo: se um arquivo de `Consultas/` chamasse `SalvarAlteracoesAsync`,
seria um comando disfarçado. Ver `src/RestAPIFurb.Aplicacao/Comum/Comandos/ComandoBase.cs` e
`Comum/Consultas/ConsultaBase.cs` — a distinção começa nas próprias classes base.

Uma consequência de projeto que vale citar: o `DELETE` não herda de `ComandoBase`, e sim de
`ComandoExcluirBase`, que **não** tem `Dados` — um DELETE não tem corpo, então não existe objeto para
validar.

### Q57. O que é um *pipeline behavior*? Quais são os seus e em que ordem eles rodam?

Um behavior é um "meio de caminho" no despacho da mensagem: ele recebe a mensagem, pode fazer algo antes,
chama `next(...)` para seguir adiante e pode fazer algo depois. É o mesmo conceito de um middleware do
ASP.NET Core, só que dentro do mediador — e por isso alcança as responsabilidades **transversais** (log,
validação, medição) sem que nenhum handler saiba que elas existem.

São dois, registrados como *open generic* em
`src/RestAPIFurb.Api/Configuracoes/ConfiguracaoInjecaoDependencia.cs` (linhas 74–75). **A ordem de registro
é a ordem de execução**, do mais externo para o mais interno:

| Ordem | Behavior | O que faz |
|---|---|---|
| 1 (externo) | `RegistroLogBehavior` | registra o despacho, mede a duração e loga o desfecho — inclusive quando a falha vem do behavior de dentro |
| 2 (interno) | `ValidacaoDataAnnotationsBehavior` | valida por DataAnnotations o objeto `Dados` dos comandos que implementam `IComandoComDadosValidaveis`; se falhar, devolve `Result.Fail` e **o handler nem é chamado** |

Dois detalhes que rendem pergunta:

- **O log nunca serializa o payload** — só o nome do tipo da mensagem, o tempo decorrido e as mensagens de
  erro. Duas razões: o comando de login carrega a senha em texto puro, que não pode ir para log; e
  serializar um `Opcional<T>` destruiria exatamente a informação que ele existe para preservar.
- **O behavior de validação é redundante no caminho HTTP**, e isso é intencional. Para uma requisição, o
  `[ApiController]` já devolveu 400 com o dicionário `errors` antes de a action executar. O behavior é a
  **segunda fronteira**: protege quem despachar um comando por código (um teste, um job futuro, outro
  handler) sem passar por HTTP. É defesa em profundidade, não código morto — e a construção do `Result`
  falho genérico é o único ponto do projeto que usa reflexão, executada apenas no caminho de falha.

### Q58. Por que erro de negócio virou `Result<T>` em vez de exceção? E por que as duas coisas coexistem?

Porque um 404 ou um 409 são desfechos **previstos** de um caso de uso, não eventos excepcionais. Como
resultado, eles ficam visíveis na assinatura (`ValueTask<Result<EquipamentoDto>>`), o chamador não pode
ignorá-los por descuido e não se paga o custo de `throw` + captura de stack trace no fluxo normal da API.
Exceção passa a significar o que ela deveria significar: algo que **não** estava previsto.

E por que a exceção continua existindo? Porque as duas situações são diferentes:

| Situação | Mecanismo | Motivo |
|---|---|---|
| Caso de uso **decide** recusar (equipamento inexistente, nome repetido, PUT vazio, credencial errada) | `Result.Fail(new EntidadeNaoExiste(...))` e afins | é uma resposta legítima da regra, não uma falha do sistema |
| Entidade recebe estado inválido (`AlterarNome("")`) | `throw RegraDeNegocioException` | uma entidade não pode aceitar um estado inválido e continuar existindo; e trocar isso por `Result` obrigaria o **Domínio** a referenciar `FluentResults`, quebrando a única camada sem nenhum `PackageReference` |
| Violação de índice único em corrida, banco fora do ar | exceção (`DbUpdateException`, outras) | ninguém previu aquela chamada específica falhando |

O preço dessa coexistência é honesto e deve ser dito antes de ser perguntado: existem **dois** tradutores de
erro na camada de API, o `AcoesBase` e o `MiddlewareTratamentoExcecoes` (Q59). Eles usam a **mesma**
`FabricaProblemas`, então o cliente não percebe diferença — o formato do erro é idêntico nos dois caminhos.

### Q59. Quem traduz um erro da aplicação em status HTTP? Mostre a tabela.

O `src/RestAPIFurb.Api/Comum/AcoesBase.cs`, método privado `LidarComFalha`. Ele lê o **tipo** do erro
devolvido pelo handler e escolhe status e título:

| Erro tipado (`Comum/Erros/ErrosDeAplicacao.cs`) | Status | `title` |
|---|---|---|
| `EntidadeNaoExiste` | **404** | `Recurso nao encontrado` |
| `Conflito` | **409** | `Conflito com o estado atual do recurso` |
| `CredenciaisInvalidas` | **401** | `Nao autenticado` |
| `AcaoProibida` | **403** | `Acesso negado` |
| qualquer outro (`RequisicaoInvalida`, erro sem tipo) | **400** | `Requisicao invalida` |

Três coisas para apontar no arquivo enquanto a tabela é mostrada:

1. **Nenhum handler conhece esses números.** O handler devolve `FabricaErros.EquipamentoNaoEncontrado(id)`;
   quem sabe que isso é 404 é a camada de API. É o mesmo princípio pelo qual `RegraDeNegocioException`
   carrega uma flag `EhConflito` em vez de um status.
2. **O corpo sai como `application/problem+json`** graças ao `ContentTypes` explícito do `ObjectResult` — sem
   ele, o `[Produces("application/json")]` da própria classe base sobrescreveria o content type do erro.
3. **A mensagem do `detail` vem de `FabricaErros`**, que é a origem única de cada texto. Os testes de
   contrato comparam com a fábrica, então mudar uma mensagem quebra o teste em vez de passar silenciosamente.

Os status que **não** passam por aqui: o 400 de DataAnnotations (`ConfiguracaoValidacaoModelo`), o 401/403 de
token (`JwtBearerEvents`), o 400 de identificador inválido (`ValidarIdentificador` /
`IdentificadorNaoNumerico`) e o 400/409/500 que chegam como exceção (middleware).

### Q60. Onde o `Opcional<T>` entra nesse novo caminho? Ele não se perde entre o controller e o handler?

Não se perde, e o motivo é importante: entre o controller e o handler **não há re-serialização**. A
requisição já desserializada é atribuída ao comando por referência
(`new ComandoAtualizarEquipamento { Id = id, Dados = requisicao }`), então a distinção "ausente vs. nulo"
chega intacta. Passo a passo:

| Etapa | Onde | O que acontece com o `Opcional<T>` |
|---|---|---|
| Desserialização | `Program.cs` → `OpcionalJsonConverterFactory` | inalterada: o `Read` do conversor só é chamado quando a propriedade **existe** no JSON |
| Binding | `AtualizarEquipamentoRequisicao` | as mesmas duas propriedades `Opcional<>` de antes, com o mesmo `[TamanhoTextoOpcional]` e o mesmo `[JsonIgnore] NenhumCampoInformado` |
| Empacotamento | controller | atribuição de referência em memória — nada é reescrito |
| Pipeline | os dois behaviors | o log **não** serializa o payload; o validador roda `Validator.TryValidateObject`, que apenas **lê** as propriedades |
| Merge | `ComandoAtualizarEquipamentoHandler` | é o **único** arquivo do projeto que lê `Definido` e `Valor` |

Esse último ponto é o melhor argumento: antes, a leitura de `Definido`/`Valor` estava no meio de um serviço
com cinco métodos; agora está em um arquivo que existe só para o PUT parcial, com o merge marcado por um
comentário (linhas 47–85). Ver também a Q3, que explica o mecanismo do `Opcional<T>` em si.

### Q61. Por que o handler não conhece `HttpContext`? Como o `GET /auth/eu` funciona então?

Porque um caso de uso não deveria mudar de forma se amanhã fosse acionado por uma fila, um job agendado ou
um teste. Se o handler lesse `User.FindFirstValue(...)`, ele só seria executável dentro de uma requisição
HTTP — e testá-lo exigiria fabricar um `HttpContext`.

O `GET /auth/eu` é justamente a prova disso: a claim `sub` é lida **no controller**
(`src/RestAPIFurb.Api/Controllers/AutenticacaoController.cs`, linha 87), convertida para `int` e, se não
houver um identificador utilizável, o próprio controller devolve 401. O que chega ao mediador é
`new ConsultarUsuarioPorId { Id = usuarioId }` — **a mesma** consulta usada por
`GET /auth/usuarios/{id}`. Um handler, dois endpoints, zero conhecimento de HTTP.

O mesmo princípio explica por que `ValidarIdentificador` fica no `AcoesBase`: "id menor ou igual a zero" é
erro de requisição, então nem chega a existir um caso de uso para ele.

### Q62. Como o *source generator* substitui a reflexão? O que acontece se eu esquecer de escrever um handler?

O `Mediator.SourceGenerator` roda durante a **compilação** do projeto de Api: ele encontra todas as
implementações de `IRequestHandler<,>` acessíveis e gera o código que despacha cada mensagem para o seu
handler, além do método de extensão `AddMediator`. Duas consequências verificáveis:

- **Não existe registro manual de handler no DI.** Abra
  `src/RestAPIFurb.Api/Configuracoes/ConfiguracaoInjecaoDependencia.cs`: há `AddScoped` para os
  repositórios, mas nenhum para os **doze** handlers — o código gerado os registra. É o contraste com a
  versão anterior do arquivo, que tinha três `AddScoped<I*Servico, *Servico>`.
- **Mensagem sem handler é erro de build.** Como o despacho é código gerado com tipos concretos, um comando
  sem handler não compila; com reflexão em tempo de execução, o mesmo erro só apareceria como exceção na
  primeira requisição àquela rota. Erro que aparece no build é infinitamente mais barato do que erro que
  aparece na demonstração.

O gerador precisa estar no assembly de **composição** (a Api) porque é ele que enxerga, ao mesmo tempo,
todos os handlers da Aplicação. Se estivesse só na Aplicação, ele geraria um mediador que ignora tudo o que
for referenciado de fora.

### Q63. Por que você manteve o repositório, se o sistema de trabalho que serviu de referência acessa o `DbContext` direto no handler?

Por duas razões, uma de nota e uma técnica.

A de nota: o **requisito 5 vale 15%** e pede explicitamente a separação entre os modelos e os serviços de
acesso a dados, "como DAO". Remover o repositório para imitar o sistema de trabalho atacaria justamente o
que está sendo avaliado.

A técnica: com o repositório atrás de uma interface do Domínio, o handler é testável sem nenhuma menção ao
EF Core, e a regra de negócio não tem LINQ nem `Include` no meio. É o que permite, por exemplo, que
`ComandoAutenticarUsuarioHandler` seja testado com um emissor de token falso, verificando que **nenhum
token é emitido** quando a senha está errada.

Vale dizer também o que **não** foi importado do sistema de trabalho, para mostrar que a escolha foi
consciente e não preguiça: controlador CRUD genérico com dez parâmetros de tipo, envelope automático de
resposta (quebraria o JSON do enunciado), fachada de dependências injetada nos handlers e multi-tenancy por
RLS. Tudo registrado na seção 10 de `docs/DECISOES.md`.

### Q64. Por que os arquivos da feature precisam de `using EquipamentoEntidade = ...`?

Porque o namespace da feature se chama `RestAPIFurb.Aplicacao.Equipamento` e a entidade de domínio também
se chama `Equipamento`: dentro daquela pasta, o nome `Equipamento` fica ambíguo para o compilador. O alias
resolve sem renomear nem a entidade nem a feature, e tem um efeito colateral bom para a leitura — quando
aparece `EquipamentoEntidade`, está explícito que se está falando do **modelo de domínio**, e não do DTO
nem da requisição. Ver a linha 3 de
`src/RestAPIFurb.Aplicacao/Equipamento/Mapeadores/MapeadorEquipamento.cs` e a linha 4 de
`Equipamento/Validacoes/ValidacoesEquipamento.cs`.

### Q65. Por que o login é um Comando e não uma Consulta? E por que `/saude` não passa pelo mediador?

**Login é comando** porque não é leitura: ele **emite** um token novo, com `jti` próprio e prazo de
validade, e é o ponto natural de auditoria de acesso. Consulta, na separação da Q56, é leitura sem efeito —
e autenticar tem efeito, mesmo que nenhuma tabela mude. Ver
`src/RestAPIFurb.Aplicacao/Usuario/Comandos/ComandoAutenticarUsuario.cs`.

**`/saude` fica fora do mediador** porque não há dado a buscar nem regra a aplicar: criar uma mensagem, um
handler e duas passagens de pipeline para devolver `{"status":"ok"}` seria cerimônia sem conteúdo — e um
health check deve ser o endpoint mais simples da aplicação, não um que dependa de mais peças que os outros.
O controller herda `AcoesBase` (para aproveitar `[ApiController]` e `[Produces]`) e devolve o DTO
diretamente. Ver `src/RestAPIFurb.Api/Controllers/SaudeController.cs`, cujo `summary` registra essa decisão.

---

# Glossário rápido

| Termo | Uma frase |
|---|---|
| **REST** | Estilo arquitetural em que recursos são identificados por URI e manipulados por verbos HTTP padronizados, com comunicação sem estado. |
| **Idempotência** | Propriedade de uma operação que, repetida com o mesmo pedido, deixa o sistema no mesmo estado da primeira vez (GET, PUT e DELETE são idempotentes; POST não). |
| **DTO** (*Data Transfer Object*) | Objeto que existe só para transportar dados na fronteira da aplicação, definindo o contrato de entrada/saída sem expor a entidade de domínio. |
| **ORM** (*Object-Relational Mapper*) | Framework que traduz classes e objetos em tabelas e linhas — aqui o Entity Framework Core 8 com o provider Npgsql. |
| **Migration** | Arquivo versionado gerado pelo ORM que descreve, em código, a mudança de schema a aplicar no banco (e como desfazê-la). |
| **Claim** | Par nome/valor afirmado dentro do token sobre quem o portador é (`sub`, `role`, `email`), usado pelo servidor nas decisões de autorização. |
| **Bearer token** | Credencial enviada no header `Authorization: Bearer <token>` em que a simples posse do token dá acesso — por isso precisa de HTTPS e de expiração curta. |
| **Hash** | Função de mão única que transforma um valor em um resumo de tamanho fixo, do qual não se recupera o original — é o que se guarda em vez da senha. |
| **Salt** | Valor aleatório misturado à senha antes do hash, para que senhas iguais gerem hashes diferentes e *rainbow tables* fiquem inúteis. |
| **ProblemDetails** | Formato padrão de erro para APIs HTTP (RFC 7807), com `type`, `title`, `status`, `detail` e `instance`, servido como `application/problem+json`. |
| **Unit of Work** | Padrão que agrupa todas as alterações de uma operação de negócio e as confirma em uma única transação — aqui, `IUnidadeDeTrabalho.SalvarAlteracoesAsync`. |
| **Mediador** (*mediator*) | Intermediário que recebe uma mensagem de quem pede e a entrega ao único objeto capaz de tratá-la, sem que os dois se conheçam — aqui, `IMediator.Send(comando)`. |
| **Comando / Consulta** | As duas formas de mensagem: comando muda estado (`ComandoCriarEquipamento`), consulta apenas lê (`ConsultarEquipamentoPorId`). A separação é o núcleo do **CQRS**. |
| **Handler** | A classe que executa **um** caso de uso: recebe a mensagem, aplica a regra chamando os repositórios e devolve `Result<TDto>`. Um arquivo por caso de uso. |
| **Pipeline behavior** | "Middleware do mediador": envolve o despacho de toda mensagem para aplicar responsabilidades transversais (log, validação) sem que nenhum handler saiba disso. |
| **Source generator** | Gerador de código que roda durante a **compilação** e escreve C# junto do seu — aqui é o que descobre os handlers e monta o despachante, substituindo a reflexão em tempo de execução. |
| **`Result<T>`** | Tipo que carrega *ou* o valor de sucesso *ou* uma lista de erros, tornando a falha prevista parte da assinatura do método em vez de uma exceção lançada. |

---

## Documentos irmãos

| Arquivo | Para quê |
|---|---|
| `README.md` | como rodar (PostgreSQL local na **5433** ou container), instalação do Postgres, dados de conexão, credenciais e tabela de endpoints |
| `docs/MAPA-REQUISITOS.md` | cada item do enunciado, seu peso e como demonstrá-lo em 60 segundos |
| `docs/DECISOES.md` | cada decisão tomada e a justificativa em uma linha |
| `colecao/RestAPIFurb.postman_collection.json` e `colecao/requisicoes.http` | as requisições já na ordem da demonstração |
