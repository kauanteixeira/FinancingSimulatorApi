// Verifica a exportação em CSV do front (formato para o Excel em português do Brasil), sem framework de teste.
// Uso (a partir da raiz): node --experimental-strip-types scripts/verificar-exportacao.mts
import assert from "node:assert/strict";
import { decimal, gerarCsv, linhasComparacao, linhasCronograma, linhasCronogramaComAportes, linhasComparacaoSalvas, texto } from "../FinanVisionFront/src/lib/exportar.ts";

// separador ponto e vírgula, decimais com vírgula, BOM UTF-8 e CRLF
const csv = gerarCsv([["Número", "Parcela"], ["1", decimal(1234.5)], ["2", decimal(0.07)]]);
assert.equal(csv.charCodeAt(0), 0xfeff, "deve começar com BOM UTF-8");
assert.equal(csv, "﻿Número;Parcela\r\n1;1234,50\r\n2;0,07\r\n");

// escape de aspas, ponto e vírgula e quebra de linha
assert.equal(gerarCsv([['a;b', 'diz "oi"', "x\ny"]]), '﻿"a;b";"diz ""oi""";"x\ny"\r\n');

// neutraliza fórmulas em texto livre
assert.equal(texto("=SOMA(A1)"), "'=SOMA(A1)");
assert.equal(texto("+1"), "'+1");
assert.equal(texto("SAC"), "SAC");
assert.equal(decimal(-5.5), "-5,50", "número negativo não é tratado como fórmula");
assert.equal(decimal(null), "");

const parcela = { numero: 1, valor: 1000, juros: 400, amortizacao: 600, saldoDevedor: 100000, saldoAposPagamento: 99400, seguroMip: null, seguroDfi: null, taxaAdministracao: null, encargoTotal: null };
const semCustos = linhasCronograma([parcela]);
assert.deepEqual(semCustos[0], ["Número", "Parcela", "Juros", "Amortização", "Saldo de abertura", "Saldo após pagar"]);
assert.deepEqual(semCustos[1], ["1", "1000,00", "400,00", "600,00", "100000,00", "99400,00"]);

const comCustos = linhasCronograma([{ ...parcela, seguroMip: 30, seguroDfi: 12, taxaAdministracao: 25, encargoTotal: 1067 }]);
assert.equal(comCustos[0].length, 10);
assert.deepEqual(comCustos[1].slice(6), ["30,00", "12,00", "25,00", "1067,00"]);

assert.equal(linhasCronogramaComAportes([{ numero: 1, valor: 1, juros: 1, amortizacao: 1, amortizacaoExtra: 500, saldoDevedor: 10, saldoAposPagamento: 5 }])[1][4], "500,00");
assert.equal(linhasComparacao([parcela], [parcela])[1].length, 9);
const salva = { id: 1, dataCriacao: "2026-01-01", sistema: "SAC", valorImovel: 300000, valorEntrada: 60000, taxaJuros: 0.9, prazoMeses: 360, primeiraParcela: 2000, totalPago: 500000, totalJuros: 260000, cetAnual: null, menorTotalPago: true, menorPrimeiraParcela: false };
assert.deepEqual(linhasComparacaoSalvas([salva])[1], ["1", "SAC", "300000,00", "60000,00", "0,9000", "360", "2000,00", "500000,00", "260000,00", "", "Sim", "Não"]);

console.log("Exportação CSV: todas as verificações passaram.");
