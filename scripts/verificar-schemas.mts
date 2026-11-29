// Verifica as regras de validação dos formulários do front (mesmos limites da API), sem framework de teste.
// Uso (a partir da raiz): node --experimental-strip-types scripts/verificar-schemas.mts
import assert from "node:assert/strict";
import { criarSchemaAmortizacaoExtra, criarSchemaFinanciamento } from "../FinanVisionFront/src/lib/simulacao.ts";
import { perfilSchema } from "../FinanVisionFront/src/lib/perfil.ts";

const mensagens = (r: { success: boolean; error?: { issues: { path: PropertyKey[]; message: string }[] } }) =>
  r.success ? [] : r.error!.issues.map((i) => `${i.path.join(".")}: ${i.message}`);

const financiamento = criarSchemaFinanciamento();
const base = { valorImovel: 300000, valorEntrada: 60000, taxaJuros: 0.9, prazoFinanciamento: 360, tipoFinanciamento: "PRICE", usarCustos: false };

assert.deepEqual(mensagens(financiamento.safeParse(base)), []);
assert.ok(mensagens(financiamento.safeParse({ ...base, valorImovel: undefined })).some((m) => m.includes("Informe o valor do imóvel")));
assert.ok(mensagens(financiamento.safeParse({ ...base, valorEntrada: 300000 })).some((m) => m.startsWith("valorEntrada")));
for (const [campo, valor] of [["valorImovel", 100_000_001], ["valorImovel", 0.5], ["taxaJuros", 15.01], ["taxaJuros", 0.009], ["prazoFinanciamento", 421], ["prazoFinanciamento", 0], ["mipPercentualMensal", 5.01], ["avaliacao", 100_001]] as const)
  assert.ok(mensagens(financiamento.safeParse({ ...base, usarCustos: true, [campo]: valor })).some((m) => m.startsWith(campo)), `${campo}=${valor} deveria ser rejeitado`);
for (const [campo, valor] of [["valorImovel", 100_000_000], ["taxaJuros", 15], ["taxaJuros", 0.01], ["prazoFinanciamento", 420], ["prazoFinanciamento", 1]] as const)
  assert.deepEqual(mensagens(financiamento.safeParse({ ...base, [campo]: valor, valorEntrada: 0 })), [], `${campo}=${valor} deveria ser aceito`);

const perfil = { rendaBruta: 8000, rendaLiquida: 7000, despesasFixas: 2400, parcelasDividas: 0, tempoServicoMeses: 30, tempoRegistroMeses: 60, avaliarObjetivo: false };
assert.deepEqual(mensagens(perfilSchema.safeParse(perfil)), []);
assert.ok(mensagens(perfilSchema.safeParse({ avaliarObjetivo: false })).length >= 6);
assert.ok(mensagens(perfilSchema.safeParse({ ...perfil, rendaBruta: 0, rendaLiquida: 0 })).some((m) => m.includes("maior que zero")));
assert.ok(mensagens(perfilSchema.safeParse({ ...perfil, avaliarObjetivo: true })).some((m) => m.startsWith("objValorImovel")));
assert.deepEqual(mensagens(perfilSchema.safeParse({ ...perfil, avaliarObjetivo: true, objValorImovel: 300000, objValorEntrada: 60000, objTaxaJuros: 1, objPrazoMeses: 360 })), []);
assert.ok(mensagens(perfilSchema.safeParse({ ...perfil, tempoServicoMeses: 601 })).some((m) => m.startsWith("tempoServicoMeses")));
assert.ok(mensagens(perfilSchema.safeParse({ ...perfil, rendaBruta: 10_000_001 })).some((m) => m.startsWith("rendaBruta")));

const extra = criarSchemaAmortizacaoExtra();
const baseExtra = { ...base, aporteTipo: "Mensal", aporteEfeito: "ReduzirPrazo", aporteValor: 500, aporteMes: 1 };
assert.deepEqual(mensagens(extra.safeParse(baseExtra)), []);
assert.ok(mensagens(extra.safeParse({ ...baseExtra, aporteValor: 0 })).some((m) => m.startsWith("aporteValor")));
assert.ok(mensagens(extra.safeParse({ ...baseExtra, aporteValor: 300001 })).some((m) => m.startsWith("aporteValor")));
assert.ok(mensagens(extra.safeParse({ ...baseExtra, aporteMes: 361 })).some((m) => m.startsWith("aporteMes")));
assert.ok(mensagens(extra.safeParse({ ...baseExtra, aporteMes: 0 })).some((m) => m.startsWith("aporteMes")));
assert.ok(mensagens(extra.safeParse({ ...baseExtra, aporteTipo: "Semanal" })).some((m) => m.startsWith("aporteTipo")));
assert.deepEqual(mensagens(extra.safeParse({ ...baseExtra, aporteMes: 360, aporteTipo: "Unica", aporteEfeito: "ReduzirParcela" })), []);

console.log("Schemas do front: todas as verificações passaram.");
