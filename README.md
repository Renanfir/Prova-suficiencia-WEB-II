# RestAPIFurb — Web Service REST de Equipamentos

**Prova de suficiência — Programação Web II**

| | |
|---|---|
| **Aluno** | Renan Rother |
| **Disciplina** | Programação Web II |
| **Professora** | Luciana |
| **Instituição** | Universidade Regional de Blumenau (FURB) |
| **Unidade** | CCEN — Departamento de Sistemas e Computação |
| **Semestre** | 2026/2 |
| **Natureza** | Prova de suficiência (nota validada em arguição oral) |

Web Service REST com comunicação JSON, persistência em PostgreSQL via Entity Framework Core (schema gerado
pelo ORM), autenticação por token JWT, documentação Swagger e arquitetura em 4 camadas com repositórios no
papel de DAO.

Na camada de aplicação cada caso de uso é uma **mensagem** (um comando de escrita ou uma consulta de
leitura) atendida por um **handler** próprio, despachada por um **mediador**. O controller fica fino: ele
monta a mensagem, entrega ao mediador e traduz o resultado em status HTTP. Quem grava e lê continua sendo o
repositório (DAO) — ver [Fluxo de uma requisição](#fluxo-de-uma-requisição).

---

## Como rodar

O projeto aceita duas formas de banco de dados. Em **qualquer** uma delas, você **não cria banco nem tabela
na mão**: ao subir, a aplicação cria o banco `prova_suficiencia` se ele não existir, aplica as *migrations* do
Entity Framework e executa a carga inicial (o *seed* é idempotente — reiniciar não duplica dados).

A porta padrão do banco neste projeto é a **5433**, e não a 5432. Isso é deliberado: a 5432 é a porta que
qualquer outro PostgreSQL da máquina já ocupa, e usar a 5433 deixa o projeto independente do resto do
ambiente. As duas formas abaixo usam a mesma porta, então a string de conexão do `appsettings.json` serve
para ambas, sem alteração.

### Opção A — PostgreSQL instalado localmente (usada na apresentação)

Pré-requisito: PostgreSQL **instalado com o componente *PostgreSQL Server*** escutando na **5433**, com
superusuário `postgres` e senha `postgres` (ver [Instalação do PostgreSQL local](#instalação-do-postgresql-local)).

```bash
dotnet run --project "src/RestAPIFurb.Api"
```

### Opção B — PostgreSQL em container (um comando a mais)

```bash
docker compose up -d
```

```bash
dotnet run --project "src/RestAPIFurb.Api"
```

O container publica a 5432 interna na **5433** do host, exatamente onde a Opção A coloca o servidor local —
por isso nada muda na configuração da aplicação. Para publicar em outra porta:
`PORTA_POSTGRES=5432 docker compose up -d`.

### URLs

| O que | Endereço |
|---|---|
| **URL base da API** | http://localhost:8080/RestAPIFurb |
| **Swagger UI** | http://localhost:8080/RestAPIFurb/swagger |
| **Swagger JSON (OpenAPI 3)** | http://localhost:8080/RestAPIFurb/swagger/v1/swagger.json |
| **Health check** | http://localhost:8080/RestAPIFurb/saude |
| **Recurso principal** | http://localhost:8080/RestAPIFurb/equipamentos |

O prefixo `/RestAPIFurb` é exigido pelo enunciado e vem de `app.UsePathBase("/RestAPIFurb")`
(`src/RestAPIFurb.Api/Program.cs`, linha 62). As rotas declaradas nos controllers são apenas
`equipamentos`, `tipos`, `auth` e `saude` — o prefixo é aplicado pelo pipeline.

---

## Pré-requisitos

| Requisito | Versão | Observação |
|---|---|---|
| **PostgreSQL** | **18** (16 ou superior também serve), com o componente *PostgreSQL Server* | Necessário na Opção A. Atenção: o instalador oficial permite instalar só os *Command Line Tools* e o pgAdmin — nesse caso **não existe servidor**, e nem o `initdb` funciona (falta o `share/postgres.bki`). |
| **Docker Desktop** | qualquer versão recente com `docker compose` v2 | Alternativa à instalação local (Opção B). O comando é `docker compose` (com espaço), não `docker-compose`. |
| **SDK .NET** | **8.0 ou superior** | O `TargetFramework` da solução é `net8.0` (definido em `Directory.Build.props`). Um SDK mais novo compila `net8.0` sem problema — este projeto foi desenvolvido com o **SDK 10.0.302**. |
| **Runtime ASP.NET Core** | **8.0.x instalado** | Como o alvo é `net8.0`, o runtime **8** precisa estar presente na máquina para executar (aqui foi usado o **8.0.29**). Ele já acompanha o SDK 8; com SDKs mais novos, instale o runtime 8 separadamente ou use `dotnet --list-runtimes` para confirmar que existe um `Microsoft.AspNetCore.App 8.0.x`. |
| **Portas livres** | `8080` (API) e `5433` (Postgres) | Veja abaixo o que fazer se alguma delas estiver ocupada. |

Verificação rápida do ambiente:

```bash
dotnet --version
```

```bash
dotnet --list-runtimes
```

Para conferir se o **servidor** PostgreSQL (e não só o cliente) está instalado:

```powershell
Get-Service | Where-Object { $_.Name -like "postgresql*" }
```

---

## Instalação do PostgreSQL local

Necessário apenas para a Opção A. Baixe o instalador oficial em
<https://www.postgresql.org/download/windows/> e rode-o **de forma interativa**, porque três respostas do
assistente importam:

| Passo do assistente | O que escolher | Por quê |
|---|---|---|
| **Select Components** | marque **PostgreSQL Server** (pgAdmin 4 e Command Line Tools são opcionais) | sem esse componente só o cliente é instalado, e não existe servidor para conectar |
| **Port** | **5433** | é a porta que o `appsettings.json` usa; e evita conflito com qualquer PostgreSQL já instalado na 5432 |
| **Password** (superusuário `postgres`) | **postgres** | é a senha que o `appsettings.json` usa; trocar aqui exige trocar lá |

Os demais passos (Installation Directory, Data Directory, Advanced Options / *Default locale*) ficam no
padrão. O instalador cria o cluster e registra o serviço `postgresql-x64-18` com inicialização automática,
então o banco volta sozinho depois de reiniciar a máquina — o que importa no dia da apresentação.

Três armadilhas conhecidas:

| Armadilha | Sintoma | Saída |
|---|---|---|
| Desmarcar **PostgreSQL Server** em *Select Components* | o instalador termina sem erro, instala pgAdmin e as ferramentas de linha de comando, mas não existe serviço nem pasta `data` — e falta o `share\postgres.bki` | reinstalar marcando o componente |
| Deixar o alerta do **UAC** esperando | a elevação expira em cerca de dois minutos e a instalação falha com `0x800704c7` | confirmar o UAC assim que ele aparecer |
| Instalar por `winget` | instalação silenciosa: assume a porta **5432** e define uma senha que você não escolhe; com a 5432 ocupada o serviço nem sobe | usar o instalador interativo |

No final o assistente oferece abrir o **Stack Builder** (PostGIS, drivers). Não é necessário — pode cancelar.

Depois de instalar, confirme que o serviço está no ar e crie a conexão no cliente gráfico com os dados da
seção [Credenciais e conexão ao banco](#credenciais-e-conexão-ao-banco):

```powershell
Get-Service postgresql-x64-18
```

> **Windows / PowerShell:** os exemplos com `curl` deste README usam a sintaxe do `curl` real. No PowerShell,
> `curl` é um *alias* de `Invoke-WebRequest` e os parâmetros são diferentes — use o **Git Bash** ou troque
> `curl` por `curl.exe`.

---

## Credenciais e conexão ao banco

São os mesmos dados nas duas opções de execução — e são exatamente os que você informa ao criar a conexão
no **DBeaver**, no **pgAdmin** ou em qualquer outro cliente:

| Campo | Valor |
|---|---|
| Host | `localhost` |
| Porta | `5433` |
| Banco de dados | `prova_suficiencia` |
| Usuário | `postgres` |
| Senha | `postgres` |

A mesma informação, no formato da string de conexão usada pela aplicação
(`src/RestAPIFurb.Api/appsettings.json`, chave `ConnectionStrings:PostgreSql`):

```
Host=localhost;Port=5433;Database=prova_suficiencia;Username=postgres;Password=postgres
```

> São credenciais de **desenvolvimento acadêmico**, versionadas de propósito para que o projeto rode em
> qualquer máquina sem configuração extra. Em um sistema real elas ficariam fora do repositório (variável de
> ambiente, *user secrets* ou cofre de segredos).
>
> O banco `prova_suficiencia` **não precisa existir antes**: a aplicação o cria na primeira execução, junto com as
> tabelas e a carga inicial. Se você criar a conexão no cliente antes de rodar a API, aponte para o banco
> `postgres` (o de manutenção) e troque para `prova_suficiencia` depois.

---

## Se a porta 5433 estiver ocupada

A string de conexão é lida da configuração e pode ser sobrescrita por variável de ambiente, sem editar
nenhum arquivo do repositório — `ConnectionStrings__PostgreSql`, com **dois** sublinhados separando a seção
da chave (convenção do `Microsoft.Extensions.Configuration`):

```powershell
$env:ConnectionStrings__PostgreSql = "Host=localhost;Port=5434;Database=prova_suficiencia;Username=postgres;Password=postgres"
```

```bash
export ConnectionStrings__PostgreSql="Host=localhost;Port=5434;Database=prova_suficiencia;Username=postgres;Password=postgres"
```

Na Opção B (container), a porta publicada também é parametrizada:

```powershell
$env:PORTA_POSTGRES = "5434"
```

> Para fixar o valor em vez de exportar a cada sessão, crie um arquivo `.env` na raiz (ignorado pelo git)
> com a linha `PORTA_POSTGRES=5434` — o `docker compose` lê esse arquivo automaticamente.
>
> **Por que não um `docker-compose.override.yml`?** Porque o Compose **concatena** listas de `ports` em vez
> de substituí-las: o override adicionaria a porta nova sem remover a antiga, e a subida continuaria falhando.
>
> Atenção a containers com `restart: always`: eles voltam sozinhos quando o Docker reinicia e retomam a
> porta que usavam. Contra eles, trocar a porta do projeto é mais estável do que parar o container.

---

## Se a porta 8080 já estiver ocupada

A 8080 é uma porta muito disputada: Apache/XAMPP, Tomcat, Jenkins e outros serviços a usam por padrão.
Se ela estiver tomada, a API falha na subida com `Failed to bind to address http://0.0.0.0:8080`.

Descubra quem está usando a porta:

```powershell
Get-NetTCPConnection -LocalPort 8080 -State Listen | Select-Object OwningProcess
```

```bash
netstat -ano | findstr :8080
```

A URL base `http://localhost:8080/RestAPIFurb/` é **contratual** (definida pelo enunciado), então o ideal é
liberar a 8080 parando o serviço concorrente. Se não for possível, a porta pode ser trocada sem editar
nenhum arquivo do repositório — o prefixo `/RestAPIFurb` continua o mesmo:

```powershell
$env:Kestrel__Endpoints__Http__Url = "http://localhost:8081"
dotnet run --project "src/RestAPIFurb.Api"
# API:     http://localhost:8081/RestAPIFurb/equipamentos
# Swagger: http://localhost:8081/RestAPIFurb/swagger
```

```bash
export ASPNETCORE_URLS="http://0.0.0.0:8081"
dotnet run --project "src/RestAPIFurb.Api"
```

> Ao trocar a porta, ajuste também a variável `baseUrl` da collection do Postman e o `@baseUrl` do
> arquivo `colecao/requisicoes.http`.

---

## Stack

| Camada / Papel | Tecnologia | Versão |
|---|---|---|
| Runtime / linguagem | .NET (`net8.0`), C# | 8.0 LTS / LangVersion 12.0 |
| API | ASP.NET Core Web API (controllers, não Minimal API) | 8.0 |
| Despachante dos casos de uso | `Mediator` (martinothamar) — **não** MediatR. Comandos/consultas + handlers, com o despachante gerado em tempo de **compilação** (source generator), sem reflexão. Licença **MIT**: `Mediator.Abstractions` na Aplicação e `Mediator.SourceGenerator` na Api | 3.0.2 |
| Resultado dos casos de uso | `FluentResults` — `Result<T>` com erros tipados: falha de negócio é **valor de retorno**, não exceção. Licença **MIT** | 4.0.0 |
| Log dos casos de uso | `Microsoft.Extensions.Logging.Abstractions` — `ILogger<>` usado pelo behavior de log do pipeline. Licença **MIT** | 8.0.2 |
| ORM | Entity Framework Core + Migrations | 8.0.29 |
| Provider de banco | `Npgsql.EntityFrameworkCore.PostgreSQL` | 8.0.11 |
| Banco de dados | PostgreSQL — instalação local na 5433 (padrão) ou imagem `postgres:16-alpine` via Docker Compose | 18 local / 16 no container |
| Autenticação | `Microsoft.AspNetCore.Authentication.JwtBearer` (JWT, HS256) | 8.0.29 |
| Emissão de token | `System.IdentityModel.Tokens.Jwt` | 7.7.3 |
| Hash de senha | `BCrypt.Net-Next` (work factor 11) | 4.0.3 |
| Documentação | `Swashbuckle.AspNetCore` (Swagger UI + OpenAPI 3) | 6.9.0 |
| Validação | `DataAnnotations` nos DTOs + invariantes nas entidades + restrições no banco | (framework) |
| Testes | xUnit | 2.9.3 |
| Testes de integração | `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory<Program>`) | 8.0.29 |
| Banco dos testes | `Microsoft.EntityFrameworkCore.Sqlite` (in-memory, relacional) | 8.0.29 |
| Asserções | FluentAssertions | 6.12.2 |
| Test runner | `Microsoft.NET.Test.Sdk` | 17.14.1 |

Formato de erro: **RFC 7807 (`ProblemDetails`)** em todas as respostas de falha, com
`type`, `title`, `status`, `detail`, `instance` e `traceId`, servidas como `application/problem+json`.
Erros de validação usam `ValidationProblemDetails`, com o dicionário `errors` e chaves em camelCase.

---

## Credenciais criadas pelo seed

Os dois usuários abaixo são inseridos automaticamente na primeira subida
(`src/RestAPIFurb.Api/Inicializacao/InicializadorBancoDados.cs`). A senha é gravada apenas como **hash
BCrypt** — nunca em texto puro, e nunca devolvida em nenhuma resposta.

| Login | Senha | E-mail | Perfil | Para que serve |
|---|---|---|---|---|
| `admin` | `Furb@2026` | admin@furb.br | `ADMINISTRADOR` | Acesso completo. É o único perfil que pode executar `DELETE /equipamentos/{id}` e `DELETE /tipos/{id}`. |
| `operador` | `Furb@2026` | operador@furb.br | `OPERADOR` | Autentica e pode criar/alterar equipamentos, mas **recebe 403 no DELETE**. Existe justamente para demonstrar a diferença entre 401 (não autenticado) e 403 (autenticado sem permissão). |

> Credenciais de demonstração acadêmica, documentadas de propósito. A chave JWT do `appsettings.json`
> também é de desenvolvimento e pode ser sobrescrita por `Jwt__ChaveSecreta`.

### Dados iniciais

| `tipos_equipamento` | | `equipamentos` | |
|---|---|---|---|
| id 1 | Computador | id 1 | Notebook Dell (tipo 1) |
| id 2 | audiovisual | id 2 | Projetor Epson (tipo 2) |
| id 3 | Impressora | id 3 | Notebook Lenovo (tipo 1) |

O tipo 2 está em **minúsculas** de propósito: é exatamente como aparece no enunciado, para que o JSON de
resposta bata 1:1 com o PDF. Com três equipamentos no seed, o `POST` de exemplo do enunciado
("Imp HP", tipo 3) recebe o **id 4**, também igual ao PDF.

---

## Endpoints

Todos relativos a `http://localhost:8080/RestAPIFurb`.

| Verbo | Rota | Autorização | Sucesso | Descrição |
|---|---|---|---|---|
| `GET` | `/equipamentos` | pública | **200** | Lista os equipamentos no envelope `{"equipamentos":[...]}`. Aceita os filtros opcionais `?nome=` (parte do nome, sem diferenciar caixa) e `?tipoId=`. Lista vazia devolve 200 com array vazio, nunca 404. |
| `GET` | `/equipamentos/{id}` | pública | **200** | Obtém um equipamento. `400` se o `id` for ≤ 0 ou não numérico; `404` se não existir. |
| `POST` | `/equipamentos` | `[Authorize]` | **201** | Cadastra um equipamento e devolve o header `Location`. `400` / `401` / `404` (tipo inexistente) / `409` (mesmo nome no mesmo tipo). |
| `PUT` | `/equipamentos/{id}` | `[Authorize]` | **200** | Atualização **parcial**: envie somente os campos alterados. `400` para corpo `{}` ou campo enviado como `null`; `401`; `404`; `409`. |
| `DELETE` | `/equipamentos/{id}` | `[Authorize(Roles = "ADMINISTRADOR")]` | **200** | Remoção física. Corpo: `{"success":{"text":"equipamento removido"}}`. `400` / `401` / `403` / `404`. |
| `GET` | `/tipos` | pública | **200** | Lista os tipos no envelope `{"tipos":[...]}`. |
| `GET` | `/tipos/{id}` | pública | **200** | Obtém um tipo. `400` / `404`. |
| `POST` | `/tipos` | `[Authorize]` | **201** | Cadastra um tipo. `409` se o nome já existir (comparação sem diferenciar caixa). |
| `DELETE` | `/tipos/{id}` | `[Authorize(Roles = "ADMINISTRADOR")]` | **200** | Remove um tipo. Corpo: `{"success":{"text":"tipo removido"}}`. `409` se houver equipamentos vinculados. |
| `POST` | `/auth/registrar` | pública | **201** | Cria usuário (senha em BCrypt). `400` de validação; `409` se login ou e-mail já existirem. |
| `POST` | `/auth/login` | pública | **200** | Devolve `{"token","tipo":"Bearer","expiraEm"}`. `401` com mensagem genérica se as credenciais estiverem erradas. |
| `GET` | `/auth/eu` | `[Authorize]` | **200** | Dados do usuário dono do token (o `id` vem da claim `sub`, não da rota). Prova mais curta de que o token funciona. |
| `GET` | `/auth/usuarios/{id}` | `[Authorize(Roles = "ADMINISTRADOR")]` | **200** | Obtém um usuário. Destino do `Location` devolvido pelo cadastro. |
| `GET` | `/saude` | pública | **200** | Health check simples: `{"status":"ok"}`. Não toca no banco. |

### Regras de resolução do tipo no `POST /equipamentos`

| Situação no corpo | Comportamento | Status |
|---|---|---|
| `tipo.id` informado e existente | Vincula ao tipo existente; `tipo.nome` do corpo é ignorado e a resposta traz o nome **persistido**. | **201** |
| `tipo.id` informado e inexistente | "Tipo de equipamento nao encontrado." | **404** |
| `tipo.id` ausente ou 0, com `tipo.nome` | Busca pelo nome (sem diferenciar caixa); se não existir, **cria** o tipo na mesma transação. | **201** |
| `tipo` ausente, ou sem `id` e sem `nome` | Erro de validação. | **400** |
| Mesmo nome de equipamento no mesmo tipo | Conflito. | **409** |

---

## Exemplos de uso com curl

### 1. Login capturando o token

```bash
curl -s -X POST http://localhost:8080/RestAPIFurb/auth/login \
  -H "Content-Type: application/json" \
  -d '{"login":"admin","senha":"Furb@2026"}'
```

```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "tipo": "Bearer",
  "expiraEm": "2026-08-12T21:00:00Z"
}
```

Guardando o token numa variável de shell (requer `jq`; sem ele, copie o valor à mão):

```bash
TOKEN=$(curl -s -X POST http://localhost:8080/RestAPIFurb/auth/login \
  -H "Content-Type: application/json" \
  -d '{"login":"admin","senha":"Furb@2026"}' | jq -r .token)

echo "$TOKEN"
```

Confirmando quem é o dono do token:

```bash
curl -s http://localhost:8080/RestAPIFurb/auth/eu \
  -H "Authorization: Bearer $TOKEN"
```

### 2. GET público (sem token)

```bash
curl -s http://localhost:8080/RestAPIFurb/equipamentos
```

```json
{
  "equipamentos": [
    { "id": 1, "nome": "Notebook Dell",   "tipo": { "id": 1, "nome": "Computador"  } },
    { "id": 2, "nome": "Projetor Epson",  "tipo": { "id": 2, "nome": "audiovisual" } },
    { "id": 3, "nome": "Notebook Lenovo", "tipo": { "id": 1, "nome": "Computador"  } }
  ]
}
```

Um único equipamento e os filtros opcionais:

```bash
curl -s http://localhost:8080/RestAPIFurb/equipamentos/1
curl -s "http://localhost:8080/RestAPIFurb/equipamentos?nome=notebook"
curl -s "http://localhost:8080/RestAPIFurb/equipamentos?tipoId=1"
```

### 3. POST com token → 201 Created

```bash
curl -i -X POST http://localhost:8080/RestAPIFurb/equipamentos \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"nome":"Imp HP","tipo":{"id":3,"nome":"Impressora"}}'
```

```
HTTP/1.1 201 Created
Location: http://localhost:8080/RestAPIFurb/equipamentos/4
```
```json
{ "id": 4, "nome": "Imp HP", "tipo": { "id": 3, "nome": "Impressora" } }
```

A mesma requisição **sem** o header `Authorization` devolve **401** em `ProblemDetails` — é a demonstração
de um serviço protegido por token:

```bash
curl -i -X POST http://localhost:8080/RestAPIFurb/equipamentos \
  -H "Content-Type: application/json" \
  -d '{"nome":"Imp HP","tipo":{"id":3,"nome":"Impressora"}}'
```

### 4. PUT parcial → 200 OK

Somente o nome (o tipo permanece idêntico):

```bash
curl -s -X PUT http://localhost:8080/RestAPIFurb/equipamentos/1 \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"nome":"Notebook Dell G15"}'
```

Somente o tipo (o nome permanece idêntico):

```bash
curl -s -X PUT http://localhost:8080/RestAPIFurb/equipamentos/1 \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"tipo":{"id":2}}'
```

Os dois casos que o enunciado proíbe, ambos **400**:

```bash
# corpo vazio: "Informe ao menos um campo para atualizacao."
curl -s -X PUT http://localhost:8080/RestAPIFurb/equipamentos/1 \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{}'

# tentativa de remover atributo: "Nao e permitido remover atributos do equipamento."
curl -s -X PUT http://localhost:8080/RestAPIFurb/equipamentos/1 \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"nome":null}'
```

### 5. DELETE como administrador → 200 OK

```bash
curl -s -X DELETE http://localhost:8080/RestAPIFurb/equipamentos/4 \
  -H "Authorization: Bearer $TOKEN"
```

```json
{ "success": { "text": "equipamento removido" } }
```

> **Por que 200 e não 204?** O padrão REST mais comum para `DELETE` é **204 No Content**, mas o enunciado
> especifica um **corpo** de resposta — e corpo exige **200 OK** (204, por definição, não pode ter corpo).
> O enunciado prevalece; a decisão está registrada em [`docs/DECISOES.md`](docs/DECISOES.md).

E o **403**: o mesmo DELETE autenticado como `operador` (token válido, perfil insuficiente):

```bash
TOKEN_OPERADOR=$(curl -s -X POST http://localhost:8080/RestAPIFurb/auth/login \
  -H "Content-Type: application/json" \
  -d '{"login":"operador","senha":"Furb@2026"}' | jq -r .token)

curl -i -X DELETE http://localhost:8080/RestAPIFurb/equipamentos/3 \
  -H "Authorization: Bearer $TOKEN_OPERADOR"
```

```
HTTP/1.1 403 Forbidden
```

---

## Como rodar os testes

```bash
dotnet test
```

O comando roda a partir da raiz e resolve `RestAPIFurb.sln`, que já inclui `tests/RestAPIFurb.Testes`.
Para rodar apenas o projeto de testes:

```bash
dotnet test "tests/RestAPIFurb.Testes"
```

**Os testes não precisam do Docker.** A suíte usa `WebApplicationFactory<Program>` e troca o provider
Npgsql por **SQLite in-memory** — que continua sendo relacional, portanto colunas obrigatórias, tamanhos
máximos, chaves estrangeiras e índices únicos permanecem sendo exercitados.

---

## Estrutura de pastas

A camada de aplicação é organizada **por feature**, não por tipo de arquivo: abrir `Equipamento/` mostra
tudo o que o recurso faz (comandos, consultas, contratos de entrada, DTOs de saída, mapeador e regras
compartilhadas). O que é infraestrutura do padrão — bases genéricas, erros tipados e os *behaviors* do
pipeline — fica em `Comum/`.

```
PROVA SUFICIENCIA WEB II/
├─ RestAPIFurb.sln                      Solução com os 4 projetos + testes
├─ docker-compose.yml                   PostgreSQL 16 (+ serviço "api" opcional no profile "completo")
├─ Dockerfile                           Imagem multi-stage da API (opcional)
├─ Directory.Build.props                TargetFramework net8.0, nullable, GenerateDocumentationFile
├─ .editorconfig / .gitattributes / .gitignore / .dockerignore
├─ README.md                            Este arquivo
├─ docs/                                MAPA-REQUISITOS.md, ARGUICAO.md, DECISOES.md,
│                                       swagger.json (contrato OpenAPI 3 gerado pela aplicacao)
├─ colecao/                             Collection do Postman + requisicoes.http (REST Client)
├─ _scaffold-inicial-visual-studio/     Projeto original gerado pelo VS, mantido apenas como histórico
├─ tests/
│  └─ RestAPIFurb.Testes/               xUnit: integração (SQLite in-memory) + unitários
└─ src/
   ├─ RestAPIFurb.Dominio/              CAMADA 1 — Domínio. Puro: ZERO PackageReference.
   │  ├─ Entidades/                     Equipamento, TipoEquipamento, Usuario, PerfisUsuario
   │  │                                 Entidades ricas: setters private, construtor que exige
   │  │                                 os campos obrigatórios, métodos AlterarNome/AlterarTipo
   │  │                                 que validam antes de atribuir (invariantes).
   │  ├─ Repositorios/                  INTERFACES dos DAO: IEquipamentoRepositorio,
   │  │                                 ITipoEquipamentoRepositorio, IUsuarioRepositorio,
   │  │                                 IUnidadeDeTrabalho. Declaradas aqui, implementadas na Infra.
   │  └─ Excecoes/                      RegraDeNegocioException — é ela que as invariantes das
   │                                    entidades lançam (significado de negócio, sem nenhuma
   │                                    referência a HTTP). RecursoNaoEncontradoException e
   │                                    CredenciaisInvalidasException continuam declaradas: a
   │                                    segunda ainda é a origem da mensagem do 401.
   │
   ├─ RestAPIFurb.Aplicacao/            CAMADA 2 — Casos de uso. Depende SÓ do Domínio.
   │  │                                 UMA PASTA POR FEATURE; dentro dela, um arquivo por caso de
   │  │                                 uso (a mensagem) e um arquivo para o handler que o atende.
   │  ├─ Comum/                         Opcional<T> + OpcionalJsonConverterFactory + o atributo
   │  │  │                              TamanhoTextoOpcional: distinguem "campo ausente" de
   │  │  │                              "campo enviado como null" no PUT parcial.
   │  │  ├─ Requisicoes/                RequisicaoBase — raiz de todo contrato de entrada.
   │  │  ├─ Comandos/                   ComandoBase, ComandoCriarBase, ComandoAtualizarBase,
   │  │  │                              ComandoExcluirBase — as bases que todo comando herda.
   │  │  ├─ Consultas/                  ConsultarPorIdBase, ConsultarListaBase.
   │  │  ├─ Dto/                        EntidadeDtoBase (o Id que permite montar o Location),
   │  │  │                              MensagemSucessoDto e SaudeDto (envelopes do enunciado).
   │  │  ├─ Erros/                      ErrosDeAplicacao: EntidadeNaoExiste, Conflito,
   │  │  │                              RequisicaoInvalida, CredenciaisInvalidas, AcaoProibida.
   │  │  │                              FabricaErros: origem ÚNICA de cada mensagem de erro.
   │  │  ├─ Interfaces/                 IComandoComDadosValidaveis — opt-in da validação no pipeline.
   │  │  └─ Behaviors/                  RegistroLogBehavior e ValidacaoDataAnnotationsBehavior:
   │  │                                 responsabilidades transversais, fora dos handlers.
   │  ├─ Equipamento/                   FEATURE — o recurso do enunciado.
   │  │  ├─ Comandos/                   ComandoCriarEquipamento, ComandoAtualizarEquipamento,
   │  │  │                              ComandoExcluirEquipamento — cada um com o seu *Handler.
   │  │  ├─ Consultas/                  ConsultarEquipamentosPorFiltro, ConsultarEquipamentoPorId
   │  │  │                              — cada uma com o seu *Handler.
   │  │  ├─ Requisicoes/                CriarEquipamentoRequisicao (contratos de ENTRADA),
   │  │  │                              AtualizarEquipamentoRequisicao (as duas propriedades
   │  │  │                              Opcional<T>), CriarTipoEquipamentoRequisicao e
   │  │  │                              AtualizarTipoEquipamentoRequisicao (o "tipo" aninhado).
   │  │  ├─ Dto/                        EquipamentoDto, ListaEquipamentosDto — contratos de SAÍDA;
   │  │  │                              é o DTO que garante que datas de auditoria não vazem.
   │  │  ├─ Mapeadores/                 MapeadorEquipamento: entidade -> DTO, manual (sem AutoMapper).
   │  │  └─ Validacoes/                 ValidacoesEquipamento: regras e mensagens compartilhadas
   │  │                                 pelos handlers de criação e de atualização.
   │  ├─ TipoEquipamento/               FEATURE com a mesma anatomia: Comandos/ (criar, excluir),
   │  │                                 Consultas/ (lista, por id), Requisicoes/, Dto/, Mapeadores/.
   │  ├─ Usuario/                       FEATURE: Comandos/ (registrar, autenticar), Consultas/
   │  │                                 (por id), Requisicoes/, Dto/ (UsuarioDto sem senha/hash,
   │  │                                 TokenDto), Mapeadores/.
   │  └─ Seguranca/                     IServicoHashSenha, IGeradorTokenJwt, ClaimsJwt (contratos).
   │
   ├─ RestAPIFurb.Infraestrutura/       CAMADA 3 — Detalhes técnicos. Única que conhece EF/Npgsql/BCrypt.
   │  ├─ Contexto/                      ContextoRestApiFurb (DbContext + ApplyConfigurationsFromAssembly)
   │  ├─ Configuracoes/                 IEntityTypeConfiguration<T>: tabela, colunas snake_case,
   │  │                                 PK/FK/índices nomeados, check constraint.
   │  ├─ Repositorios/                  IMPLEMENTAÇÃO dos DAO + UnidadeDeTrabalho (SaveChangesAsync).
   │  ├─ Migrations/                    20260809142000_CriacaoEsquemaInicial — schema gerado pelo ORM.
   │  └─ Seguranca/                     GeradorTokenJwt (HS256), ServicoHashSenha (BCrypt), OpcoesJwt.
   │
   └─ RestAPIFurb.Api/                  CAMADA 4 — HTTP puro. ZERO regra de negócio.
      ├─ Program.cs                     Composição: DI, pipeline, UsePathBase, Swagger, Migrate+Seed.
      ├─ Controllers/                   EquipamentosController, TiposEquipamentoController,
      │                                 AutenticacaoController, SaudeController — todos herdam
      │                                 AcoesBase; os três primeiros recebem só IMediator.
      ├─ Comum/                         AcoesBase: ponto ÚNICO que traduz Result em status HTTP
      │                                 (LidarComRetornoGet/Post/Put/Delete/Ok).
      │                                 FabricaProblemas: RFC 7807 para toda a API.
      ├─ Filtros/                       FiltroEquipamento: os filtros de query (?nome=, ?tipoId=)
      │                                 do GET /equipamentos, agrupados em um objeto [FromQuery].
      ├─ Middlewares/                   MiddlewareTratamentoExcecoes: exceção -> status HTTP.
      ├─ Configuracoes/                 Swagger, Autenticação JWT, Injeção de dependência
      │                                 (AddMediator + os 2 behaviors do pipeline), Validação.
      ├─ Inicializacao/                 InicializadorBancoDados: Migrate + seed idempotente + setval.
      └─ appsettings.json               Kestrel na 8080, ConnectionStrings, seção Jwt.
```

### Regra de dependência

```
Api  ──────►  Aplicacao  ──────►  Dominio  ◄──────  Infraestrutura
 │                                   ▲                     │
 └───────────────────────────────────┼─────────────────────┘
                                     │
        Infraestrutura ──────► Aplicacao (implementa IServicoHashSenha e IGeradorTokenJwt)
```

| Projeto | Referencia | `PackageReference` | Por quê |
|---|---|---|---|
| `RestAPIFurb.Dominio` | **nada** | **nenhum** | Camada pura, e a **única** pura no sentido estrito. Não possui um único `PackageReference` — se algum dia aparecer um, a regra foi violada. |
| `RestAPIFurb.Aplicacao` | `Dominio` | `Mediator.Abstractions`, `FluentResults`, `Logging.Abstractions` (3, todos MIT) | Orquestra casos de uso: recebe a requisição, aplica a regra, chama a interface do repositório e devolve `Result<TDto>`. Os três pacotes são **abstrações** (`IRequest`, `Result<T>`, `ILogger<>`), não infraestrutura: nenhum deles conhece banco, HTTP ou JSON. |
| `RestAPIFurb.Infraestrutura` | `Dominio` **e** `Aplicacao` | EF Core, Npgsql, BCrypt, JWT | Implementa as interfaces de repositório (declaradas no Domínio) **e** as de segurança `IServicoHashSenha` / `IGeradorTokenJwt` (declaradas na Aplicação). É por isso que também referencia a Aplicação. |
| `RestAPIFurb.Api` | `Aplicacao` e `Infraestrutura` | JwtBearer, Swashbuckle, `Mediator.SourceGenerator`, `FluentResults` | Precisa da Aplicação para os casos de uso e da Infraestrutura apenas para **registrar** as implementações no container (`ConfiguracaoInjecaoDependencia.cs`). O gerador do mediador vive aqui porque este é o assembly de **composição**: é ele que enxerga todos os handlers ao mesmo tempo. |

As setas apontam sempre **para dentro**: o núcleo (Domínio) não sabe que existe banco, HTTP ou JSON.
A inversão acontece nas interfaces — quem depende do contrato é a infraestrutura, nunca o contrário.

Duas consequências que valem ser ditas em voz alta:

- **Só o Domínio tem zero pacotes.** A Aplicação passou a declarar três, e é isso que permite ao caso de
  uso devolver `Result<TDto>` em vez de lançar exceção. O Domínio continua intocado nesse ponto: suas
  invariantes lançam `RegraDeNegocioException`, porque uma entidade não pode aceitar um estado inválido e
  seguir adiante.
- **A troca de "serviço" por "comando + handler" não alterou uma linha de `RestAPIFurb.Infraestrutura`.**
  Nem contexto, nem configurações de mapeamento, nem repositórios, nem migrations — o que é, por si, a
  prova de que as camadas estavam realmente desacopladas.

### Fluxo de uma requisição

Tomando `POST /equipamentos` como exemplo, na ordem em que as peças entram:

| # | Peça | Arquivo | O que faz |
|---|---|---|---|
| 1 | Requisição | `Equipamento/Requisicoes/CriarEquipamentoRequisicao.cs` | Contrato de entrada; as DataAnnotations aqui produzem o **400** automático do `[ApiController]`. |
| 2 | Controller | `Api/Controllers/EquipamentosController.cs` | Três linhas: monta `new ComandoCriarEquipamento { Dados = requisicao }`, chama `mediador.Send(...)` e passa o resultado a `LidarComRetornoPost`. |
| 3 | Comando | `Equipamento/Comandos/ComandoCriarEquipamento.cs` | Mensagem sem comportamento: declara *qual* caso de uso e *o que* ele devolve (`Result<EquipamentoDto>`). |
| 4 | Pipeline | `Comum/Behaviors/` | `RegistroLogBehavior` (log e duração) e, dentro dele, `ValidacaoDataAnnotationsBehavior` (segunda fronteira de validação). |
| 5 | Handler | `Equipamento/Comandos/ComandoCriarEquipamentoHandler.cs` | O único lugar com a decisão: resolve o tipo (404), recusa duplicidade (409), cria a entidade e confirma. |
| 6 | Repositório (DAO) | `Infraestrutura/Repositorios/EquipamentoRepositorio.cs` | Só fala com o banco: consulta, `Adicionar`, `Atualizar`, `Remover`. Nenhum `if` de negócio. |
| 7 | Unidade de trabalho | `Infraestrutura/Repositorios/UnidadeDeTrabalho.cs` | Um `SaveChangesAsync` por requisição, em transação implícita. |
| 8 | Mapeador | `Equipamento/Mapeadores/MapeadorEquipamento.cs` | Entidade -> `EquipamentoDto`, no formato literal do enunciado. |
| 9 | Tradução para HTTP | `Api/Comum/AcoesBase.cs` | Sucesso -> **201** com header `Location`; falha -> o status do erro tipado (404, 409, 401, 403 ou 400) em `ProblemDetails`. |

Frase-chave para a arguição: **o controller escolhe o status, o handler decide, o repositório só fala com o
banco.** Nenhum handler conhece `HttpContext`; nenhum controller conhece repositório.

---

## Como inspecionar o banco criado pelo ORM

O ponto do requisito 2 é que **nenhuma tabela foi criada por SQL manual**: o schema abaixo foi gerado pelas
migrations do Entity Framework. Para conferir:

Com o **PostgreSQL local** (Opção A) — pelo `psql`, informando a porta do projeto:

```bash
psql -h localhost -p 5433 -U postgres -d prova_suficiencia
```

Ou pelo **DBeaver / pgAdmin**, com os dados da seção
[Credenciais e conexão ao banco](#credenciais-e-conexão-ao-banco).

Com o **container** (Opção B) — o `psql` já vem dentro da imagem, não é preciso ter cliente instalado:

```bash
docker exec -it restapifurb-postgres psql -U postgres -d prova_suficiencia
```

Já dentro do `psql`:

```sql
\dt                    -- lista as tabelas: equipamentos, tipos_equipamento, usuarios (+ __EFMigrationsHistory)
\d equipamentos        -- colunas, tipos, PK, FK e índices da tabela de equipamentos
\d tipos_equipamento   -- mostra o índice único uk_tipos_equipamento_nome
\d usuarios            -- mostra uk_usuarios_login, uk_usuarios_email e a check constraint ck_usuarios_perfil

SELECT * FROM "__EFMigrationsHistory";   -- prova de que o schema veio da migration
SELECT * FROM equipamentos;
\q
```

Ou em uma linha só, sem sessão interativa:

```bash
psql -h localhost -p 5433 -U postgres -d prova_suficiencia -c "\d equipamentos"
```

No Windows, se o `psql` não estiver no `PATH`, chame pelo caminho completo:

```powershell
$env:PGPASSWORD = 'postgres'; & 'C:\Program Files\PostgreSQL\18\bin\psql.exe' -h localhost -p 5433 -U postgres -d prova_suficiencia -c "\dt"
```

### Reiniciar os dados para ensaiar a demonstração

Depois de criar, alterar e remover equipamentos durante um ensaio, esvazie as tabelas mantendo o schema:

```powershell
$env:PGPASSWORD = 'postgres'; & 'C:\Program Files\PostgreSQL\18\bin\psql.exe' -h localhost -p 5433 -U postgres -d prova_suficiencia -c "TRUNCATE TABLE equipamentos, tipos_equipamento, usuarios RESTART IDENTITY CASCADE;"
```

Na próxima subida da API o *seed* roda de novo (ele só insere quando as tabelas estão vazias) e o
`RESTART IDENTITY` faz os ids voltarem a 1, 2 e 3 — então o `POST` de exemplo do enunciado volta a receber o
**id 4**, exatamente como no PDF.

O que se espera ver em `\d equipamentos`:

| Coluna | Tipo | Restrição |
|---|---|---|
| `id` | `integer` | PK `pk_equipamentos`, identity gerada pelo banco |
| `nome` | `character varying(120)` | `not null` |
| `tipo_equipamento_id` | `integer` | `not null`, FK `fk_equipamentos_tipos_equipamento` → `tipos_equipamento(id)` `ON DELETE RESTRICT` |
| `data_criacao` | `timestamp with time zone` | `not null` |
| `data_atualizacao` | `timestamp with time zone` | nulo permitido |

Índices: `ix_equipamentos_nome`, `ix_equipamentos_nome_tipo` e `IX_equipamentos_tipo_equipamento_id`.
Classe no **singular** (`Equipamento`), tabela no **plural** (`equipamentos`), colunas em **snake_case** —
tudo declarado explicitamente em `src/RestAPIFurb.Infraestrutura/Configuracoes/EquipamentoConfiguracao.cs`,
sem pacote de convenção automática, para que o mapeamento seja visível e defensável na arguição.

---

## Documentação complementar

| Arquivo | Conteúdo |
|---|---|
| [`docs/MAPA-REQUISITOS.md`](docs/MAPA-REQUISITOS.md) | Cada item do enunciado e seu percentual ligado ao arquivo que o atende e ao passo a passo para demonstrá-lo em menos de 60 segundos. **Comece por aqui na correção.** |
| [`docs/ARGUICAO.md`](docs/ARGUICAO.md) | Roteiro de estudo: perguntas prováveis da arguição oral com as respostas. |
| [`docs/DECISOES.md`](docs/DECISOES.md) | Cada decisão de projeto e sua justificativa em uma linha (200 vs. 204 no DELETE, `Opcional<T>`, `audiovisual` em minúsculas etc.). |
| [`docs/swagger.json`](docs/swagger.json) | Documento **OpenAPI 3** gerado pela própria aplicação em execução, salvo no repositório para consulta offline. É o mesmo conteúdo servido em `/RestAPIFurb/swagger/v1/swagger.json`. |
| [`colecao/`](colecao/) | Collection do **Postman** (`RestAPIFurb.postman_collection.json`) na ordem de demonstração, com `{{baseUrl}}` e `{{token}}` preenchido automaticamente pelo script do request de login, e `requisicoes.http` para o REST Client do VS Code. |

---

## Entrega

| Item | Prazo / Detalhe |
|---|---|
| **Push no GitHub** | até **12/08/2026** |
| **Envio do link** | e-mail para **LPA@FURB.BR** com o link do repositório |
| **Arguição oral** | **13/08/2026**, entre **18h30 e 22h**, com a professora Luciana — sem possibilidade de reagendamento |

> A nota só é validada na arguição oral: todo o código precisa ser explicável linha a linha. Por isso o
> projeto tem comentários e XML docs explicando o *porquê* de cada decisão, e não apenas o *o quê*.
> Antes da arguição, rode a demonstração ponta a ponta pelo menos duas vezes (clone limpo → banco no ar →
> `dotnet run`) e deixe o Swagger aberto com o token já obtido.
