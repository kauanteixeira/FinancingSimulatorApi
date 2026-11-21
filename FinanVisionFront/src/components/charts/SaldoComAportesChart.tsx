import { CartesianGrid, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { COR, corGrade, estiloTooltip, eixoReais, tickEixo, tooltipReais } from "@/components/charts/comum";
import type { CronogramaComAportes, Parcela } from "@/types/api";

/** Saldo devedor no fim de cada mês: original contra com aportes. */
export function SaldoComAportesChart({ original, comAportes }: { original: Parcela[]; comAportes: CronogramaComAportes }) {
  const dados = [
    { mes: 0, Original: original[0].saldoDevedor, "Com aportes": comAportes.parcelas[0].saldoDevedor },
    ...original.map((p, i) => ({
      mes: p.numero,
      Original: p.saldoAposPagamento,
      "Com aportes": comAportes.parcelas[i]?.saldoAposPagamento ?? 0,
    })),
  ];

  return (
    <figure className="space-y-2">
      <div className="h-72 w-full" role="img" aria-label="Gráfico do saldo devedor mês a mês, sem aportes e com aportes">
        <ResponsiveContainer width="100%" height="100%">
          <LineChart data={dados} margin={{ top: 8, right: 16, bottom: 8, left: 8 }}>
            <CartesianGrid strokeDasharray="3 3" stroke={corGrade} />
            <XAxis dataKey="mes" tick={tickEixo} label={{ value: "Mês", position: "insideBottom", offset: -2, fill: "hsl(var(--muted-foreground))", fontSize: 12 }} />
            <YAxis tickFormatter={eixoReais} width={76} tick={tickEixo} />
            <Tooltip formatter={tooltipReais} labelFormatter={(m) => (m === 0 ? "Início" : `Fim do mês ${m}`)} contentStyle={estiloTooltip} />
            <Legend verticalAlign="top" height={32} />
            <Line type="monotone" dataKey="Original" name="Saldo original" stroke={COR.price} strokeWidth={2.5} strokeDasharray="6 3" dot={false} isAnimationActive={false} />
            <Line type="monotone" dataKey="Com aportes" name="Saldo com aportes" stroke={COR.sac} strokeWidth={2.5} dot={false} isAnimationActive={false} />
          </LineChart>
        </ResponsiveContainer>
      </div>
      <figcaption className="text-xs text-muted-foreground">Saldo original: linha tracejada laranja. Saldo com aportes: linha contínua azul. Quanto mais cedo a linha azul chega a zero, menos você paga de juros.</figcaption>
    </figure>
  );
}
