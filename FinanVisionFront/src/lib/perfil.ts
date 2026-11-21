import { z } from "zod";
import type { PerfilRequest, PerfilSalvo } from "@/types/api";

const MAX_DINHEIRO = 10_000_000;
const MAX_MESES = 600;
const obrigatorio = (mensagem: string) => ({ message: mensagem });

const dinheiro = (mensagem: string) =>
  z.number(obrigatorio(mensagem)).min(0, "O valor não pode ser negativo").max(MAX_DINHEIRO, "O valor máximo é R$ 10.000.000,00");
const dinheiroOpcional = z.number().min(0, "O valor não pode ser negativo").max(MAX_DINHEIRO, "O valor máximo é R$ 10.000.000,00").optional();
const meses = (mensagem: string) =>
  z.number(obrigatorio(mensagem)).int("Informe um número inteiro de meses").min(0, "O valor não pode ser negativo").max(MAX_MESES, "O máximo é 600 meses");

export const perfilSchema = z
  .object({
    rendaBruta: dinheiro("Informe a renda bruta"),
    rendaLiquida: dinheiro("Informe a renda líquida"),
    rendaAdicional: dinheiroOpcional,
    despesasFixas: dinheiro("Informe as despesas fixas (pode ser R$ 0,00)"),
    parcelasDividas: dinheiro("Informe as parcelas de dívidas (R$ 0,00 se não houver)"),
    tempoServicoMeses: meses("Informe o tempo no emprego atual, em meses"),
    tempoRegistroMeses: meses("Informe o tempo de carteira assinada, em meses"),
    reservaFinanceira: dinheiroOpcional,
    avaliarObjetivo: z.boolean(),
    objValorImovel: z.number().min(1, "Mínimo R$ 1,00").max(100_000_000, "Máximo R$ 100.000.000,00").optional(),
    objValorEntrada: z.number().min(0, "Não pode ser negativa").max(100_000_000, "Máximo R$ 100.000.000,00").optional(),
    objTaxaJuros: z.number().min(0.01, "A taxa mínima é 0,01% ao mês").max(15, "A taxa máxima é 15% ao mês").optional(),
    objPrazoMeses: z.number().int("Informe meses inteiros").min(1, "Mínimo 1 mês").max(420, "Máximo 420 meses").optional(),
  })
  .superRefine((v, ctx) => {
    if (v.rendaBruta + (v.rendaAdicional ?? 0) <= 0) ctx.addIssue({ code: "custom", path: ["rendaBruta"], message: "Informe uma renda maior que zero" });
    if (v.rendaLiquida + (v.rendaAdicional ?? 0) <= 0) ctx.addIssue({ code: "custom", path: ["rendaLiquida"], message: "Informe uma renda líquida maior que zero" });
    if (!v.avaliarObjetivo) return;
    const faltando = (campo: keyof typeof v, mensagem: string) => {
      if (v[campo] === undefined) ctx.addIssue({ code: "custom", path: [campo], message: mensagem });
    };
    faltando("objValorImovel", "Informe o valor do imóvel");
    faltando("objValorEntrada", "Informe a entrada (pode ser R$ 0,00)");
    faltando("objTaxaJuros", "Informe a taxa mensal");
    faltando("objPrazoMeses", "Informe o prazo em meses");
    if (v.objValorImovel !== undefined && v.objValorEntrada !== undefined && v.objValorEntrada >= v.objValorImovel)
      ctx.addIssue({ code: "custom", path: ["objValorEntrada"], message: "A entrada deve ser menor que o valor do imóvel" });
  });

export type PerfilValores = z.infer<typeof perfilSchema>;

export const PERFIL_VAZIO = { avaliarObjetivo: false } as unknown as PerfilValores;

export function montarPerfil(v: PerfilValores): PerfilRequest {
  return {
    rendaBruta: v.rendaBruta,
    rendaLiquida: v.rendaLiquida,
    rendaAdicional: v.rendaAdicional ?? 0,
    despesasFixas: v.despesasFixas,
    parcelasDividas: v.parcelasDividas,
    tempoServicoMeses: v.tempoServicoMeses,
    tempoRegistroMeses: v.tempoRegistroMeses,
    reservaFinanceira: v.reservaFinanceira ?? 0,
    objetivo: v.avaliarObjetivo && v.objValorImovel !== undefined
      ? { valorImovel: v.objValorImovel, valorEntrada: v.objValorEntrada ?? 0, taxaJuros: v.objTaxaJuros!, prazoMeses: v.objPrazoMeses! }
      : undefined,
  };
}

export function perfilParaFormulario(p: PerfilSalvo): PerfilValores {
  return {
    rendaBruta: p.rendaBruta,
    rendaLiquida: p.rendaLiquida,
    rendaAdicional: p.rendaAdicional,
    despesasFixas: p.despesasFixas,
    parcelasDividas: p.parcelasDividas,
    tempoServicoMeses: p.tempoServicoMeses,
    tempoRegistroMeses: p.tempoRegistroMeses,
    reservaFinanceira: p.reservaFinanceira,
    avaliarObjetivo: !!p.objetivo,
    objValorImovel: p.objetivo?.valorImovel,
    objValorEntrada: p.objetivo?.valorEntrada,
    objTaxaJuros: p.objetivo?.taxaJuros,
    objPrazoMeses: p.objetivo?.prazoMeses,
  };
}

export const PASSOS = [
  { titulo: "Renda", campos: ["rendaBruta", "rendaLiquida", "rendaAdicional"] },
  { titulo: "Despesas e dívidas", campos: ["despesasFixas", "parcelasDividas"] },
  { titulo: "Estabilidade e reserva", campos: ["tempoServicoMeses", "tempoRegistroMeses", "reservaFinanceira"] },
  { titulo: "Financiamento (opcional)", campos: ["objValorImovel", "objValorEntrada", "objTaxaJuros", "objPrazoMeses"] },
] as const satisfies readonly { titulo: string; campos: readonly (keyof PerfilValores)[] }[];
