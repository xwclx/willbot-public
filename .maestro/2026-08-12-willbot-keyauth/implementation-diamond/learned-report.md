# Learned Report - Integração KeyAuth (v16)

## O que funcionou

- **Seam `IPlanProvider` pagou**: a interface introduzida no modelo comercial (v13) permitiu plugar o `KeyAuthPlanProvider` como provider real sem redesenhar a UI nem o gate de edição. `EditionGate` permaneceu intacto; a UI de bloqueio (avisos, cadeados, bots bloqueados) passou a derivar do estado de licença efetivo sem novas superfícies.
- **Ativação fora da thread de UI**: `ThreadPool.QueueUserWorkItem` + `BeginInvoke` manteve o modal responsivo e não congelou a interface durante a chamada de rede, cumprindo o invariante de nunca bloquear a UI.
- **Cache com escrita atômica**: `temp + File.Replace` tornou a persistência tolerante a corrupção parcial; arquivo truncado/inválido retorna `null` e nunca é tratado como licença válida.
- **Estado derivado do cache (sem rede)**: `Evaluate`/`EnsureActive` leem apenas `runtime\license.json`, permitindo instanciar o provider no startup e reavaliar periodicamente sem travar e sem depender da disponibilidade do serviço.

## O que custou mais (e por que existe agora)

- **UTC fail-closed**: um gate ingênuo compararia `expiry` (UTC, unix epoch do KeyAuth) contra `DateTime.Now` (Kind.Local) por Ticks brutos — em UTC-3 isso atrasaria a expiração em ~3h (fail-open). `NormalizeUtc` centraliza a conversão para UTC em toda comparação e o caso 12 do `LicenseSmoke` prova a independência de fuso.
- **Expiry-null fail-closed**: resposta `success=true` sem `expiry` (ou parse que não encontra o campo) não pode conceder validade estendida. Antes havia um `AddYears(1)` (fail-open); agora a ativação falha fechada com mensagem clara, sem cache e sem Premium (caso 14).
- **Reavaliação periódica**: expirar/revogar durante a sessão exigia um mecanismo que não dependesse de reinício. O timer de 60s reavalia o cache e, na queda da Edition, `StopPremiumModules` para todos os workers Premium pelo fluxo de STOP já existente — General permanece livre.

## Lições e decisões registradas

- **Chave persistida no cache é intencional** (futura renovação/verificação pode relê-la), mas o fluxo atual NÃO a relê em runtime; o fail-closed cobre cache inválido.
- **Clock rollback** mapeado para `Expired` (não `NotActivated`) para evitar mensagem enganosa de "chave ausente"; a licença no servidor não é destruída e é reavaliada na próxima verificação online.
- **`FakePlanProvider` continua sendo só teste**: o app de produção sempre resolve via `IPlanProvider`, default Free; o `licenseProvider` real (`KeyAuthPlanProvider`) só é criado quando nenhum provider é injetado.
- **Credenciais**: `ownerid`/`appname` nunca no assembly; o arquivo `assets\keyauth.config.txt` é ignorado pelo git e tem `keyauth.config.txt.example` como modelo. Sem ele, `NotConfigured`/Free com mensagem clara.

## Próximos passos sugeridos (não bloqueantes)

- Integrar a leitura do `assets\keyauth.config.txt` no build (injeção dos valores em `LicenseConfig`) ou em runtime, conforme o template `.example`.
- Definir a janela comercial de `OfflineGrace` (hoje `GraceDays = 3`) e o fluxo de renovação junto ao painel do vendedor para chave vinculada a outro HWID.
- Considerar chamar `check` periódico online (hoje a reavaliação é puramente local sobre o cache).
