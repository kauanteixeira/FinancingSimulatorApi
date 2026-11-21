import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2 } from "lucide-react";
import { Form } from "@/components/ui/form";
import { Button } from "@/components/ui/button";
import { CamposFinanciamento } from "@/components/CamposFinanciamento";
import { useReferenciasCustos } from "@/hooks/useApi";
import { criarSchemaFinanciamento, FINANCIAMENTO_VAZIO, type FinanciamentoValores } from "@/lib/simulacao";
import type { ReferenciasCustos } from "@/types/api";

interface Props {
  /** Mostra a escolha entre SAC e Price (na comparação os dois são calculados). */
  comSistema: boolean;
  onSubmit: (valores: FinanciamentoValores, referencias?: ReferenciasCustos) => void;
  isLoading: boolean;
  rotuloBotao: string;
  valoresIniciais?: Partial<FinanciamentoValores>;
}

export function FinanciamentoForm({ comSistema, onSubmit, isLoading, rotuloBotao, valoresIniciais }: Props) {
  const referencias = useReferenciasCustos();
  const form = useForm<FinanciamentoValores>({
    resolver: zodResolver(criarSchemaFinanciamento()),
    defaultValues: { ...FINANCIAMENTO_VAZIO, ...valoresIniciais },
  });

  return (
    <Form {...form}>
      <form onSubmit={form.handleSubmit((v) => onSubmit(v, referencias.data))} className="space-y-6" noValidate>
        <CamposFinanciamento form={form} comSistema={comSistema} />
        <Button type="submit" size="lg" className="w-full sm:w-auto" disabled={isLoading} data-testid="btn-simular">
          {isLoading && <Loader2 className="h-4 w-4 animate-spin" />}
          {isLoading ? "Calculando..." : rotuloBotao}
        </Button>
      </form>
    </Form>
  );
}
