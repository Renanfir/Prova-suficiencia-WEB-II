# RestAPIFurb

Web service REST de controle de equipamentos, em .NET 8 com PostgreSQL.

Renan Rother · 2026/2

## O que a API faz

Cadastro de equipamentos e de seus tipos, com autenticação por token JWT. A **leitura é pública**; criar,
alterar e remover exigem token, e a remoção exige perfil `ADMINISTRADOR`.

| Recurso | Endpoints | Autorização |
|---|---|---|
| Autenticação | `POST /auth/registrar` · `POST /auth/login` | pública |
| | `GET /auth/eu` | token |
| | `GET /auth/usuarios/{id}` | `ADMINISTRADOR` |
| Equipamentos | `GET` · `GET /{id}` | pública |
| | `POST` · `PUT /{id}` | token |
| | `DELETE /{id}` | `ADMINISTRADOR` |
| Tipos de equipamento | `GET /tipos` · `GET /tipos/{id}` | pública |
| | `POST /tipos` | token |
| | `DELETE /tipos/{id}` | `ADMINISTRADOR` |

URL base: **http://localhost:8080/RestAPIFurb/** · Swagger: **/RestAPIFurb/swagger**

Dois comportamentos que fogem do CRUD trivial:

- **O `PUT` é parcial.** Só os campos enviados mudam; os ausentes permanecem como estão. Enviar um campo
  como `null` explícito é tentativa de remoção e responde **400** — a distinção entre "ausente" e "nulo"
  vem do tipo `Opcional<T>`.
- **O tipo do equipamento é resolvido por `id` ou por `nome`.** Um `tipo.id` existente tem precedência e o
  `tipo.nome` do corpo é ignorado. Se o `id` não existir (ou não vier), o tipo é buscado pelo nome, sem
  diferenciar caixa, e **criado** caso não exista. Sem nenhum dos dois, **400**.

Todo erro sai em **RFC 7807** (`ProblemDetails`), com `type`, `title`, `status`, `detail`, `instance` e
`traceId`, servido como `application/problem+json`.

## Tecnologias

| | |
|---|---|
| .NET 8 (`net8.0`) com ASP.NET Core | controllers, não Minimal API |
| PostgreSQL via Entity Framework Core 8 | tabelas geradas por *migrations*, sem SQL manual |
| JWT com HMAC-SHA256 | `Microsoft.AspNetCore.Authentication.JwtBearer`; senha em BCrypt |
| Swashbuckle | Swagger UI + OpenAPI 3, com botão **Authorize** |
| `Mediator` (martinothamar) | despacha comandos e consultas, mantendo o controller fino. **Não** é o MediatR: este gera o despachante em tempo de compilação e é MIT |
| `FluentResults` | falha de negócio é valor de retorno (`Result<T>`), não exceção |

## Arquitetura

Quatro projetos, com os modelos separados dos serviços de acesso a dados (repositórios no papel de DAO):

```
src/
├── RestAPIFurb.Dominio/          Entidades ricas, interfaces de repositório, exceções de negócio
├── RestAPIFurb.Aplicacao/        Casos de uso: um comando ou consulta + um handler para cada
├── RestAPIFurb.Infraestrutura/   DbContext, mapeamento, repositórios, migrations, BCrypt, JWT
└── RestAPIFurb.Api/              Controllers, middleware de erros, Swagger, DI
```

As dependências apontam sempre para dentro: `Api → Aplicacao → Dominio ← Infraestrutura`. O `Dominio` não
referencia nenhum outro projeto e **não tem um único `PackageReference`** — nem o do Entity Framework, porque
o mapeamento não mora nele.

O mapeamento fica na Infraestrutura, em classes `IEntityTypeConfiguration<T>` (Fluent API, sem anotações nas
entidades), seguindo a nomenclatura de banco: **classe no singular, tabela no plural, colunas em
`snake_case`**, com PK, FK, índices e *check constraints* nomeados explicitamente.

A camada de aplicação é organizada **por feature** (`Equipamento/`, `TipoEquipamento/`, `Usuario/`): abrir a
pasta do recurso mostra tudo o que ele faz.

## Como rodar

### 1. Banco de dados

Instale o PostgreSQL marcando o componente **PostgreSQL Server**, na porta **5433**, com senha `postgres`
para o superusuário `postgres`. Ou suba em container, que publica a mesma porta:

```bash
docker compose up -d
```

**Não é preciso criar banco nem tabela.** Na primeira execução a aplicação cria o banco
`prova_suficiencia`, aplica as *migrations* e insere a carga inicial — o seed é idempotente, reiniciar não
duplica dados.

### 2. Executar

```bash
dotnet run --project "src/RestAPIFurb.Api"
```

A connection string já vem preenchida em `src/RestAPIFurb.Api/appsettings.json`. Para apontar para outra
porta ou senha sem editar o repositório, sobrescreva por variável de ambiente:

```bash
export ConnectionStrings__PostgreSql="Host=localhost;Port=5432;Database=prova_suficiencia;Username=postgres;Password=SUA_SENHA"
```

Acesse: **http://localhost:8080/RestAPIFurb/swagger**

> Se a porta 8080 estiver ocupada, `export ASPNETCORE_URLS="http://0.0.0.0:8081"` resolve — o prefixo
> `/RestAPIFurb` continua o mesmo.

### 3. Testar no Swagger

O seed cria dois usuários, para que a diferença entre 401 e 403 seja demonstrável de imediato:

| Login | Senha | Perfil | Pode remover? |
|---|---|---|---|
| `admin` | `Furb@2026` | `ADMINISTRADOR` | sim |
| `operador` | `Furb@2026` | `OPERADOR` | não — recebe **403** |

1. `POST /auth/login` com `{"login":"admin","senha":"Furb@2026"}` e copie o `token` da resposta
2. Clique em **Authorize** no topo da página e cole apenas o token, sem o prefixo `Bearer`
3. Os endpoints protegidos ficam liberados — os `GET` já funcionavam sem token

> Credenciais e chave JWT são de demonstração, versionadas de propósito para o projeto rodar em qualquer
> máquina sem configuração extra. Em um sistema real ficariam fora do repositório; a chave pode ser
> sobrescrita por `Jwt__ChaveSecreta`.

## Dados iniciais

| `tipos_equipamento` | | `equipamentos` | |
|---|---|---|---|
| id 1 | Computador | id 1 | Notebook Dell (tipo 1) |
| id 2 | audiovisual | id 2 | Projetor Epson (tipo 2) |
| id 3 | Impressora | id 3 | Notebook Lenovo (tipo 1) |

Para conferir que o schema saiu do ORM e não de script manual:

```bash
psql -h localhost -p 5433 -U postgres -d prova_suficiencia -c "\d equipamentos"
```

`SELECT * FROM "__EFMigrationsHistory";` mostra a migration aplicada. Para reiniciar os dados mantendo o
schema, um `TRUNCATE TABLE equipamentos, tipos_equipamento, usuarios RESTART IDENTITY CASCADE;` faz o seed
rodar de novo na próxima subida, com os ids voltando a 1, 2 e 3.
