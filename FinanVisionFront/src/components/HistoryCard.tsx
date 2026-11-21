import { Link } from "wouter";
import { CalendarDays, Eye, Percent, Timer } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { formatCurrency, formatDate, formatPercent } from "@/lib/utils";
import type { SimulacaoHistorico } from "@/types/api";

export function HistoryCard({ item }: { item: SimulacaoHistorico }) {
  return (
    <Card className="hover:shadow-md transition-shadow">
      <CardHeader className="pb-3 flex flex-row items-start justify-between gap-2">
        <div className="space-y-1">
          <CardTitle className="text-lg num">{formatCurrency(item.valorImovel)}</CardTitle>
          <p className="text-sm text-muted-foreground num">Entrada: {formatCurrency(item.valorEntrada)}</p>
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
      <CardFooter className="pt-0">
        <Link href={`/simulacao/${item.id}`} className="w-full">
          <Button variant="outline" className="w-full" data-testid={`btn-ver-detalhes-${item.id}`}>
            <Eye className="h-4 w-4" /> Ver detalhes
          </Button>
        </Link>
      </CardFooter>
    </Card>
  );
}
