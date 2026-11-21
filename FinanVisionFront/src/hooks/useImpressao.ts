import { useCallback, useState } from "react";
import { useTheme } from "next-themes";

/**
 * "Imprimir ou salvar PDF" com window.print() e a folha de estilo @media print (index.css).
 * Durante a impressão: renderiza o cronograma inteiro (sem paginação na tela) e usa o tema claro; depois restaura tudo.
 */
export function useImpressao() {
  const [imprimindo, setImprimindo] = useState(false);
  const { theme, setTheme } = useTheme();

  const imprimir = useCallback(() => {
    const temaAnterior = theme ?? "system";
    setImprimindo(true);
    setTheme("light");

    const aoTerminar = () => {
      window.removeEventListener("afterprint", aoTerminar);
      setImprimindo(false);
      setTheme(temaAnterior);
    };
    window.addEventListener("afterprint", aoTerminar);

    // Dá tempo de o React desenhar a tabela completa e o tema claro antes de abrir a impressão.
    window.setTimeout(() => window.print(), 200);
  }, [theme, setTheme]);

  return { imprimindo, imprimir };
}
