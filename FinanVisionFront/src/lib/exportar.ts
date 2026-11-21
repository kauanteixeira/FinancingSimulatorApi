import type { ItemComparacaoSalva, Parcela, ParcelaComAporte } from "@/types/api";

// Exportação em CSV gerada no cliente, sem biblioteca: separador ";", decimais com vírgula, BOM UTF-8 e quebra de linha CRLF
// (o Excel em português do Brasil abre direto, com acentos e números corretos).

const SEPARADOR = ";";

/** Valor monetário ou numérico com 2 casas e vírgula decimal. */
export const decimal = (v: number | null | undefined, casas = 2) =>
  v === null || v === undefined ? "" : v.toFixed(casas).replace(".", ",");

/**
 * Texto livre: neutraliza fórmulas (valor que começa com = + - @ vira texto), para a planilha não executar nada.
 * Os dados exportados vêm do servidor, mas o cuidado custa pouco.
 */
export const texto = (v: string) => (/^[=+\-@\t\r]/.test(v) ? `'${v}` : v);

function escapar(celula: string): string {
  return /[;"\r\n]/.test(celula) ? `"${celula.replace(/"/g, '""')}"` : celula;
}

export function gerarCsv(linhas: string[][]): string {
  return "﻿" + linhas.map((l) => l.map(escapar).join(SEPARADOR)).join("\r\n") + "\r\n";
}

export function baixarCsv(nomeArquivo: string, linhas: string[][]) {
  const blob = new Blob([gerarCsv(linhas)], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = nomeArquivo;
  document.body.appendChild(a);
  a.click();
  a.remove();
  URL.revokeObjectURL(url);
}

export function linhasCronograma(parcelas: Parcela[]): string[][] {
  const custos = parcelas.some((p) => p.encargoTotal !== null);
  const cabecalho = ["Número", "Parcela", "Juros", "Amortização", "Saldo de abertura", "Saldo após pagar"];
  if (custos) cabecalho.push("Seguro MIP", "Seguro DFI", "Taxa de administração", "Parcela real");
  return [
    cabecalho,
    ...parcelas.map((p) => {
      const base = [String(p.numero), decimal(p.valor), decimal(p.juros), decimal(p.amortizacao), decimal(p.saldoDevedor), decimal(p.saldoAposPagamento)];
      return custos ? [...base, decimal(p.seguroMip), decimal(p.seguroDfi), decimal(p.taxaAdministracao), decimal(p.encargoTotal)] : base;
    }),
  ];
}

export function linhasCronogramaComAportes(parcelas: ParcelaComAporte[]): string[][] {
  return [
    ["Número", "Parcela", "Juros", "Amortização", "Aporte", "Saldo de abertura", "Saldo no fim do mês"],
    ...parcelas.map((p) => [String(p.numero), decimal(p.valor), decimal(p.juros), decimal(p.amortizacao), decimal(p.amortizacaoExtra), decimal(p.saldoDevedor), decimal(p.saldoAposPagamento)]),
  ];
}

/** SAC e Price lado a lado, mês a mês. */
export function linhasComparacao(sac: Parcela[], price: Parcela[]): string[][] {
  return [
    ["Mês", "Parcela SAC", "Juros SAC", "Amortização SAC", "Saldo após pagar SAC", "Parcela Price", "Juros Price", "Amortização Price", "Saldo após pagar Price"],
    ...sac.map((s, i) => {
      const p = price[i];
      return [String(s.numero), decimal(s.valor), decimal(s.juros), decimal(s.amortizacao), decimal(s.saldoAposPagamento),
        decimal(p?.valor), decimal(p?.juros), decimal(p?.amortizacao), decimal(p?.saldoAposPagamento)];
    }),
  ];
}

export function linhasComparacaoSalvas(itens: ItemComparacaoSalva[]): string[][] {
  return [
    ["Simulação", "Sistema", "Valor do imóvel", "Entrada", "Taxa a.m. (%)", "Prazo (meses)", "Primeira parcela", "Total pago", "Total de juros", "CET anual (%)", "Menor total pago", "Menor primeira parcela"],
    ...itens.map((i, n) => [String(n + 1), texto(i.sistema), decimal(i.valorImovel), decimal(i.valorEntrada), decimal(i.taxaJuros, 4), String(i.prazoMeses),
      decimal(i.primeiraParcela), decimal(i.totalPago), decimal(i.totalJuros), decimal(i.cetAnual), i.menorTotalPago ? "Sim" : "Não", i.menorPrimeiraParcela ? "Sim" : "Não"]),
  ];
}

export function nomeArquivo(base: string): string {
  return `finanvision-${base}-${new Date().toISOString().slice(0, 10)}.csv`;
}
