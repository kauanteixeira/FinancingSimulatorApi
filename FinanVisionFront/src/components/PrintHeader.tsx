import { BrandMark, BrandName } from "@/components/Brand";

/** Cabeçalho e rodapé que só aparecem na impressão: marca, data e o aviso de simulação educacional. */
export function PrintHeader() {
  const data = new Intl.DateTimeFormat("pt-BR", { dateStyle: "long" }).format(new Date());
  return (
    <div className="print-only mb-6 border-b pb-3">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-2 text-navy"><BrandMark className="h-8 w-8" /><BrandName /></div>
        <p className="text-sm">Gerado em {data}</p>
      </div>
      <p className="text-xs mt-2">Simulação educacional. Não constitui oferta de crédito.</p>
    </div>
  );
}
