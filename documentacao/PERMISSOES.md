# Perfis e permissões

Dois perfis: **Usuario** (padrão) e **Admin**. O perfil fica na coluna `Role` de `Usuarios` e no claim de role do token JWT. O token vale 2 horas.

## Matriz

| Rota | Anônimo | Usuario | Admin | Teste que prova (`PermissoesTests`) |
|------|---------|---------|-------|--------------------------------------|
| `POST /api/Usuarios` (cadastro) | sim (201) | n/a | sim | `Cadastro_Anonimo_Cria201_E_NuncaCriaAdmin_MesmoComRoleNoCorpo` |
| `POST /api/Auth/login` | sim | sim | sim | `ContaAntiga_ComSenhaCurta_ContinuaEntrando`, `Login_CredenciaisErradas...` |
| `GET /api/Auth/me` | 401 | sim | sim | `Me_Anonimo401_Usuario_E_Admin_VeemRole` |
| `POST /api/Simulacao` (simular) | sim | sim | sim | `Simular_Anonimo_Usuario_E_Admin_Podem` |
| `POST /api/Simulacao/salvar`, `GET /api/Simulacao/historico` | 401 | só as próprias | as próprias | `SalvarEHistorico_Anonimo401_UsuarioSoVeAsPrprias` |
| `GET /api/Simulacao/{id}` | 401 | só a própria (outra = 404) | qualquer | `DetalheDeSimulacao_Anonimo401_Dono200_Outro404_Admin200` |
| `GET /api/Usuarios` | 401 | **403** | sim | `ListarUsuarios_Anonimo401_Usuario403_Admin200` |
| `GET /api/Usuarios/{id}` | 401 | só o próprio (outro = **403**) | qualquer | `ObterUsuario_Anonimo401_ProprioOk_OutroForbidden_AdminQualquer` |
| `PUT /api/Usuarios/{id}` | 401 | só o próprio, sem alterar role | qualquer | `AtualizarUsuario_...`, `Usuario_NaoAlteraOProprioRole` |
| `DELETE /api/Usuarios/{id}` | 401 | **403** | sim (não remove o último Admin) | `DeletarUsuario_Anonimo401_Usuario403_Admin200_UltimoAdminProtegido` |
| `GET /api/Simulacao/todas` (somente leitura) | 401 | 403 | sim | `TodasAsSimulacoes_Anonimo401_Usuario403_Admin200` |
| `POST /api/Simulacao/comparar` | sim | sim | sim | `ComparacaoApiTests` |
| `POST /api/Perfil/analisar`, `GET`, `PUT`, `DELETE /api/Perfil` | 401 | só o próprio | só o próprio | `PerfilApiTests` (`SemToken_...`, `UsuarioB_NaoVe...`, `Admin_TemSoOProprioPerfil...`) |

O perfil financeiro é dado pessoal sensível: nenhuma rota recebe Id de usuário e o dono é sempre o usuário do token. Nem o Admin tem rota para ler o perfil de outra pessoa.

## Como é aplicado

1. **Controller:** `[Authorize]` (token válido) e `[Authorize(Policy = "SomenteAdmin")]` nas rotas só de Admin. Sem token: 401 sem corpo (o frontend depende disso). Token válido sem o perfil: 403 no envelope `{ success:false, message, data:null }`.
2. **Serviço:** toda operação recebe quem está pedindo (`UsuarioAutenticado`) e confere o dono de novo (`UsuarioService`, `SimulacaoService`). Trocar o Id na URL não dá acesso: Usuario que pede conta alheia recebe 403 antes de qualquer consulta (não revela se o Id existe); simulação alheia devolve 404.
3. **Admin vê tudo, Usuario só o que é seu.** `GET /api/Simulacao/historico` devolve sempre as simulações de quem pede, inclusive para Admin; para ver as de todos o Admin usa `/api/Simulacao/todas`.

## Regras adicionais

- Cadastro público cria **sempre** `Usuario`, mesmo que o corpo traga `role` ou `id` (os DTOs de entrada não têm esses campos).
- Nenhuma rota altera `Role`. O primeiro Admin vem da configuração (`Admin:Email` e `Admin:Senha`, via User Secrets ou variável de ambiente) e só é criado se ainda não existir nenhum Admin. Se já existir uma conta com esse e-mail, nada é feito (a conta não é promovida) e o log pede outro e-mail ou a remoção da conta; isso evita que alguém cadastre antes o e-mail do Admin.
- O último Admin não pode ser removido (400).
- Token emitido antes desta refatoração (sem claim de role) é tratado como Usuario, nunca como Admin.
- Senha: 8 a 72 bytes, com maiúscula, minúscula, número e caractere especial. Vale no cadastro; o login não exige tamanho mínimo, para contas antigas continuarem entrando.
- E-mail único (409), comparado sem diferenciar maiúsculas.

## Limitação conhecida

O perfil vem do token: se um Admin for rebaixado ou removido, o token dele continua valendo até expirar (no máximo 2 horas). Aceito para o TCC; ver `SEGURANCA.md`.
