import { useState } from "react";
import { ChevronLeft, ChevronRight } from "lucide-react";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Button } from "@/components/ui/button";
import { formatCurrency } from "@/lib/utils";
import type { ParcelaComAporte } from "@/types/api";

const POR_PAGINA = 12;

export function ParcelasAporteTable({ parcelas }: { parcelas: ParcelaComAporte[] }) {
  const [pagina, setPagina] = useState(0);
  const total = Math.max(1, Math.ceil(parcelas.length / POR_PAGINA));
  const visiveis = parcelas.slice(pagina * POR_PAGINA, (pagina + 1) * POR_PAGINA);

  return (
    <div className="space-y-3">
      <div className="rounded-lg border bg-card overflow-x-auto">
        <Table>
          <TableHeader className="bg-muted/50">
            <TableRow>
              <TableHead className="w-16 text-center">Nº</TableHead>
              <TableHead className="text-right">Parcela</TableHead>
              <TableHead className="text-right">Juros</TableHead>
              <TableHead className="text-right">Amortização</TableHead>
              <TableHead className="text-right">Aporte</TableHead>
              <TableHead className="text-right">Saldo de abertura</TableHead>
              <TableHead className="text-right">Saldo no fim do mês</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {visiveis.map((p) => (
              <TableRow key={p.numero}>
                <TableCell className="text-center font-medium text-muted-foreground num">{p.numero}</TableCell>
                <TableCell className="text-right font-medium num">{formatCurrency(p.valor)}</TableCell>
                <TableCell className="text-right text-muted-foreground num">{formatCurrency(p.juros)}</TableCell>
                <TableCell className="text-right text-muted-foreground num">{formatCurrency(p.amortizacao)}</TableCell>
                <TableCell className="text-right font-semibold text-primary num">{p.amortizacaoExtra > 0 ? formatCurrency(p.amortizacaoExtra) : "-"}</TableCell>
                <TableCell className="text-right num">{formatCurrency(p.saldoDevedor)}</TableCell>
                <TableCell className="text-right num">{formatCurrency(p.saldoAposPagamento)}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </div>
      {total > 1 && (
        <div className="flex items-center justify-between no-print">
          <p className="text-sm text-muted-foreground" aria-live="polite">Parcelas {pagina * POR_PAGINA + 1} a {Math.min((pagina + 1) * POR_PAGINA, parcelas.length)} de {parcelas.length}</p>
          <div className="flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={() => setPagina((p) => Math.max(0, p - 1))} disabled={pagina === 0} aria-label="Página anterior"><ChevronLeft className="h-4 w-4" /> Anterior</Button>
            <span className="text-sm text-muted-foreground num">Página {pagina + 1} de {total}</span>
            <Button variant="outline" size="sm" onClick={() => setPagina((p) => Math.min(total - 1, p + 1))} disabled={pagina >= total - 1} aria-label="Próxima página">Próxima <ChevronRight className="h-4 w-4" /></Button>
          </div>
        </div>
      )}
    </div>
  );
}
