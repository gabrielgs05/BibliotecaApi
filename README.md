# Biblioteca API

API REST em **ASP.NET Core (.NET 8)** com **Dapper + SQLite** para controle de uma biblioteca: cadastro de usuários e livros, empréstimos, devoluções e cálculo de multa.

## Como executar

### Pré-requisitos
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`dotnet --version` deve mostrar 8.x)
- (Opcional) `sqlite3` ou o [DB Browser for SQLite](https://sqlitebrowser.org/) para inspecionar/alterar o banco nos testes

### Passo a passo
```bash
cd BibliotecaApi            # a pasta que contém o BibliotecaApi.csproj
dotnet restore
dotnet run --launch-profile http
```

A API sobe em **http://localhost:5023** e o Swagger abre em **http://localhost:5023/swagger**.

> **Importante:** execute sempre de dentro da pasta do projeto. O caminho do banco (`Data Source = Biblioteca.db`) e o `appsettings.json` são relativos ao diretório atual.

### Banco de dados
O SQLite já acompanha o projeto (`Biblioteca.db`). Na inicialização, a classe `DatabaseInitializer` aplica os ajustes de schema pendentes (coluna `Usuarios.possui_atraso` e índice único de CPF), então funciona mesmo com um banco antigo. O mesmo ajuste está em `Database/001_usuarios_possui_atraso.sql`.

### Executar com Docker

Pré-requisito: Docker com Docker Compose (`docker compose version`).

```bash
# na pasta do projeto (onde estão o Dockerfile e o docker-compose.yml)
docker compose up --build
```

- API: **http://localhost:5023** · Swagger: **http://localhost:5023/swagger**
- O banco usado pelo container é `./data/Biblioteca.db` (cópia do banco de exemplo), montado como volume em `/data`. Ele **persiste** entre execuções e fica fora da imagem.
- Token customizado: `API_TOKEN=meu-token docker compose up --build` (PowerShell: `$env:API_TOKEN="meu-token"; docker compose up --build`).
- Parar: `Ctrl+C` ou `docker compose down`.
- Voltar ao banco de exemplo original: `docker compose down` e depois `cp Biblioteca.db data/Biblioteca.db`.
- Ver logs: `docker compose logs -f api`.

Detalhes: o `Dockerfile` usa build em dois estágios (SDK compila, imagem `aspnet:8.0` executa na porta 8080); o compose mapeia `5023 → 8080` e injeta `Auth__ApiToken` e `ConnectionStrings__Database` por variável de ambiente (o `ConfigurationHelper` lê variáveis de ambiente além do `appsettings.json`). O serviço roda como `root` apenas para evitar problemas de permissão de escrita do SQLite no volume em Linux; ajuste isso para produção. O Swagger só aparece porque `ASPNETCORE_ENVIRONMENT=Development`.

## Autenticação

Todos os endpoints exigem o header:

```
Authorization: Bearer <token>
```

O token esperado é lido da configuração `Auth:ApiToken`.

| Onde | Como |
|---|---|
| Desenvolvimento | `appsettings.json` → `"Auth": { "ApiToken": "troque-este-token-em-producao" }` |
| Produção | variável de ambiente `Auth__ApiToken` (o `__` vira `:` na configuração do .NET) |

Exemplos de variável de ambiente:
```bash
export Auth__ApiToken="meu-token-secreto"          # Linux/macOS
$env:Auth__ApiToken = "meu-token-secreto"          # PowerShell
```
Em hospedagem real, defina a variável no serviço (App Service, container, Kubernetes Secret, cofre de segredos etc.) em vez de deixar o segredo no repositório.

Token ausente ou inválido retorna **401**:
```json
{ "sucesso": false, "conteudo": null, "mensagem_erro": "Token de autenticação ausente ou inválido." }
```

No Swagger, clique em **Authorize** e informe apenas o token (o prefixo `Bearer` é adicionado sozinho).

## Endpoints

| Método | Rota | Descrição |
|---|---|---|
| GET | `/livro/listar` | Lista todos os livros |
| POST | `/livro/cadastrar` | Cadastra livro (`titulo`, `autor`, `isbn` com 13 dígitos) |
| POST | `/usuario/cadastrar` | Cadastra usuário (`nome`, `cpf` com 11 dígitos, `email`) |
| POST | `/emprestimo/cadastrar` | Registra empréstimo (`idUsuario`, `idLivro`, `dataPrevistaDevolucao`) |
| POST | `/emprestimo/devolver` | Registra devolução (`idEmprestimo`) |

Todas as respostas seguem o formato `{ "sucesso": bool, "conteudo": ..., "mensagem_erro": string|null }`.

## Desafios

Resumo (todos implementados):

| # | Desafio | Tipo | Status |
|---|---|---|---|
| 1 | Validar CPF duplicado no cadastro de usuário | Feature | ✅ Implementado |
| 2 | Validar ISBN com exatamente 13 dígitos numéricos | Feature | ✅ Implementado |
| 3 | Multa gerada mesmo com devolução no prazo | Bug | ✅ Corrigido |
| 4 | Permite emprestar livro já emprestado | Bug | ✅ Corrigido |
| 5 | Listar todos os livros (`GET /livro/listar`) | Feature | ✅ Implementado |
| 6 | Impedir novo empréstimo se o usuário tiver atraso (+ marcação no banco) | Feature | ✅ Implementado |
| 7 | Nova regra de multa (R$ 2,00/dia até 3 dias, R$ 3,50/dia a partir do 4º, máx. R$ 50,00) | Feature | ✅ Implementado |
| 8 | Autenticação Bearer / API Token (401 para token inválido) | Feature | ✅ Implementado (API Token) |

### O que foi alterado em cada desafio

#### 1. Validar CPF duplicado ✅
- `Infrastructure/Repositories/UsuarioRepository.cs`: novo `ExisteCpfAsync(cpf)` (apenas um `SELECT EXISTS`, não insere nada).
- `UseCases/Usuario/CadastrarUsuarioUC.cs`: após validar a entidade, chama `ExisteCpfAsync`; se o CPF existir, lança `RegraNegocioException("Usuário com este CPF já está cadastrado.")` e o insert não é executado.
- `Infrastructure/Data/DatabaseInitializer.cs`: cria o índice único `ux_usuarios_cpf` para que o próprio banco impeça duplicados.
- Resultado da API: `{ "sucesso": false, "conteudo": null, "mensagem_erro": "Usuário com este CPF já está cadastrado." }`.

#### 2. Validar ISBN ✅
- `Domain/Entities/LivroEntity.cs`, método `ValidarDados`: a regra antiga era "só dígitos". Agora exige `isbn.Length == 13` e apenas caracteres `0-9`; caso contrário lança `"ISBN deve conter exatamente 13 dígitos numéricos."` (retornado como 400).

#### 3. BUG: multa mesmo devolvendo no prazo ✅
- `Domain/Entities/EmprestimoEntity.cs`, método `CalcularMulta`: retorna `0` quando `DataDevolucao <= DataPrevistaDevolucao`. `RegistrarDevolucao` passou a receber a data (`RegistrarDevolucao(DateTime)`).
- Causas relacionadas também corrigidas:
  - `Infrastructure/Repositories/EmprestimoRepository.cs`, `ObterPorIdAsync`: o alias tinha erro de digitação (`dataEmpretimo`) e não lia `valor`, `multa` e `total`; agora todos os campos são carregados.
  - `UseCases/Emprestimo/DevolverEmprestimoUC.cs`: removida a chamada `_emprestimoRepository.Cadastrar(emprestimo)` que **inseria um empréstimo duplicado** a cada devolução. Agora só atualiza o registro existente.

#### 4. BUG: emprestar livro já emprestado ✅
- `EmprestimoRepository.cs`: novo `LivroEstaEmprestadoAsync(idLivro)` (existe empréstimo do livro com `data_devolucao IS NULL`).
- `UseCases/Emprestimo/CadastrarEmprestimoUC.cs`: antes do insert, se o livro estiver emprestado lança `"Este livro já está emprestado e ainda não foi devolvido."`.
- Validações extras no mesmo caso de uso: `"Usuário não encontrado."` e `"Livro não encontrado."` (via `ExisteAsync` em `UsuarioRepository` e `LivroRepository`).

#### 5. Listar todos os livros ✅
- `Infrastructure/Repositories/LivroRepository.cs`: novo método `Listar()`.
- `UseCases/Livro/ListarLivrosUC.cs` (novo) e `UseCases/Livro/DTO/LivroOutputDTO.cs` (novo): convertem as entidades em `{ id, titulo, autor, isbn }`.
- `Application/Api/Controllers/LivroController.cs`: nova action `Listar` com `[HttpGet]` (rota `/livro/listar`).
- `Application/Api/Responses/ApiResponse.cs`: `[JsonPropertyName]` nas propriedades para a resposta sair como `sucesso`, `conteudo` e `mensagem_erro`, igual ao exemplo do desafio.

#### 6. Impedir novo empréstimo com atraso ✅
- **Banco:** nova coluna `Usuarios.possui_atraso INTEGER NOT NULL DEFAULT 0`. É criada automaticamente na inicialização por `Infrastructure/Data/DatabaseInitializer.cs` (chamado no `Program.cs`), já está aplicada no `Biblioteca.db` e o script está em `Database/001_usuarios_possui_atraso.sql`.
- `EmprestimoRepository.cs`: novo `UsuarioPossuiAtrasoAsync(idUsuario, agora)` (empréstimo sem devolução com `data_prevista_devolucao < agora`).
- `UsuarioRepository.cs`: novo `AtualizarPossuiAtrasoAsync` (grava a marcação). `Domain/Entities/UsuarioEntity.cs`: nova propriedade `PossuiAtraso`.
- `CadastrarEmprestimoUC.cs`: recalcula o atraso, atualiza a marcação e, se houver atraso, lança `"Usuário com empréstimo em atraso não pode realizar novo empréstimo."`.
- `DevolverEmprestimoUC.cs`: após devolver, recalcula e atualiza a marcação (continua `1` se ainda restar outro atraso; vira `0` quando não restar nenhum).

#### 7. Nova regra de multa ✅
- `Domain/Entities/EmprestimoEntity.cs`:
  - Constantes no topo: `DiasComMultaInicial = 3`, `MultaDiariaInicial = 2.00`, `MultaDiariaAposInicial = 3.50`, `MultaMaxima = 50.00`.
  - `CalcularMulta` calcula os dias completos de atraso e aplica: `min(dias, 3) × 2,00 + max(dias − 3, 0) × 3,50`, limitado a R$ 50,00.
  - Exemplos: 2 dias = R$ 4,00 · 5 dias = 3×2,00 + 2×3,50 = R$ 13,00 · 20 dias = R$ 50,00 (limitado).

#### 8. Autenticação (API Token via Bearer) ✅
- `Infrastructure/Auth/ApiTokenAuthenticationHandler.cs` (novo): lê `Authorization: Bearer <token>`, compara em tempo constante com `Auth:ApiToken` e, se for inválido ou ausente, responde **401** com JSON.
- `Program.cs`: registra a autenticação (`AddAuthentication` + `AddScheme`), `AddAuthorization`, `UseAuthentication()` antes de `UseAuthorization()` e o botão **Authorize** no Swagger.
- `appsettings.json`: nova seção `"Auth": { "ApiToken": "..." }`.
- `LivroController`, `UsuarioController` e `EmprestimoController`: `[Authorize]` na classe, então **todos** os endpoints exigem token.

### Alterações transversais (afetam vários desafios)
- `Domain/Exceptions/RegraNegocioException.cs` (novo): entidades e casos de uso lançam essa exceção nas violações de regra. Os controllers devolvem 400 com a mensagem limpa (necessário para o JSON exato pedido nos desafios 1 e 4). Erros inesperados viram 500 genérico, com log. Os `try/catch` dos casos de uso, que reembrulhavam a mensagem com prefixos, foram removidos.
- Controllers: endpoints que retornam id usam `ApiResponse<int?>`, para que as falhas devolvam `"conteudo": null` (e não `0`).
- `Program.cs`: `SupportNonNullableReferenceTypes()` no Swagger, para strings obrigatórias não aparecerem como `nullable`.
- `Infrastructure/Data/ConfigurationHelper.cs`: também lê variáveis de ambiente (usado no Docker para `ConnectionStrings__Database` e `Auth__ApiToken`).
- Docker: `Dockerfile`, `docker-compose.yml`, `.dockerignore` e `data/Biblioteca.db`.

## Como testar localmente

### Preparação
Os testes valem tanto para `dotnet run` quanto para Docker (mesma porta, `5023`). Use o Swagger (`/swagger`, botão **Authorize**), o arquivo `BibliotecaApi.http` (VS/VS Code com REST Client) ou `curl`. Nos exemplos:

```bash
BASE=http://localhost:5023
TOKEN=troque-este-token-em-producao
AUTH="Authorization: Bearer $TOKEN"
```

> **Banco nos comandos `sqlite3`:** com `dotnet run` o arquivo é `Biblioteca.db`; com Docker é `data/Biblioteca.db`. Os exemplos abaixo usam `Biblioteca.db` (troque o caminho se estiver no Docker).
>
> **Atenção ao banco de exemplo:** o usuário `1` já tem empréstimos antigos **não devolvidos e vencidos** (e o livro `1` está emprestado). Por isso ele é bloqueado por atraso (ótimo para o teste 6). Para os demais testes, crie um usuário novo e use o livro `2`.

### 8 — Autenticação
```bash
curl -i $BASE/livro/listar                                  # 401 (sem token)
curl -i -H "Authorization: Bearer errado" $BASE/livro/listar # 401 (token inválido)
curl -i -H "$AUTH" $BASE/livro/listar                        # 200
```

### 5 — Listar livros
```bash
curl -H "$AUTH" $BASE/livro/listar
```

### 2 — ISBN
```bash
# 13 dígitos -> sucesso
curl -H "$AUTH" -H "Content-Type: application/json" -X POST $BASE/livro/cadastrar \
  -d '{"titulo":"O Senhor dos Anéis","autor":"J.R.R. Tolkien","isbn":"9788533613379"}'
# 10 dígitos ou com letras/hífen -> "ISBN deve conter exatamente 13 dígitos numéricos."
curl -H "$AUTH" -H "Content-Type: application/json" -X POST $BASE/livro/cadastrar \
  -d '{"titulo":"X","autor":"Y","isbn":"8550804606"}'
```

### 1 — CPF duplicado
Rode duas vezes o mesmo comando; a segunda deve retornar `"Usuário com este CPF já está cadastrado."`
```bash
curl -H "$AUTH" -H "Content-Type: application/json" -X POST $BASE/usuario/cadastrar \
  -d '{"nome":"Maria","cpf":"99988877766","email":"maria@email.com"}'
```
Anote o `id` retornado (ex.: `2`) para os próximos testes.

### 4 — Livro já emprestado
```bash
# livro 1 já está emprestado no banco de exemplo
curl -H "$AUTH" -H "Content-Type: application/json" -X POST $BASE/emprestimo/cadastrar \
  -d '{"idUsuario":2,"idLivro":1,"dataPrevistaDevolucao":"2030-01-01T00:00:00"}'
# -> "Este livro já está emprestado e ainda não foi devolvido."

# livro 2 está livre -> sucesso (anote o id do empréstimo)
curl -H "$AUTH" -H "Content-Type: application/json" -X POST $BASE/emprestimo/cadastrar \
  -d '{"idUsuario":2,"idLivro":2,"dataPrevistaDevolucao":"2030-01-01T00:00:00"}'
```

### 6 — Usuário com atraso
```bash
# usuário 1 tem empréstimos vencidos
curl -H "$AUTH" -H "Content-Type: application/json" -X POST $BASE/emprestimo/cadastrar \
  -d '{"idUsuario":1,"idLivro":3,"dataPrevistaDevolucao":"2030-01-01T00:00:00"}'
# -> "Usuário com empréstimo em atraso não pode realizar novo empréstimo."

sqlite3 Biblioteca.db "SELECT id, nome, possui_atraso FROM Usuarios;"   # usuário 1 fica com possui_atraso = 1
```
A flag é recalculada ao tentar um novo empréstimo e ao devolver; só volta a `0` quando o usuário não tem mais nenhum empréstimo vencido sem devolução.

### 3 e 7 — Multa (devolução no prazo e com atraso)
A API não aceita criar empréstimo com data passada, então simule o atraso alterando a data prevista direto no banco (troque `ID` pelo id do empréstimo):

```bash
# 3) no prazo: devolva logo após criar -> Multa: R$0.00, Total a pagar: R$5.00
curl -H "$AUTH" -H "Content-Type: application/json" -X POST $BASE/emprestimo/devolver -d '{"idEmprestimo":ID}'

# 7) com atraso: crie um empréstimo novo, depois "envelheça" a data prevista e devolva
sqlite3 Biblioteca.db "UPDATE Emprestimos SET data_prevista_devolucao = datetime('now','-5 days','localtime') WHERE id = ID;"
curl -H "$AUTH" -H "Content-Type: application/json" -X POST $BASE/emprestimo/devolver -d '{"idEmprestimo":ID}'
```

| Dias de atraso | Cálculo | Multa | Total (com R$ 5,00 do empréstimo) |
|---|---|---|---|
| 0 (no prazo) | — | R$ 0,00 | R$ 5,00 |
| 2 | 2 × 2,00 | R$ 4,00 | R$ 9,00 |
| 5 | 3 × 2,00 + 2 × 3,50 | R$ 13,00 | R$ 18,00 |
| 20 | limitado ao máximo | R$ 50,00 | R$ 55,00 |

Para repetir os cenários, troque `'-5 days'` por `'-2 days'` ou `'-20 days'`. Após devolver, o livro volta a ficar disponível e o empréstimo pode ser refeito.

## Arquitetura

Fluxo de uma requisição: **Controller → UseCase → Entity (regras) → Repository → banco**.

| Pasta | Responsabilidade |
|---|---|
| `Application/Api` | Camada HTTP: controllers (autorização, tradução de exceção em 200/400/401/500) e `ApiResponse` (envelope padrão). Sem regra de negócio. |
| `UseCases` | Um caso de uso por operação: orquestra validações, repositórios e entidades. `DTO` define os dados de entrada/saída da API. |
| `Domain/Entities` | Regras de negócio puras (validação de ISBN/CPF, data prevista, cálculo de multa). |
| `Domain/Exceptions` | `RegraNegocioException`: erro de regra → 400 com a mensagem para o cliente. |
| `Infrastructure/Repositories` | Acesso a dados (SQL com Dapper). Só lê e grava. |
| `Infrastructure/Data` | Conexão SQLite (`DbSession`), leitura de configuração e `DatabaseInitializer`. |
| `Infrastructure/Auth` | Handler da autenticação por API Token. |
| `Infrastructure/IOC` | Ponto reservado para registro de dependências (hoje vazio: os objetos são criados com `new`). |
