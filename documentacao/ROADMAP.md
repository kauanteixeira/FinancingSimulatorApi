# Roadmap (etapa 2 em diante)

Nada aqui foi implementado: não existem endpoints, entidades nem telas destas funcionalidades. Esta etapa só deixou os pontos de extensão prontos.

## Pontos de extensão já prontos

| Ponto | Onde | Como será usado |
|-------|------|-----------------|
| `ISistemaAmortizacao` + `SacCalculator` + `PriceCalculator` | `Domain/Calculo/` | A comparação chama os dois calculadores com a mesma entrada. Um novo sistema (ex.: SAM) é uma classe nova + valor no enum `TipoFinanciamento` |
| `ISimuladorService` | `Services/` | Escolhe o calculador por `TipoFinanciamento` (dicionário montado com todos os `ISistemaAmortizacao` registrados) |
| DTOs separados por Request e Response | `DTOs/Requests`, `DTOs/Responses` | Novos contratos entram como novos DTOs sem tocar nos atuais |
| Limites centralizados | `Configuration/LimitesSimulacao.cs` | Faixas de valor, taxa e prazo em um lugar; se virarem configuráveis, trocar as constantes por opções |
| Perfis e verificação de dono nos serviços | `UsuarioAutenticado`, `Politicas`, `Perfis` | Funcionalidades novas seguem o mesmo padrão (policy no controller + dono no serviço) |
| Envelope e exceções de domínio | `ApiResponseDto`, `Exceptions/`, middleware | Novos erros viram exceção de domínio e saem no envelope sem código extra |
| `AppDbContextFactory` | `Data/` | Migrations novas sem subir a API |

## Etapa 2: funcionalidades planejadas

### 1. Comparação SAC x Price

- **Onde entra:** novo método em `ISimuladorService` (por exemplo `Comparar(request)`) que chama `SacCalculator` e `PriceCalculator` e devolve os dois resultados mais um resumo (diferença de total pago, de juros e da primeira e da última parcela). Nenhum cálculo novo: o cálculo de cada sistema já existe.
- **API:** um endpoint novo de leitura em `SimulacaoController` (anônimo, sob o limite `simulacao`), com DTO próprio `ComparacaoRequestDto`/`ComparacaoResponseDto`.
- **Pré-requisito:** ajustar o campo `saldoDevedor` (ver backlog) antes de exibir gráficos de saldo.

### 2. Análise de perfil financeiro

Campos previstos: salário, tempo de serviço, tempo de registro (carteira) e renda livre.

- **Onde entra:** nova entidade de domínio (perfil financeiro do usuário) em `Domain/`, nova tabela e migration, serviço `IPerfilFinanceiroService` e DTOs próprios. **Dados pessoais e financeiros sensíveis:** exigem política de privacidade (LGPD), dono do dado (só o próprio usuário e, se necessário, Admin) e nenhum dado no log.
- **Regras de decisão** (comprometimento de renda, parcela máxima) ficam em classe de domínio pura e testável, no mesmo estilo dos calculadores. Os limites (por exemplo, parcela até 30% da renda) devem ser configuração, não constante.
- **Integração com a simulação:** a análise consome o resultado de `ISistemaAmortizacao` (primeira parcela no SAC, parcela fixa no Price) para dizer se cabe na renda.

## Backlog existente

| Item | Observação |
|------|------------|
| **Saldo devedor após o pagamento** | Hoje `Parcela.SaldoDevedor` é o saldo de abertura (antes de abater a amortização). Mudar para saldo após o pagamento (ou expor os dois) é uma mudança de contrato: afeta `InstallmentTable` e `SimulationResult` no front. Fazer junto da comparação |
| **Excluir simulação** | `DELETE /api/Simulacao/{id}` com a regra de dono já usada em `ObterDetalhesAsync` (dono ou Admin). Hoje só dá para apagar o usuário inteiro (cascata) |
| **Custos extras** | Seguro, tarifa e taxa de administração por parcela: novos campos opcionais na requisição e novas colunas na parcela; guardar no histórico para a simulação recalculada bater com a original |

## Débitos técnicos conhecidos

- Detalhe de simulação recalcula a cada leitura (o histórico não guarda as parcelas). Se os cálculos mudarem, simulações antigas mudam de valor. Considerar guardar um instantâneo ou versionar o cálculo.
- Troca e recuperação de senha, confirmação de e-mail e refresh token (ver `SEGURANCA.md`).
- Paginação nas listagens.
- Perfil lido do token (até 2 h de defasagem após mudança de perfil).
- Rate limit em memória por instância e dependência de `ForwardedHeaders` atrás de proxy.
