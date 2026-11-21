import { ReactNode } from "react";
import { cn } from "@/lib/utils";

export function PageHeader({ titulo, descricao, icone, acoes, className }: {
  titulo: string;
  descricao?: string;
  icone?: ReactNode;
  acoes?: ReactNode;
  className?: string;
}) {
  return (
    <div className={cn("flex flex-col sm:flex-row sm:items-end justify-between gap-4 pb-5 mb-8 border-b", className)}>
      <div className="flex items-start gap-3">
        {icone && <div className="mt-1 rounded-lg bg-accent p-2 text-primary no-print" aria-hidden="true">{icone}</div>}
        <div>
          <h1 className="text-2xl md:text-3xl font-bold text-navy dark:text-foreground">{titulo}</h1>
          {descricao && <p className="text-muted-foreground mt-1 max-w-2xl">{descricao}</p>}
        </div>
      </div>
      {acoes && <div className="flex flex-wrap items-center gap-2 no-print">{acoes}</div>}
    </div>
  );
}
