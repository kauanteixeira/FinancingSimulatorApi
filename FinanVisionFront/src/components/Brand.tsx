import { cn } from "@/lib/utils";

/** Marca própria do FinanVision: três barras ascendentes em um quadrado arredondado. Não imita nenhuma instituição real. */
export function BrandMark({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 32 32" className={cn("h-8 w-8", className)} role="img" aria-label="FinanVision">
      <rect width="32" height="32" rx="8" fill="#0F4C9E" />
      <rect x="7" y="17" width="4.5" height="8" rx="1.2" fill="#FFFFFF" opacity="0.65" />
      <rect x="13.75" y="12" width="4.5" height="13" rx="1.2" fill="#FFFFFF" opacity="0.85" />
      <rect x="20.5" y="6.5" width="4.5" height="18.5" rx="1.2" fill="#FFFFFF" />
    </svg>
  );
}

export function BrandName({ className }: { className?: string }) {
  return (
    <span className={cn("font-semibold text-lg tracking-tight", className)}>
      Finan<span className="font-light">Vision</span>
    </span>
  );
}
