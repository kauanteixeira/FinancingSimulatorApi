import { z } from "zod";
import type { AmortizacaoExtraRequest, ComparacaoRequest, CustosRequest, ReferenciasCustos, Sistema, SimulacaoRequest } from "@/types/api";

// Limites iguais aos da API (documentacao/CONTRATO_API.md).
export const LIMITES = {
  valorImovel: { min: 1, max: 100_000_000 },
  taxaJuros: { min: 0.01, max: 15 },
  prazoMeses: { min: 1, max: 420 },
  percentualMensalCusto: 5,
  taxaAdministracao: 10_000,
  percentualInicial: 10,
  avaliacao: 100_000,
};

const obrigatorio = (mensagem: string) => ({ message: mensagem });

const percentualMensal = z.number().min(0, "Não pode ser negativo").max(LIMITES.percentualMensalCusto, `Máximo ${LIMITES.percentualMensalCusto}% ao mês`).optional();

const objetoFinanciamento = () =>
  z.object({
      valorImovel: z.number(obrigatorio("Informe o valor do imóvel"))
        .min(LIMITES.valorImovel.min, "O valor do imóvel deve ser de pelo menos R$ 1,00")
        .max(LIMITES.valorImovel.max, "O valor do imóvel pode ser de no máximo R$ 100.000.000,00"),
      valorEntrada: z.number(obrigatorio("Informe a entrada (pode ser R$ 0,00)"))
        .min(0, "A entrada não pode ser negativa")
        .max(LIMITES.valorImovel.max, "A entrada pode ser de no máximo R$ 100.000.000,00"),
      taxaJuros: z.number(obrigatorio("Informe a taxa de juros mensal"))
        .min(LIMITES.taxaJuros.min, "A taxa mínima é 0,01% ao mês")
        .max(LIMITES.taxaJuros.max, "A taxa máxima é 15% ao mês"),
      prazoFinanciamento: z.number(obrigatorio("Informe o prazo em meses"))
        .int("O prazo deve ser um número inteiro de meses")
        .min(LIMITES.prazoMeses.min, "O prazo mínimo é 1 mês")
        .max(LIMITES.prazoMeses.max, "O prazo máximo é 420 meses (35 anos)"),
      tipoFinanciamento: z.enum(["SAC", "PRICE"]),
      usarCustos: z.boolean(),
      mipPercentualMensal: percentualMensal,
      dfiPercentualMensal: percentualMensal,
      taxaAdministracaoMensal: z.number().min(0, "Não pode ser negativo").max(LIMITES.taxaAdministracao, "Máximo R$ 10.000,00 por mês").optional(),
      itbiPercentual: z.number().min(0, "Não pode ser negativo").max(LIMITES.percentualInicial, `Máximo ${LIMITES.percentualInicial}%`).optional(),
      registroPercentual: z.number().min(0, "Não pode ser negativo").max(LIMITES.percentualInicial, `Máximo ${LIMITES.percentualInicial}%`).optional(),
      avaliacao: z.number().min(0, "Não pode ser negativo").max(LIMITES.avaliacao, "Máximo R$ 100.000,00").optional(),
    });

export function criarSchemaFinanciamento() {
  return objetoFinanciamento()
    .refine((d) => d.valorEntrada < d.valorImovel, {
      message: "A entrada deve ser menor que o valor do imóvel",
      path: ["valorEntrada"],
    });
}

export const LIMITE_SIMULACOES_SALVAS = 5; // o mesmo da API (LimitesSimulacao:MaximoSimulacoesSalvasPorUsuario)

export function criarSchemaAmortizacaoExtra() {
  return objetoFinanciamento()
    .extend({
      aporteTipo: z.enum(["Mensal", "Unica"]),
      aporteEfeito: z.enum(["ReduzirPrazo", "ReduzirParcela"]),
      aporteValor: z.number({ message: "Informe o valor do aporte" }).min(0.01, "O aporte deve ser de pelo menos R$ 0,01").max(100_000_000, "O aporte máximo é R$ 100.000.000,00"),
      aporteMes: z.number({ message: "Informe o mês do aporte" }).int("Informe um número inteiro de meses").min(1, "O mês deve ser de 1 em diante").max(420, "O mês máximo é 420"),
    })
    .superRefine((d, ctx) => {
      if (d.valorEntrada >= d.valorImovel) ctx.addIssue({ code: "custom", path: ["valorEntrada"], message: "A entrada deve ser menor que o valor do imóvel" });
      if (d.aporteValor !== undefined && d.aporteValor > d.valorImovel) ctx.addIssue({ code: "custom", path: ["aporteValor"], message: "O aporte não pode passar do valor do imóvel" });
      if (d.aporteMes !== undefined && d.prazoFinanciamento !== undefined && d.aporteMes > d.prazoFinanciamento)
        ctx.addIssue({ code: "custom", path: ["aporteMes"], message: "O mês do aporte deve estar dentro do prazo do financiamento" });
    });
}

export type AmortizacaoExtraValores = z.infer<ReturnType<typeof criarSchemaAmortizacaoExtra>>;

export type FinanciamentoValores = z.infer<ReturnType<typeof criarSchemaFinanciamento>>;

/** Valores iniciais do formulário. Campos numéricos ficam vazios (undefined) até o usuário preencher. */
export const FINANCIAMENTO_VAZIO = {
  tipoFinanciamento: "SAC",
  usarCustos: false,
} as unknown as FinanciamentoValores;

function custosDoFormulario(v: FinanciamentoValores, ref: ReferenciasCustos | undefined): CustosRequest | undefined {
  if (!v.usarCustos) return undefined;

  const campos = {
    mipPercentualMensal: v.mipPercentualMensal,
    dfiPercentualMensal: v.dfiPercentualMensal,
    taxaAdministracaoMensal: v.taxaAdministracaoMensal,
    itbiPercentual: v.itbiPercentual,
    registroPercentual: v.registroPercentual,
    avaliacao: v.avaliacao,
  };

  // Todos iguais à referência didática: manda só a bandeira, assim a API marca o resultado como "referência didática".
  const iguaisAoPadrao = !!ref && (Object.keys(campos) as (keyof typeof campos)[]).every((k) => campos[k] === ref[k]);
  if (iguaisAoPadrao) return { usarReferenciaDidatica: true };

  return { usarReferenciaDidatica: false, ...campos };
}

export function montarSimulacao(v: FinanciamentoValores, ref?: ReferenciasCustos): SimulacaoRequest {
  return {
    valorImovel: v.valorImovel,
    valorEntrada: v.valorEntrada,
    taxaJuros: v.taxaJuros,
    prazoFinanciamento: v.prazoFinanciamento,
    tipoFinanciamento: v.tipoFinanciamento as Sistema,
    custos: custosDoFormulario(v, ref),
  };
}

export function montarComparacao(v: FinanciamentoValores, ref?: ReferenciasCustos): ComparacaoRequest {
  const { tipoFinanciamento: _ignorado, ...resto } = montarSimulacao(v, ref);
  return resto;
}

export function montarAmortizacaoExtra(v: AmortizacaoExtraValores): AmortizacaoExtraRequest {
  return {
    valorImovel: v.valorImovel,
    valorEntrada: v.valorEntrada,
    taxaJuros: v.taxaJuros,
    prazoFinanciamento: v.prazoFinanciamento,
    tipoFinanciamento: v.tipoFinanciamento as Sistema,
    amortizacaoExtra: { tipo: v.aporteTipo, valor: v.aporteValor, mesInicial: v.aporteMes, efeito: v.aporteEfeito },
  };
}
