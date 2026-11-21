import { CheckCircle2, AlertTriangle, Info } from "lucide-react";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Progress } from "@/components/ui/progress";
import { cn, formatCurrency, formatNumber, formatPrazo } from "@/lib/utils";
import type { AnalisePerfil } from "@/types/api";

const SEMAFORO = {
  verde: { rotulo: "Verde", frase: "Boa capacidade de pagamento", classe: "bg-success text-success-foreground" },
  amarelo: { rotulo: "Amarelo", frase: "Capacidade moderada: atenção aos pontos abaixo", classe: "bg-warning text-warning-foreground" },
  vermelho: { rotulo: "Vermelho", frase: "Capacidade limitada neste momento", classe: "bg-destructive text-destructive-foreground" },
} as const;

function Barra({ rotulo, valor, maximo, dica }: { rotulo: string; valor: number; maximo: number; dica: string }) {
  const pct = maximo > 0 ? Math.min(100, (valor / maximo) * 100) : 0;
  return (
    <div className="space-y-1.5">
      <div className="flex items-baseline justify-between gap-2">
        <span className="text-sm font-medium">{rotulo}</span>
        <span className="font-bold num">{formatCurrency(valor)}</span>
      </div>
      <Progress value={pct} aria-label={rotulo} />
      <p className="text-xs text-muted-foreground">{dica}</p>
    </div>
  );
}

export function ResultadoCapacidade({ analise }: { analise: AnalisePerfil }) {
  const s = SEMAFORO[analise.semaforo];
  const maxLimite = Math.max(analise.limiteBanco, analise.limiteSaudavel, analise.parcelaMaximaRecomendada);

  return (
    <div className="space-y-6 animate-in fade-in duration-300" aria-live="polite">
      <Card>
        <CardContent className="p-6 flex flex-col sm:flex-row sm:items-center gap-6">
          <div className={cn("rounded-2xl px-6 py-5 text-center shrink-0", s.classe)} data-testid="semaforo" data-semaforo={analise.semaforo}>
            <p className="text-xs uppercase tracking-wide opacity-90">Semáforo</p>
            <p className="text-3xl font-bold">{s.rotulo}</p>
          </div>
          <div>
            <p className="text-5xl font-bold num text-navy dark:text-foreground" data-testid="score">{analise.score}<span className="text-xl font-medium text-muted-foreground"> / 100</span></p>
            <p className="text-muted-foreground mt-1">{s.frase}</p>
          </div>
          <dl className="sm:ml-auto grid grid-cols-2 gap-x-6 gap-y-1 text-sm">
            <dt className="text-muted-foreground">Renda bruta total</dt><dd className="text-right font-medium num">{formatCurrency(analise.rendaBrutaTotal)}</dd>
            <dt className="text-muted-foreground">Renda líquida total</dt><dd className="text-right font-medium num">{formatCurrency(analise.rendaLiquidaTotal)}</dd>
            <dt className="text-muted-foreground">Renda livre</dt>
            <dd className={cn("text-right font-bold num", analise.rendaLivre < 0 && "text-destructive dark:text-red-400")}>{formatCurrency(analise.rendaLivre)}</dd>
          </dl>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle className="text-navy dark:text-foreground">Quanto de parcela cabe no seu orçamento</CardTitle>
          <CardDescription>A parcela recomendada é o menor entre o limite do banco e o limite saudável.</CardDescription>
        </CardHeader>
        <CardContent className="space-y-5">
          <Barra rotulo="Limite do banco" valor={analise.limiteBanco} maximo={maxLimite} dica="Até 30% da renda bruta familiar, descontadas as parcelas de dívidas que você já paga." />
          <Barra rotulo="Limite saudável" valor={analise.limiteSaudavel} maximo={maxLimite} dica="Até 50% da sua renda livre, para sobrar folga no mês." />
          <div className="rounded-lg bg-accent p-4">
            <Barra rotulo="Parcela máxima recomendada" valor={analise.parcelaMaximaRecomendada} maximo={maxLimite} dica="É o valor que serve de referência para o financiamento." />
          </div>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle className="text-navy dark:text-foreground">Por que esta nota</CardTitle>
          <CardDescription>O score soma quatro componentes, cada um com um peso.</CardDescription>
        </CardHeader>
        <CardContent className="space-y-4">
          {analise.componentes.map((c) => (
            <div key={c.chave} className="space-y-1.5" data-testid={`componente-${c.chave}`}>
              <div className="flex items-baseline justify-between gap-2">
                <span className="font-medium">{c.nome}</span>
                <span className="text-sm num"><span className="font-bold">{formatNumber(c.pontos, 1)}</span> de {formatNumber(c.peso, 0)} pontos</span>
              </div>
              <Progress value={c.peso > 0 ? (c.pontos / c.peso) * 100 : 0} aria-label={`${c.nome}: ${formatNumber(c.pontos, 1)} de ${formatNumber(c.peso, 0)} pontos`} />
              <p className="text-sm text-muted-foreground">{c.descricao}</p>
            </div>
          ))}
        </CardContent>
      </Card>

      <div className="grid gap-4 md:grid-cols-2">
        <Card>
          <CardHeader className="pb-3"><CardTitle className="text-base flex items-center gap-2"><CheckCircle2 className="h-5 w-5 text-success dark:text-green-400" aria-hidden="true" />Pontos fortes</CardTitle></CardHeader>
          <CardContent>
            {analise.pontosFortes.length === 0 ? <p className="text-sm text-muted-foreground">Nenhum ponto forte identificado com os dados informados.</p> : (
              <ul className="space-y-2 text-sm list-disc pl-5">{analise.pontosFortes.map((p) => <li key={p}>{p}</li>)}</ul>
            )}
          </CardContent>
        </Card>
        <Card>
          <CardHeader className="pb-3"><CardTitle className="text-base flex items-center gap-2"><AlertTriangle className="h-5 w-5 text-warning dark:text-amber-400" aria-hidden="true" />Pontos de atenção</CardTitle></CardHeader>
          <CardContent>
            {analise.pontosAtencao.length === 0 ? <p className="text-sm text-muted-foreground">Nenhum ponto de atenção.</p> : (
              <ul className="space-y-2 text-sm list-disc pl-5">{analise.pontosAtencao.map((p) => <li key={p}>{p}</li>)}</ul>
            )}
          </CardContent>
        </Card>
      </div>

      {analise.recomendacao && (
        <Card data-testid="recomendacao">
          <CardHeader>
            <CardTitle className="text-navy dark:text-foreground">
              {analise.recomendacao.sistema === "Nenhum" ? "O financiamento desejado não cabe" : `Recomendação: ${analise.recomendacao.sistema}`}
            </CardTitle>
            <CardDescription>{analise.recomendacao.justificativa}</CardDescription>
          </CardHeader>
          <CardContent className="grid gap-4 sm:grid-cols-2 text-sm">
            <div className="rounded-lg border p-4"><p className="text-muted-foreground">Primeira parcela no SAC</p><p className="text-lg font-bold num">{formatCurrency(analise.recomendacao.primeiraParcelaSac)}</p><p className="text-xs text-muted-foreground">{analise.recomendacao.cabeSac ? "Cabe no orçamento" : "Passa do orçamento"}</p></div>
            <div className="rounded-lg border p-4"><p className="text-muted-foreground">Primeira parcela no Price</p><p className="text-lg font-bold num">{formatCurrency(analise.recomendacao.primeiraParcelaPrice)}</p><p className="text-xs text-muted-foreground">{analise.recomendacao.cabePrice ? "Cabe no orçamento" : "Passa do orçamento"}</p></div>
          </CardContent>
        </Card>
      )}

      {analise.planoAjuste && (
        <Card data-testid="plano-ajuste">
          <CardHeader>
            <CardTitle className="text-navy dark:text-foreground">Como fazer caber (plano de ajuste)</CardTitle>
            <CardDescription>Calculado para o Price, que tem a menor parcela inicial. Qualquer um dos caminhos abaixo já resolve.</CardDescription>
          </CardHeader>
          <CardContent className="grid gap-4 sm:grid-cols-3 text-sm">
            <div className="rounded-lg border p-4"><p className="text-muted-foreground">Entrada adicional</p><p className="text-lg font-bold num">{formatCurrency(analise.planoAjuste.entradaAdicionalNecessaria)}</p><p className="text-xs text-muted-foreground">{analise.planoAjuste.reservaCobreEntradaAdicional ? "Sua reserva informada cobre este valor" : "Sua reserva informada não cobre este valor"}</p></div>
            <div className="rounded-lg border p-4"><p className="text-muted-foreground">Prazo que faria caber</p><p className="text-lg font-bold num">{analise.planoAjuste.prazoQueCabeMeses === null ? "Nenhum" : formatPrazo(analise.planoAjuste.prazoQueCabeMeses)}</p><p className="text-xs text-muted-foreground">{analise.planoAjuste.prazoQueCabeMeses === null ? "Nem 420 meses bastam" : "Com a mesma entrada e o mesmo imóvel"}</p></div>
            <div className="rounded-lg border p-4"><p className="text-muted-foreground">Imóvel de até</p><p className="text-lg font-bold num">{formatCurrency(analise.planoAjuste.valorMaximoImovelMesmaEntrada)}</p><p className="text-xs text-muted-foreground">Com a mesma entrada e o mesmo prazo</p></div>
          </CardContent>
        </Card>
      )}

      <p className="flex items-start gap-2 text-sm text-muted-foreground" data-testid="aviso-analise">
        <Info className="h-4 w-4 mt-0.5 shrink-0" aria-hidden="true" />
        {analise.aviso}
      </p>
    </div>
  );
}
