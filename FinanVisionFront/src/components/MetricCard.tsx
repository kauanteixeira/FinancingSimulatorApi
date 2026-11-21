import { ReactNode } from "react";
import { Card, CardContent } from "@/components/ui/card";
import { cn } from "@/lib/utils";

/** Valor-chave grande e legível, com rótulo e dica opcional. Números com algarismos tabulares. */
export function MetricCard({ rotulo, valor, dica, tom = "padrao", destaque, className, testid }: {
  rotulo: string;
  valor: ReactNode;
  dica?: ReactNode;
  tom?: "padrao" | "primario" | "sucesso" | "atencao" | "erro";
  destaque?: ReactNode;
  className?: string;
  testid?: string;
}) {
  const cores = {
    padrao: "text-foreground",
    primario: "text-primary",
    sucesso: "text-success dark:text-green-400",
    atencao: "text-warning dark:text-amber-400",
    erro: "text-destructive dark:text-red-400",
  };
  return (
    <Card className={cn("print-break-avoid", className)}>
      <CardContent className="p-5 space-y-1.5">
        <div className="flex items-start justify-between gap-2">
          <p className="text-sm font-medium text-muted-foreground">{rotulo}</p>
          {destaque}
        </div>
        <p className={cn("text-2xl font-bold num leading-tight", cores[tom])} data-testid={testid}>{valor}</p>
        {dica && <p className="text-xs text-muted-foreground">{dica}</p>}
      </CardContent>
    </Card>
  );
}
