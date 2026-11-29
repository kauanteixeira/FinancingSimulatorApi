import { Link } from "wouter";
import { CalendarDays, Eye, Percent, Timer, Trash2 } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Checkbox } from "@/components/ui/checkbox";
import { cn, formatCurrency, formatDate, formatPercent } from "@/lib/utils";
import type { SimulacaoHistorico } from "@/types/api";

interface Props {
  item: SimulacaoHistorico;
  selecionada?: boolean;
  /** Quando false, a seleção está bloqueada (já há 3 selecionadas). */
  podeSelecionar?: boolean;
  onSelecionar?: (selecionada: boolean) => void;
  onExcluir?: () => void;
}

export function HistoryCard({ item, selecionada = false, podeSelecionar = true, onSelecionar, onExcluir }: Props) {
  return (
    <Card className={cn("hover:shadow-md transition-shadow", selecionada && "border-primary ring-1 ring-primary")}>
      <CardHeader className="pb-3 flex flex-row items-start justify-between gap-2">
        <div className="flex items-start gap-3">
          {onSelecionar && (
            <Checkbox
              checked={selecionada}
              disabled={!selecionada && !podeSelecionar}
              onCheckedChange={(v) => onSelecionar(v === true)}
              aria-label={`Selecionar a simulação de ${formatCurrency(item.valorImovel)} para comparar`}
              className="mt-1"
              data-testid={`selecionar-${item.id}`}
            />
          )}
          <div className="space-y-1">
            <CardTitle className="text-lg num">{formatCurrency(item.valorImovel)}</CardTitle>
            <p className="text-sm text-muted-foreground num">Entrada: {formatCurrency(item.valorEntrada)}</p>
          </div>
        </div>
        <Badge variant={item.sistemaAmortizacao === "SAC" ? "default" : "secondary"}>{item.sistemaAmortizacao === "SAC" ? "SAC" : "Price"}</Badge>
      </CardHeader>
      <CardContent className="pb-4">
        <div className="grid grid-cols-2 gap-3 text-sm text-muted-foreground">
          <div className="flex items-center gap-2"><Percent className="h-4 w-4" aria-hidden="true" /><span className="num">{formatPercent(item.taxaJuros)} a.m.</span></div>
          <div className="flex items-center gap-2"><Timer className="h-4 w-4" aria-hidden="true" /><span className="num">{item.prazoMeses} meses</span></div>
          <div className="flex items-center gap-2 col-span-2"><CalendarDays className="h-4 w-4" aria-hidden="true" /><span>Simulado em {formatDate(item.dataCriacao)}</span></div>
        </div>
      </CardContent>
      <CardFooter className="pt-0 gap-2">
        <Link href={`/simulacao/${item.id}`} className="flex-1">
          <Button variant="outline" className="w-full" data-testid={`btn-ver-detalhes-${item.id}`}><Eye className="h-4 w-4" /> Ver detalhes</Button>
        </Link>
        {onExcluir && (
          <Button variant="outline" size="icon" onClick={onExcluir} aria-label={`Excluir a simulação de ${formatCurrency(item.valorImovel)}`} className="text-destructive hover:text-destructive" data-testid={`btn-excluir-${item.id}`}>
            <Trash2 className="h-4 w-4" />
          </Button>
        )}
      </CardFooter>
    </Card>
  );
}
