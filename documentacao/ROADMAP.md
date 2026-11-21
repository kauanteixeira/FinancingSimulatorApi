# Roadmap

O que foi entregue na etapa 2, o que ficou decidido não fazer e o que pode vir depois. Os pontos de extensão abaixo foram preparados na etapa 1 e usados na etapa 2.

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

## Entregue na etapa 2

| Item | Onde está |
|---|---|
| Comparação SAC x Price | `POST /api/Simulacao/comparar`, `ComparadorSistemas`, tela Comparar |
| Análise de perfil (salário, tempo de serviço, tempo de registro, renda livre) | `/api/Perfil/*`, `AvaliadorPerfil`, tela Capacidade de pagamento |
| Saldo devedor após o pagamento | campo `saldoAposPagamento` em cada parcela (aditivo; `saldoDevedor` continua sendo o saldo de abertura) |
| Excluir simulação | `DELETE /api/Simulacao/{id}` (dono ou Admin) |
| Custos extras | objeto `custos`, `CalculadoraCustos`, CET, referências didáticas configuráveis |
| Quanto posso comprar | `POST /api/Simulacao/reversa`, `SimuladorReverso` |
| Amortização extra | `POST /api/Simulacao/amortizacao-extra`, `CalculadoraAmortizacaoExtra` |
| Limite de 5 simulações, comparar salvas | `LimitesSimulacao`, `POST /api/Simulacao/comparar-salvas` |
| Gráficos e exportação (CSV e PDF) | `components/charts`, `lib/exportar.ts`, folha `@media print` |
| Reprodução fiel do detalhe | `ParametrosJson` e `VersaoCalculo` em `Simulacoes` |

## Decidido não fazer

- **Cota de financiamento (80% no SAC e 70% no Price)** e **prazo por idade**: nem como bloqueio nem como aviso, por complexidade, exigência de dados e desconfiança do usuário. Por isso o sistema não pede idade em lugar nenhum.
- **Painel de administração**: os endpoints de Admin que já existiam permanecem como estão; não há tela.

## Próximos passos sugeridos

1. Custos reais: trocar as referências didáticas por tabelas de um banco ou simulação bancária real.
2. Cota e idade como avisos opcionais, se o dono mudar de ideia (a estratégia de cálculo já comporta).
3. Recuperação de senha, confirmação de e-mail e tokens com renovação.
4. Paginação nas listagens e filtros no histórico.
5. Testes visuais automatizados do front (hoje a verificação é por tipos, build, scripts e smoke da API).
6. Guardar o cronograma (ou versionar o cálculo) se as fórmulas mudarem.

## Débitos técnicos conhecidos

- O detalhe recalcula a cada leitura a partir dos parâmetros guardados (`ParametrosJson`). Se as fórmulas mudarem, a `VersaoCalculo` precisa subir e o cálculo antigo ser mantido por versão.
- Troca e recuperação de senha, confirmação de e-mail e refresh token (ver `SEGURANCA.md`).
- Paginação nas listagens (usuários e todas as simulações, para Admin).
- Perfil lido do token (até 2 h de defasagem após mudança de perfil).
- Rate limit em memória por instância e dependência de `ForwardedHeaders` atrás de proxy.
