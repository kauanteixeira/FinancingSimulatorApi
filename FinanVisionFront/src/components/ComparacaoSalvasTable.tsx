import { Check } from "lucide-react";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { cn, formatCurrency, formatDate, formatNumber, formatPercent } from "@/lib/utils";
import type { ItemComparacaoSalva } from "@/types/api";

function Melhor({ ativo, children }: { ativo: boolean; children: React.ReactNode }) {
  return (
    <span className={cn("inline-flex items-center gap-2", ativo && "font-bold text-primary")}>
      {children}
      {ativo && <Badge className="gap-1 px-1.5 py-0 text-[10px]"><Check className="h-3 w-3" aria-hidden="true" />Menor</Badge>}
    </span>
  );
}

/** Simulações lado a lado (uma coluna por simulação), com destaque textual e visual do melhor valor de cada linha. */
export function ComparacaoSalvasTable({ itens }: { itens: ItemComparacaoSalva[] }) {
  const linhas: { rotulo: string; celula: (i: ItemComparacaoSalva) => React.ReactNode }[] = [
    { rotulo: "Sistema", celula: (i) => (i.sistema === "SAC" ? "SAC" : "Price") },
    { rotulo: "Valor do imóvel", celula: (i) => <span className="num">{formatCurrency(i.valorImovel)}</span> },
    { rotulo: "Entrada", celula: (i) => <span className="num">{formatCurrency(i.valorEntrada)}</span> },
    { rotulo: "Taxa de juros", celula: (i) => <span className="num">{formatPercent(i.taxaJuros)} a.m.</span> },
    { rotulo: "Prazo", celula: (i) => <span className="num">{i.prazoMeses} meses</span> },
    { rotulo: "Primeira parcela", celula: (i) => <Melhor ativo={i.menorPrimeiraParcela}><span className="num">{formatCurrency(i.primeiraParcela)}</span></Melhor> },
    { rotulo: "Total pago", celula: (i) => <Melhor ativo={i.menorTotalPago}><span className="num">{formatCurrency(i.totalPago)}</span></Melhor> },
    { rotulo: "Total de juros", celula: (i) => <span className="num">{formatCurrency(i.totalJuros)}</span> },
    { rotulo: "CET ao ano", celula: (i) => (i.cetAnual === null ? <span className="text-muted-foreground">Sem custos</span> : <span className="num">{formatNumber(i.cetAnual, 2)}%</span>) },
    { rotulo: "Simulada em", celula: (i) => <span className="text-muted-foreground">{formatDate(i.dataCriacao)}</span> },
  ];

  return (
    <div className="rounded-lg border bg-card overflow-x-auto" data-testid="tabela-comparacao-salvas">
      <Table>
        <TableHeader className="bg-muted/50">
          <TableRow>
            <TableHead className="w-44">Comparação</TableHead>
            {itens.map((i, n) => <TableHead key={i.id} className="min-w-44">Simulação {n + 1}</TableHead>)}
          </TableRow>
        </TableHeader>
        <TableBody>
          {linhas.map((l) => (
            <TableRow key={l.rotulo}>
              <TableCell className="font-medium text-muted-foreground">{l.rotulo}</TableCell>
              {itens.map((i) => <TableCell key={i.id}>{l.celula(i)}</TableCell>)}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  );
}
