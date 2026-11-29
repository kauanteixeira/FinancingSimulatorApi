import { Area, AreaChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { COR, corGrade, estiloTooltip, eixoReais, tickEixo, tooltipReais } from "@/components/charts/comum";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import type { Parcela } from "@/types/api";

function Moldura({ titulo, descricao, legenda, rotulo, children }: { titulo: string; descricao: string; legenda: string; rotulo: string; children: React.ReactElement }) {
  return (
    <Card className="print-break-avoid">
      <CardHeader className="pb-2">
        <CardTitle className="text-base text-navy dark:text-foreground">{titulo}</CardTitle>
        <CardDescription>{descricao}</CardDescription>
      </CardHeader>
      <CardContent>
        <figure className="space-y-2">
          <div className="h-64 w-full" role="img" aria-label={rotulo}>
            <ResponsiveContainer width="100%" height="100%">{children}</ResponsiveContainer>
          </div>
          <figcaption className="text-xs text-muted-foreground">{legenda}</figcaption>
        </figure>
      </CardContent>
    </Card>
  );
}

const eixoX = <XAxis dataKey="mes" tick={tickEixo} label={{ value: "Mês", position: "insideBottom", offset: -2, fill: "hsl(var(--muted-foreground))", fontSize: 12 }} />;
const eixoY = <YAxis tickFormatter={eixoReais} width={76} tick={tickEixo} />;
const grade = <CartesianGrid strokeDasharray="3 3" stroke={corGrade} />;
const dica = <Tooltip formatter={tooltipReais} labelFormatter={(m) => `Mês ${m}`} contentStyle={estiloTooltip} />;
const margem = { top: 8, right: 16, bottom: 8, left: 8 };

/** Os três gráficos do detalhe: saldo devedor, juros contra amortização e, se houver custos, a composição do encargo. */
export function GraficosSimulacao({ parcelas }: { parcelas: Parcela[] }) {
  const temCustos = parcelas.some((p) => p.encargoTotal !== null);
  const dados = parcelas.map((p) => ({
    mes: p.numero,
    Saldo: p.saldoAposPagamento,
    Juros: p.juros,
    Amortização: p.amortizacao,
    "Seguro MIP": p.seguroMip ?? 0,
    "Seguro DFI": p.seguroDfi ?? 0,
    "Taxa de administração": p.taxaAdministracao ?? 0,
  }));
  const saldoInicial = [{ mes: 0, Saldo: parcelas[0].saldoDevedor }, ...dados.map((d) => ({ mes: d.mes, Saldo: d.Saldo }))];

  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <Moldura
        titulo="Evolução do saldo devedor"
        descricao="Quanto ainda falta pagar no fim de cada mês."
        rotulo="Gráfico de área com o saldo devedor ao longo dos meses"
        legenda="O saldo cai devagar no começo (a maior parte da parcela é juros) e mais rápido no fim."
      >
        <AreaChart data={saldoInicial} margin={margem}>
          {grade}{eixoX}{eixoY}{dica}
          <Legend verticalAlign="top" height={28} />
          <Area type="monotone" dataKey="Saldo" name="Saldo devedor" stroke={COR.sac} fill={COR.sac} fillOpacity={0.18} strokeWidth={2.5} isAnimationActive={false} />
        </AreaChart>
      </Moldura>

      <Moldura
        titulo="Juros e amortização em cada parcela"
        descricao="Como cada parcela se divide entre juros e abatimento da dívida."
        rotulo="Gráfico de áreas empilhadas com juros e amortização de cada parcela"
        legenda="Juros em laranja e amortização em azul, empilhados: a soma é o valor da parcela."
      >
        <AreaChart data={dados} margin={margem}>
          {grade}{eixoX}{eixoY}{dica}
          <Legend verticalAlign="top" height={28} />
          <Area type="monotone" dataKey="Amortização" stackId="1" stroke={COR.sac} fill={COR.sac} fillOpacity={0.55} isAnimationActive={false} />
          <Area type="monotone" dataKey="Juros" stackId="1" stroke={COR.price} fill={COR.price} fillOpacity={0.55} isAnimationActive={false} />
        </AreaChart>
      </Moldura>

      {temCustos && (
        <div className="lg:col-span-2">
          <Moldura
            titulo="Composição do encargo mensal"
            descricao="Parcela real: amortização, juros, seguros e taxa de administração."
            rotulo="Gráfico de áreas empilhadas com a composição do encargo mensal"
            legenda="Cada faixa é uma parte do que sai da conta todo mês. Seguros e taxa não abatem a dívida."
          >
            <AreaChart data={dados} margin={margem}>
              {grade}{eixoX}{eixoY}{dica}
              <Legend verticalAlign="top" height={28} />
              <Area type="monotone" dataKey="Amortização" stackId="1" stroke={COR.sac} fill={COR.sac} fillOpacity={0.55} isAnimationActive={false} />
              <Area type="monotone" dataKey="Juros" stackId="1" stroke={COR.price} fill={COR.price} fillOpacity={0.55} isAnimationActive={false} />
              <Area type="monotone" dataKey="Seguro MIP" stackId="1" stroke={COR.verde} fill={COR.verde} fillOpacity={0.55} isAnimationActive={false} />
              <Area type="monotone" dataKey="Seguro DFI" stackId="1" stroke={COR.ambar} fill={COR.ambar} fillOpacity={0.55} isAnimationActive={false} />
              <Area type="monotone" dataKey="Taxa de administração" stackId="1" stroke={COR.cinza} fill={COR.cinza} fillOpacity={0.55} isAnimationActive={false} />
            </AreaChart>
          </Moldura>
        </div>
      )}
    </div>
  );
}
