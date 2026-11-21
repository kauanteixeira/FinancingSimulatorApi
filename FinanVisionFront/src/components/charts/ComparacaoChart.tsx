import { CartesianGrid, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { formatCurrency } from "@/lib/utils";
import type { Parcela } from "@/types/api";

const compacto = (v: number) => new Intl.NumberFormat("pt-BR", { notation: "compact", maximumFractionDigits: 1 }).format(v);

/** Parcela mês a mês, SAC contra Price. Cores vêm das variáveis CSS (claro e escuro) e há legenda textual. */
export function ComparacaoChart({ sac, price }: { sac: Parcela[]; price: Parcela[] }) {
  const dados = sac.map((p, i) => ({ mes: p.numero, SAC: p.valor, Price: price[i]?.valor }));

  return (
    <figure className="space-y-2">
      <div className="h-72 w-full" role="img" aria-label="Gráfico de linhas com o valor da parcela mês a mês no SAC e no Price">
        <ResponsiveContainer width="100%" height="100%">
          <LineChart data={dados} margin={{ top: 8, right: 16, bottom: 8, left: 8 }}>
            <CartesianGrid strokeDasharray="3 3" stroke="hsl(var(--border))" />
            <XAxis dataKey="mes" tick={{ fill: "hsl(var(--muted-foreground))", fontSize: 12 }} label={{ value: "Mês", position: "insideBottom", offset: -2, fill: "hsl(var(--muted-foreground))", fontSize: 12 }} />
            <YAxis tickFormatter={(v) => `R$ ${compacto(v)}`} width={72} tick={{ fill: "hsl(var(--muted-foreground))", fontSize: 12 }} />
            <Tooltip
              formatter={(v) => formatCurrency(Number(v))}
              labelFormatter={(m) => `Parcela ${m}`}
              contentStyle={{ background: "hsl(var(--popover))", border: "1px solid hsl(var(--border))", borderRadius: 8, color: "hsl(var(--popover-foreground))" }}
            />
            <Legend verticalAlign="top" height={32} />
            <Line type="monotone" dataKey="SAC" name="SAC (parcela decrescente)" stroke="hsl(var(--chart-sac))" strokeWidth={2.5} dot={false} isAnimationActive={false} />
            <Line type="monotone" dataKey="Price" name="Price (parcela fixa)" stroke="hsl(var(--chart-price))" strokeWidth={2.5} strokeDasharray="6 3" dot={false} isAnimationActive={false} />
          </LineChart>
        </ResponsiveContainer>
      </div>
      <figcaption className="text-xs text-muted-foreground">O SAC é a linha contínua azul; o Price, a linha tracejada laranja.</figcaption>
    </figure>
  );
}
