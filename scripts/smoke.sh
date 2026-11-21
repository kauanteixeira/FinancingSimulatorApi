#!/usr/bin/env bash
# Teste de fumaça da API FinanVision, com curl. Exige a API rodando e o banco migrado.
#
#   scripts/smoke.sh                       # contra http://localhost:5024
#   API_URL=http://localhost:5099 scripts/smoke.sh
#   SMOKE_ADMIN_EMAIL=... SMOKE_ADMIN_SENHA=... scripts/smoke.sh   # também apaga o usuário descartável
#
# Cria um usuário descartável (smoke_<número>@exemplo.com), exercita as rotas, confere o código HTTP e o campo
# "success" do envelope, e apaga o que criou. Apagar o usuário exige Admin (a API só permite isso ao Admin);
# sem as variáveis SMOKE_ADMIN_*, o usuário descartável fica no banco e o script avisa qual é.
# Nenhuma senha ou token é impresso.
set -u

API_URL="${API_URL:-http://localhost:5024}"
SENHA_SMOKE="Smoke#$(date +%s)Aa"
EMAIL="smoke_$(date +%s)_$RANDOM@exemplo.com"
PASS=0; FAIL=0; CORPO=""; CODIGO=""
TOKEN=""

command -v curl >/dev/null || { echo "curl não encontrado"; exit 2; }
command -v python3 >/dev/null || { echo "python3 não encontrado (usado só para ler JSON)"; exit 2; }

json() { python3 -c "import sys,json
try:
    d=json.load(sys.stdin)
    print(eval('d'+sys.argv[1]))
except Exception:
    print('')" "$1" <<<"$CORPO"; }

# chamar METODO ROTA CODIGO_ESPERADO "descrição" [corpo-json] [token]
chamar() {
  local metodo="$1" rota="$2" esperado="$3" desc="$4" corpo="${5:-}" token="${6:-}"
  local args=(-s -o /tmp/smoke_corpo.$$ -w '%{http_code}' -X "$metodo" "$API_URL$rota" -H 'Content-Type: application/json')
  [[ -n "$token" ]] && args+=(-H "Authorization: Bearer $token")
  [[ -n "$corpo" ]] && args+=(-d "$corpo")
  CODIGO=$(curl "${args[@]}"); CORPO=$(cat /tmp/smoke_corpo.$$ 2>/dev/null)
  local ok=1 detalhe=""
  [[ "$CODIGO" == "$esperado" ]] || { ok=0; detalhe="esperado $esperado, veio $CODIGO"; }
  if (( ok )); then
    if [[ "$CODIGO" == "401" && -z "$CORPO" ]]; then :   # 401 do JWT vem sem corpo, por contrato
    else
      local success; success=$(json "['success']")
      if [[ "$esperado" =~ ^2 ]]; then [[ "$success" == "True" ]] || { ok=0; detalhe="success deveria ser true"; }
      else [[ "$success" == "False" ]] || { ok=0; detalhe="envelope de erro sem success=false"; }; fi
    fi
  fi
  if (( ok )); then PASS=$((PASS+1)); printf '  ok    %-62s %s\n' "$desc" "$CODIGO"
  else FAIL=$((FAIL+1)); printf '  FALHA %-62s %s\n' "$desc" "$detalhe"; fi
}

confere() {  # confere "descrição" "valor obtido" "valor esperado"
  if [[ "$2" == "$3" ]]; then PASS=$((PASS+1)); printf '  ok    %-62s %s\n' "$1" "$2"
  else FAIL=$((FAIL+1)); printf '  FALHA %-62s obtido "%s", esperado "%s"\n' "$1" "$2" "$3"; fi
}

SIM='{"valorImovel":300000,"valorEntrada":60000,"taxaJuros":1,"prazoFinanciamento":120,"tipoFinanciamento":"SAC"}'
CUSTOS='{"valorImovel":300000,"valorEntrada":60000,"taxaJuros":1,"prazoFinanciamento":120,"tipoFinanciamento":"PRICE","custos":{"usarReferenciaDidatica":true}}'
PERFIL='{"rendaBruta":9000,"rendaLiquida":7500,"rendaAdicional":0,"despesasFixas":2500,"parcelasDividas":300,"tempoServicoMeses":30,"tempoRegistroMeses":72,"reservaFinanceira":20000,"objetivo":{"valorImovel":320000,"valorEntrada":64000,"taxaJuros":0.9,"prazoMeses":360}}'

echo "API: $API_URL"
echo "== Rotas anônimas"
chamar GET  /api/Referencias/custos 200 "referências didáticas dos custos"
confere "rótulo da referência didática" "$(json "['data']['rotulo']")" "referência didática, confirme com seu banco"
chamar POST /api/Simulacao 200 "simular SAC" "$SIM"
confere "saldo após pagamento da última parcela é zero" "$(json "['data']['parcelas'][-1]['saldoAposPagamento']")" "0"
chamar POST /api/Simulacao 200 "simular Price com custos (parcela real e CET)" "$CUSTOS"
confere "CET anual presente" "$([[ -n "$(json "['data']['custos']['cetAnual']")" ]] && echo sim || echo nao)" "sim"
chamar POST /api/Simulacao 400 "simulação inválida (entrada igual ao imóvel)" '{"valorImovel":1000,"valorEntrada":1000,"taxaJuros":1,"prazoFinanciamento":12,"tipoFinanciamento":"SAC"}'
chamar POST /api/Simulacao/comparar 200 "comparar SAC e Price" '{"valorImovel":300000,"valorEntrada":60000,"taxaJuros":1,"prazoFinanciamento":120}'
confere "SAC tem o menor custo total" "$(json "['data']['resumo']['sistemaMenorCustoTotal']")" "SAC"
chamar POST /api/Simulacao/reversa 200 "simulação reversa" '{"parcelaMaxima":2500,"taxaJuros":1,"prazoMeses":360,"valorEntrada":50000}'
chamar POST /api/Simulacao/reversa 400 "reversa inválida (prazo 0)" '{"parcelaMaxima":2500,"taxaJuros":1,"prazoMeses":0}'
chamar GET  /api/Usuarios 401 "rota protegida sem token: 401 sem corpo"
chamar GET  /api/Perfil 401 "perfil sem token: 401 sem corpo"

echo "== Cadastro e login"
chamar POST /api/Usuarios 400 "cadastro com senha fraca" "{\"nome\":\"Smoke Teste\",\"email\":\"$EMAIL\",\"senha\":\"123456\"}"
chamar POST /api/Usuarios 201 "cadastro do usuário descartável" "{\"nome\":\"Smoke Teste\",\"email\":\"$EMAIL\",\"senha\":\"$SENHA_SMOKE\",\"role\":\"Admin\"}"
ID_USUARIO=$(json "['data']['id']")
confere "cadastro nunca cria Admin" "$(json "['data']['role']")" "Usuario"
chamar POST /api/Usuarios 409 "cadastro duplicado (e-mail já existe)" "{\"nome\":\"Smoke Teste\",\"email\":\"$EMAIL\",\"senha\":\"$SENHA_SMOKE\"}"
chamar POST /api/Auth/login 200 "login" "{\"email\":\"$EMAIL\",\"senha\":\"$SENHA_SMOKE\"}"
TOKEN=$(json "['data']['token']")
[[ -n "$TOKEN" ]] || { echo "Sem token: abortando."; exit 1; }
chamar GET /api/Auth/me 200 "quem sou eu" "" "$TOKEN"
confere "perfil de acesso do usuário" "$(json "['data']['role']")" "Usuario"

echo "== Perfil financeiro e capacidade de pagamento"
chamar GET    /api/Perfil 404 "perfil ainda não salvo" "" "$TOKEN"
chamar POST   /api/Perfil/analisar 200 "analisar capacidade (sem salvar)" "$PERFIL" "$TOKEN"
confere "análise devolve score" "$([[ -n "$(json "['data']['score']")" ]] && echo sim || echo nao)" "sim"
chamar GET    /api/Perfil 404 "analisar não salvou nada" "" "$TOKEN"
chamar POST   /api/Perfil/analisar 400 "análise inválida (campo obrigatório ausente)" '{"rendaBruta":9000}' "$TOKEN"
chamar PUT    /api/Perfil 200 "salvar perfil" "$PERFIL" "$TOKEN"
chamar GET    /api/Perfil 200 "ler perfil salvo" "" "$TOKEN"
chamar PUT    /api/Perfil 200 "editar perfil" "${PERFIL/9000/9500}" "$TOKEN"
confere "perfil editado" "$(curl -s "$API_URL/api/Perfil" -H "Authorization: Bearer $TOKEN" | python3 -c "import sys,json;print(json.load(sys.stdin)['data']['rendaBruta'])")" "9500.0"
chamar DELETE /api/Perfil 200 "apagar perfil" "" "$TOKEN"
chamar GET    /api/Perfil 404 "perfil apagado" "" "$TOKEN"

echo "== Simulações salvas"
chamar POST /api/Simulacao/salvar 200 "salvar simulação" "$CUSTOS" "$TOKEN"
chamar GET  /api/Simulacao/historico 200 "histórico" "" "$TOKEN"
ID_SIM=$(json "['data'][0]['id']")
chamar GET  "/api/Simulacao/$ID_SIM" 200 "detalhe da simulação salva" "" "$TOKEN"
confere "detalhe reproduz os custos salvos" "$([[ -n "$(json "['data']['custos']['cetAnual']")" ]] && echo sim || echo nao)" "sim"

echo "== Amortização extra (anônimo, sem estado)"
EXTRA='{"valorImovel":300000,"valorEntrada":60000,"taxaJuros":1,"prazoFinanciamento":120,"tipoFinanciamento":"PRICE","amortizacaoExtra":{"tipo":"Mensal","valor":500,"mesInicial":1,"efeito":"ReduzirPrazo"}}'
chamar POST /api/Simulacao/amortizacao-extra 200 "amortização extra: reduzir prazo" "$EXTRA"
confere "economiza juros e meses" "$([[ "$(json "['data']['jurosEconomizados']")" != "0" && "$(json "['data']['mesesEconomizados']")" -gt 0 ]] && echo sim || echo nao)" "sim"
chamar POST /api/Simulacao/amortizacao-extra 200 "amortização extra: reduzir parcela" "${EXTRA/ReduzirPrazo/ReduzirParcela}"
confere "prazo mantido ao reduzir a parcela" "$(json "['data']['novoPrazo']")" "120"
chamar POST /api/Simulacao/amortizacao-extra 400 "amortização extra inválida (mês fora do prazo)" "${EXTRA/\"mesInicial\":1/\"mesInicial\":999}"

echo "== Limite de 5 simulações salvas, concorrência, comparação e exclusão"
chamar POST /api/Simulacao/salvar 200 "salvar a 2ª simulação (SAC)" "$SIM" "$TOKEN"
ID_SIM2=$(curl -s "$API_URL/api/Simulacao/historico" -H "Authorization: Bearer $TOKEN" | python3 -c "import sys,json;print(json.load(sys.stdin)['data'][0]['id'])")
chamar POST /api/Simulacao/comparar-salvas 200 "comparar duas simulações salvas" "{\"ids\":[$ID_SIM,$ID_SIM2]}" "$TOKEN"
confere "SAC tem o menor total pago entre as salvas" "$(json "['data']['simulacoes'][1]['menorTotalPago']")" "True"
chamar POST /api/Simulacao/comparar-salvas 400 "comparar com ids repetidos" "{\"ids\":[$ID_SIM,$ID_SIM]}" "$TOKEN"
chamar POST /api/Simulacao/comparar-salvas 400 "comparar com uma só simulação" "{\"ids\":[$ID_SIM]}" "$TOKEN"
# 12 requisições simultâneas para as 3 vagas que restam: o banco deve aceitar exatamente 3
CODIGOS=$(for i in $(seq 1 12); do curl -s -o /dev/null -w '%{http_code}\n' -X POST "$API_URL/api/Simulacao/salvar" -H 'Content-Type: application/json' -H "Authorization: Bearer $TOKEN" -d "$SIM" & done; wait)
confere "concorrência: exatamente 3 salvas nas vagas restantes" "$(grep -c '^200$' <<<"$CODIGOS")" "3"
confere "concorrência: as outras 9 recusadas com 409" "$(grep -c '^409$' <<<"$CODIGOS")" "9"
chamar POST /api/Simulacao/salvar 409 "sexta simulação recusada" "$SIM" "$TOKEN"
confere "mensagem do limite" "$(json "['message']")" "Você atingiu o limite de 5 simulações salvas. Exclua uma para salvar outra."
chamar GET /api/Simulacao/historico 200 "histórico tem exatamente 5" "" "$TOKEN"
confere "total salvo" "$(python3 -c "import sys,json;print(len(json.loads(sys.argv[1])['data']))" "$CORPO")" "5"
chamar DELETE "/api/Simulacao/$ID_SIM2" 200 "excluir uma simulação própria" "" "$TOKEN"
chamar GET "/api/Simulacao/$ID_SIM2" 404 "simulação excluída some" "" "$TOKEN"
chamar POST /api/Simulacao/salvar 200 "salvar de novo depois de excluir" "$SIM" "$TOKEN"
chamar DELETE /api/Simulacao/99999999 404 "excluir simulação inexistente" "" "$TOKEN"

echo "== Permissões"
chamar GET /api/Usuarios 403 "usuário comum não lista usuários" "" "$TOKEN"
chamar GET /api/Simulacao/todas 403 "usuário comum não vê todas as simulações" "" "$TOKEN"
chamar GET "/api/Usuarios/$ID_USUARIO" 200 "usuário lê a própria conta" "" "$TOKEN"
chamar GET /api/Usuarios/1 "$([[ "$ID_USUARIO" == "1" ]] && echo 200 || echo 403)" "usuário não lê conta alheia" "" "$TOKEN"
OUTRA=$(curl -s "$API_URL/api/Simulacao/historico" -H "Authorization: Bearer $TOKEN" | python3 -c "import sys,json;print(json.load(sys.stdin)['data'][0]['id'])")

echo "== Limpeza"
if [[ -n "${SMOKE_ADMIN_EMAIL:-}" && -n "${SMOKE_ADMIN_SENHA:-}" ]]; then
  chamar POST /api/Auth/login 200 "login do Admin (limpeza)" "{\"email\":\"$SMOKE_ADMIN_EMAIL\",\"senha\":\"$SMOKE_ADMIN_SENHA\"}"
  TOKEN_ADMIN=$(json "['data']['token']")
  chamar GET "/api/Simulacao/todas" 200 "Admin lista todas as simulações" "" "$TOKEN_ADMIN"
  chamar DELETE "/api/Simulacao/$OUTRA" 200 "Admin exclui simulação de qualquer usuário" "" "$TOKEN_ADMIN"
  chamar DELETE "/api/Usuarios/$ID_USUARIO" 200 "apagar usuário descartável (cascata apaga simulações e perfil)" "" "$TOKEN_ADMIN"
else
  echo "  aviso: sem SMOKE_ADMIN_EMAIL/SMOKE_ADMIN_SENHA, o usuário $EMAIL (id $ID_USUARIO) e a simulação $ID_SIM ficam no banco."
fi

rm -f /tmp/smoke_corpo.$$
echo
echo "Resultado: $PASS ok, $FAIL com falha."
(( FAIL == 0 ))
