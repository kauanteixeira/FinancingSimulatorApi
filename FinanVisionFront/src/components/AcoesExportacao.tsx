import { Download, Printer } from "lucide-react";
import { Button } from "@/components/ui/button";

export function AcoesExportacao({ onCsv, onImprimir, desabilitado }: { onCsv?: () => void; onImprimir: () => void; desabilitado?: boolean }) {
  return (
    <div className="flex flex-wrap gap-2 no-print">
      {onCsv && (
        <Button variant="outline" size="sm" onClick={onCsv} disabled={desabilitado} data-testid="btn-exportar-csv">
          <Download className="h-4 w-4" /> Exportar CSV
        </Button>
      )}
      <Button variant="outline" size="sm" onClick={onImprimir} disabled={desabilitado} data-testid="btn-imprimir">
        <Printer className="h-4 w-4" /> Imprimir ou salvar PDF
      </Button>
    </div>
  );
}
