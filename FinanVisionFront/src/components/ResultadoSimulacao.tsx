import { Info } from "lucide-react";
import { MetricCard } from "@/components/MetricCard";
import { ParcelasTable } from "@/components/ParcelasTable";
import { formatCurrency, formatNumber } from "@/lib/utils";
import type { SimulacaoResponse } from "@/types/api";

/** Cartões de resumo e cronograma de uma simulação. Com custos, mostra parcela real, CET e custo total da operação. */
export function ResultadoSimulacao({ resultado, semPaginacao = false }: { resultado: SimulacaoResponse; semPaginacao?: boolean }) {
  const { parcelas, custos } = resultado;
  const primeira = parcelas[0];
  const ultima = parcelas[parcelas.length - 1];

  return (
    <div className="space-y-8 animate-in fade-in duration-300">
      <section aria-label="Resumo" className="space-y-4">
        <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
          <MetricCard rotulo="Primeira parcela" valor={formatCurrency(primeira.valor)} tom="primario" testid="result-primeira-parcela" />
          <MetricCard rotulo="Última parcela" valor={formatCurrency(ultima.valor)} testid="result-ultima-parcela" />
          <MetricCard rotulo="Total pago" valor={formatCurrency(resultado.totalPago)} testid="result-total-pago" />
          <MetricCard rotulo="Total de juros" valor={formatCurrency(resultado.totalJuros)} tom="erro" testid="result-total-juros" />
        </div>

        {custos && (
          <div className="space-y-3" data-testid="resumo-custos">
            <h3 className="font-semibold text-navy dark:text-foreground">Custo real com os custos adicionais</h3>
            <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
              <MetricCard rotulo="Parcela real (1ª)" valor={formatCurrency(primeira.encargoTotal ?? primeira.valor)} dica="Parcela mais seguros e taxa" tom="primario" testid="result-parcela-real" />
              <MetricCard rotulo="CET ao mês" valor={custos.cetMensal === null ? "Indefinido" : `${formatNumber(custos.cetMensal, 3)}%`} testid="result-cet-mensal" />
              <MetricCard rotulo="CET ao ano" valor={custos.cetAnual === null ? "Indefinido" : `${formatNumber(custos.cetAnual, 2)}%`} dica="Custo Efetivo Total" testid="result-cet-anual" />
              <MetricCard rotulo="Custo total da operação" valor={formatCurrency(custos.custoTotalOperacao)} dica="Entrada, parcelas reais e custos iniciais" testid="result-custo-total" />
            </div>
            <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
              <MetricCard rotulo="Entrada real necessária" valor={formatCurrency(custos.entradaRealNecessaria)} dica="Entrada mais ITBI, registro e avaliação" />
              <MetricCard rotulo="Seguros no prazo" valor={formatCurrency(custos.totalSeguroMip + custos.totalSeguroDfi)} dica="MIP e DFI somados" />
              <MetricCard rotulo="Taxa de administração" valor={formatCurrency(custos.totalTaxaAdministracao)} dica="Somada no prazo" />
              <MetricCard rotulo="Custos iniciais" valor={formatCurrency(custos.custosIniciais)} dica={`ITBI ${formatCurrency(custos.itbi)}, registro ${formatCurrency(custos.registroEscritura)}, avaliação ${formatCurrency(custos.avaliacao)}`} />
            </div>
            {custos.referenciaDidatica && (
              <p className="flex items-start gap-2 text-sm text-muted-foreground" data-testid="aviso-referencia">
                <Info className="h-4 w-4 mt-0.5 shrink-0" aria-hidden="true" />
                Alguns valores usam referência didática, confirme com seu banco. O CET considera o valor financiado, a avaliação, as parcelas, os seguros e a taxa; ITBI e registro não entram no CET.
              </p>
            )}
          </div>
        )}
      </section>

      <section className="space-y-3" aria-label="Cronograma de pagamento">
        <h3 className="text-lg font-semibold text-navy dark:text-foreground">Cronograma de pagamento</h3>
        <ParcelasTable parcelas={parcelas} semPaginacao={semPaginacao} />
      </section>
    </div>
  );
}
