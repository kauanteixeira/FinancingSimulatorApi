import { formatCurrency } from "@/lib/utils";

export const compacto = (v: number) => new Intl.NumberFormat("pt-BR", { notation: "compact", maximumFractionDigits: 1 }).format(v);
export const eixoReais = (v: number) => `R$ ${compacto(v)}`;
export const tooltipReais = (v: unknown) => formatCurrency(Number(v));

export const estiloTooltip = {
  background: "hsl(var(--popover))",
  border: "1px solid hsl(var(--border))",
  borderRadius: 8,
  color: "hsl(var(--popover-foreground))",
};
export const tickEixo = { fill: "hsl(var(--muted-foreground))", fontSize: 12 };
export const corGrade = "hsl(var(--border))";

export const COR = {
  sac: "hsl(var(--chart-sac))",
  price: "hsl(var(--chart-price))",
  verde: "hsl(var(--chart-3))",
  cinza: "hsl(var(--chart-4))",
  ambar: "hsl(var(--chart-5))",
};
