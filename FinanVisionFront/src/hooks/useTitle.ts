import { useEffect } from "react";

export function useTitle(titulo: string) {
  useEffect(() => {
    document.title = `${titulo} | FinanVision`;
  }, [titulo]);
}
