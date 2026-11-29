import { clsx, type ClassValue } from "clsx"
import { twMerge } from "tailwind-merge"

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs))
}

export function formatCurrency(value: number): string {
  return new Intl.NumberFormat('pt-BR', {
    style: 'currency',
    currency: 'BRL'
  }).format(value);
}

export function formatPercent(value: number): string {
  return new Intl.NumberFormat('pt-BR', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
  }).format(value) + '%';
}

export function formatDate(dateString: string): string {
  return new Intl.DateTimeFormat('pt-BR', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  }).format(new Date(dateString));
}

/** Número com casas decimais fixas, no padrão brasileiro. */
export function formatNumber(value: number, digits = 2): string {
  return new Intl.NumberFormat('pt-BR', {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits
  }).format(value);
}

/** "360 meses (30 anos)" ou "18 meses (1 ano e 6 meses)". */
export function formatPrazo(meses: number): string {
  const anos = Math.floor(meses / 12);
  const resto = meses % 12;
  const partes: string[] = [];
  if (anos > 0) partes.push(`${anos} ${anos === 1 ? "ano" : "anos"}`);
  if (resto > 0) partes.push(`${resto} ${resto === 1 ? "mês" : "meses"}`);
  return `${meses} ${meses === 1 ? "mês" : "meses"}${anos > 0 ? ` (${partes.join(" e ")})` : ""}`;
}

/** Texto digitado em pt-BR ("1.234,56" ou "1,5") para número. Vazio ou inválido vira undefined. */
export function parseDecimalBR(texto: string): number | undefined {
  const limpo = texto.replace(/\./g, "").replace(",", ".").trim();
  if (limpo === "") return undefined;
  const n = Number(limpo);
  return Number.isFinite(n) ? n : undefined;
}
