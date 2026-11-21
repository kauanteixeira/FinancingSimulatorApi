// Tipos das respostas da API (contrato em documentacao/CONTRATO_API.md). Um único lugar para o front inteiro.

export type Sistema = "SAC" | "PRICE";

export interface Parcela {
  numero: number;
  valor: number;
  juros: number;
  amortizacao: number;
  /** Saldo de abertura (antes de abater a amortização). */
  saldoDevedor: number;
  /** Saldo depois de pagar a parcela. */
  saldoAposPagamento: number;
  seguroMip: number | null;
  seguroDfi: number | null;
  taxaAdministracao: number | null;
  encargoTotal: number | null;
}

export interface CustosEfetivos {
  mipPercentualMensal: number;
  dfiPercentualMensal: number;
  taxaAdministracaoMensal: number;
  itbiPercentual: number;
  registroPercentual: number;
  avaliacao: number;
  referenciaDidatica: boolean;
}

export interface ResultadoCustos {
  totalSeguroMip: number;
  totalSeguroDfi: number;
  totalTaxaAdministracao: number;
  totalPagoFinanciamento: number;
  itbi: number;
  registroEscritura: number;
  avaliacao: number;
  custosIniciais: number;
  custoTotalOperacao: number;
  entradaRealNecessaria: number;
  cetMensal: number | null;
  cetAnual: number | null;
  referenciaDidatica: boolean;
  parametrosUsados: CustosEfetivos;
}

export interface SimulacaoResponse {
  totalPago: number;
  totalJuros: number;
  totalAmortizado: number;
  custos: ResultadoCustos | null;
  parcelas: Parcela[];
}

export interface CustosRequest {
  usarReferenciaDidatica: boolean;
  mipPercentualMensal?: number;
  dfiPercentualMensal?: number;
  taxaAdministracaoMensal?: number;
  itbiPercentual?: number;
  registroPercentual?: number;
  avaliacao?: number;
}

export interface SimulacaoRequest {
  valorImovel: number;
  valorEntrada: number;
  taxaJuros: number;
  prazoFinanciamento: number;
  tipoFinanciamento: Sistema;
  custos?: CustosRequest;
}

export type ComparacaoRequest = Omit<SimulacaoRequest, "tipoFinanciamento">;

export interface ResumoComparacao {
  totalPagoSac: number;
  totalPagoPrice: number;
  totalJurosSac: number;
  totalJurosPrice: number;
  /** Price menos SAC: positivo significa que o Price custa mais. */
  diferencaTotalPago: number;
  diferencaJuros: number;
  primeiraParcelaSac: number;
  primeiraParcelaPrice: number;
  ultimaParcelaSac: number;
  ultimaParcelaPrice: number;
  mesCruzamento: number | null;
  sistemaMenorCustoTotal: "SAC" | "Price" | "Empate";
  sistemaMenorParcelaInicial: "SAC" | "Price" | "Empate";
}

export interface ComparacaoResponse {
  sac: SimulacaoResponse;
  price: SimulacaoResponse;
  resumo: ResumoComparacao;
}

export interface ReferenciasCustos {
  mipPercentualMensal: number;
  dfiPercentualMensal: number;
  taxaAdministracaoMensal: number;
  itbiPercentual: number;
  registroPercentual: number;
  avaliacao: number;
  rotulo: string;
}

export interface ReversaRequest {
  parcelaMaxima: number;
  taxaJuros: number;
  prazoMeses: number;
  valorEntrada?: number;
}

export interface ResultadoReversa {
  valorFinanciavel: number;
  imovelMaximo: number;
  primeiraParcela: number;
  totalJuros: number;
  limitadoAoTeto: boolean;
}

export interface ReversaResponse {
  sac: ResultadoReversa;
  price: ResultadoReversa;
}

// ---- Perfil financeiro

export interface ObjetivoPerfil {
  valorImovel: number;
  valorEntrada: number;
  taxaJuros: number;
  prazoMeses: number;
}

export interface PerfilRequest {
  rendaBruta: number;
  rendaLiquida: number;
  rendaAdicional: number;
  despesasFixas: number;
  parcelasDividas: number;
  tempoServicoMeses: number;
  tempoRegistroMeses: number;
  reservaFinanceira: number;
  objetivo?: ObjetivoPerfil;
}

export interface PerfilSalvo extends PerfilRequest {
  dataAtualizacao: string;
}

export interface ComponenteScore {
  chave: "comprometimento" | "endividamento" | "estabilidade" | "reserva";
  nome: string;
  peso: number;
  pontos: number;
  descricao: string;
}

export interface Recomendacao {
  sistema: "SAC" | "Price" | "Nenhum";
  justificativa: string;
  primeiraParcelaSac: number;
  primeiraParcelaPrice: number;
  totalJurosSac: number;
  totalJurosPrice: number;
  cabeSac: boolean;
  cabePrice: boolean;
}

export interface PlanoAjuste {
  sistemaReferencia: string;
  entradaAdicionalNecessaria: number;
  prazoQueCabeMeses: number | null;
  valorMaximoImovelMesmaEntrada: number;
  reservaCobreEntradaAdicional: boolean;
  resumo: string;
}

export interface AnalisePerfil {
  rendaBrutaTotal: number;
  rendaLiquidaTotal: number;
  rendaLivre: number;
  limiteBanco: number;
  limiteSaudavel: number;
  parcelaMaximaRecomendada: number;
  score: number;
  semaforo: "verde" | "amarelo" | "vermelho";
  componentes: ComponenteScore[];
  pontosFortes: string[];
  pontosAtencao: string[];
  aviso: string;
  recomendacao: Recomendacao | null;
  planoAjuste: PlanoAjuste | null;
}

// ---- Histórico

export interface SimulacaoHistorico {
  id: number;
  valorImovel: number;
  valorEntrada: number;
  prazoMeses: number;
  taxaJuros: number;
  sistemaAmortizacao: string;
  dataCriacao: string;
}

export interface UsuarioLogado {
  userId: string;
  userName: string;
  userEmail: string;
  role: "Admin" | "Usuario";
}

// ---- Amortização extra

export interface AporteRequest {
  tipo: "Mensal" | "Unica";
  valor: number;
  mesInicial: number;
  efeito: "ReduzirPrazo" | "ReduzirParcela";
}

export interface AmortizacaoExtraRequest extends Omit<SimulacaoRequest, "custos"> {
  amortizacaoExtra: AporteRequest;
}

export interface ParcelaComAporte {
  numero: number;
  /** Parcela regular, sem o aporte. */
  valor: number;
  juros: number;
  amortizacao: number;
  amortizacaoExtra: number;
  saldoDevedor: number;
  /** Saldo no fim do mês, depois da parcela e do aporte. */
  saldoAposPagamento: number;
}

export interface CronogramaComAportes {
  parcelas: ParcelaComAporte[];
  totalPago: number;
  totalJuros: number;
  totalAportes: number;
  prazo: number;
  novaParcelaInicial: number | null;
}

export interface AmortizacaoExtraResponse {
  original: SimulacaoResponse;
  comAportes: CronogramaComAportes;
  jurosEconomizados: number;
  mesesEconomizados: number;
  novoPrazo: number;
  totalPagoOriginal: number;
  totalPagoComAportes: number;
  novaParcelaInicial: number | null;
}

// ---- Comparação de simulações salvas

export interface ItemComparacaoSalva {
  id: number;
  dataCriacao: string;
  sistema: string;
  valorImovel: number;
  valorEntrada: number;
  taxaJuros: number;
  prazoMeses: number;
  primeiraParcela: number;
  totalPago: number;
  totalJuros: number;
  cetAnual: number | null;
  menorTotalPago: boolean;
  menorPrimeiraParcela: boolean;
}

export interface ComparacaoSalvasResponse {
  simulacoes: ItemComparacaoSalva[];
}
