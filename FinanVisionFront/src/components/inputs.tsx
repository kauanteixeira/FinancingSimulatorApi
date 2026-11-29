import { useEffect, useState } from "react";
import { Input } from "@/components/ui/input";
import { cn, formatNumber, parseDecimalBR } from "@/lib/utils";

interface CampoNumerico {
  id?: string;
  value: number | undefined;
  onChange: (valor: number | undefined) => void;
  onBlur?: () => void;
  disabled?: boolean;
  placeholder?: string;
  className?: string;
  "aria-invalid"?: boolean;
  "data-testid"?: string;
}

const LIMITE_CENTAVOS = 1e13; // evita número gigante digitado sem querer

/** Máscara de reais: os dígitos digitados entram pela direita (centavos). Valor em reais, ou undefined se vazio. */
export function CurrencyInput({ value, onChange, className, ...rest }: CampoNumerico) {
  const texto = value === undefined || Number.isNaN(value) ? "" : formatNumber(value, 2);
  return (
    <div className="relative">
      <span className="absolute left-3 top-1/2 -translate-y-1/2 text-sm text-muted-foreground pointer-events-none" aria-hidden="true">R$</span>
      <Input
        {...rest}
        inputMode="numeric"
        autoComplete="off"
        className={cn("pl-10 num", className)}
        value={texto}
        onChange={(e) => {
          const digitos = e.target.value.replace(/\D/g, "");
          if (digitos === "") return onChange(undefined);
          onChange(Math.min(parseInt(digitos, 10), LIMITE_CENTAVOS) / 100);
        }}
      />
    </div>
  );
}

/** Percentual com vírgula decimal (até `casas` casas). O valor sai como número (1,5 vira 1.5). */
export function PercentInput({ value, onChange, className, casas = 3, sufixo = "% a.m.", ...rest }: CampoNumerico & { casas?: number; sufixo?: string }) {
  const [texto, setTexto] = useState(value === undefined ? "" : String(value).replace(".", ","));

  // Mantém o texto em sincronia quando o valor muda por fora (reset do formulário, pré-preenchimento).
  useEffect(() => {
    if (parseDecimalBR(texto) !== value) setTexto(value === undefined ? "" : String(value).replace(".", ","));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [value]);

  return (
    <div className="relative">
      <Input
        {...rest}
        inputMode="decimal"
        autoComplete="off"
        className={cn("pr-16 num", className)}
        value={texto}
        onChange={(e) => {
          let t = e.target.value.replace(/[^\d,]/g, "");
          const partes = t.split(",");
          if (partes.length > 2) t = partes[0] + "," + partes.slice(1).join("");
          const [inteiro, decimal] = t.split(",");
          if (decimal !== undefined) t = `${inteiro},${decimal.slice(0, casas)}`;
          setTexto(t);
          onChange(parseDecimalBR(t));
        }}
      />
      <span className="absolute right-3 top-1/2 -translate-y-1/2 text-sm text-muted-foreground pointer-events-none" aria-hidden="true">{sufixo}</span>
    </div>
  );
}

/** Número inteiro (meses, por exemplo). */
export function IntegerInput({ value, onChange, className, sufixo, max = 9999, ...rest }: CampoNumerico & { sufixo?: string; max?: number }) {
  return (
    <div className="relative">
      <Input
        {...rest}
        inputMode="numeric"
        autoComplete="off"
        className={cn(sufixo && "pr-16", "num", className)}
        value={value === undefined || Number.isNaN(value) ? "" : String(value)}
        onChange={(e) => {
          const digitos = e.target.value.replace(/\D/g, "");
          onChange(digitos === "" ? undefined : Math.min(parseInt(digitos, 10), max));
        }}
      />
      {sufixo && <span className="absolute right-3 top-1/2 -translate-y-1/2 text-sm text-muted-foreground pointer-events-none" aria-hidden="true">{sufixo}</span>}
    </div>
  );
}
