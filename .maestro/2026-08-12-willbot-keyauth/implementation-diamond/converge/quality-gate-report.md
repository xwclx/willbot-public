# Quality Gate Report - Integração KeyAuth (v16)

## Veredito: SHIP

- Build oficial concluído com sucesso (`build\UOPilotNew.exe`).
- Suite completa de smokes concluída em verde.
- Nenhum bloqueador permaneceu aberto no escopo aprovado no discovery.

## Correções de segurança validadas

- **UTC fail-closed (Blocker 1)**: `LicenseGate.NormalizeUtc` normaliza o relógio injetável para UTC antes de comparar com a expiração; caso de fuso do `LicenseSmoke` prova que a mesma true-time expressa como `Kind.Utc` e `Kind.Local` produz o mesmo estado (Active e Expired), sem dependência de fuso.
- **Reavaliação periódica 60s (Blocker 2)**: `licenseTimer` com período `60000` lê o cache do disco (sem rede) e `ReevaluateLicense` derruba/libera Premium durante a sessão; `MainFormSecuritySmoke` valida o contrato (campo `licenseTimer` + `ReevaluateLicense`) e que é no-op com provider fake.
- **Expiry-null fail-closed (Blocker 3)**: `success=true` sem `ExpiryUtc` não concede Premium nem salva cache, com mensagem "Resposta inválida do servidor"; removido o `AddYears(1)` (fail-open).

## Os 14 casos do LicenseSmoke

1. Config vazio → `NotConfigured`, sem premium; `TryActivate` não ativa.
2. Chave válida → `Active`/premium, cache salvo com hwid, servidor recebe key/hwid.
3. Chave inválida → `NotActivated`, sem premium, sem cache.
4. Expiry futuro → `Active`.
5. Expiry vencido além do grace → `Expired`.
6. Expiry vencido dentro do grace → `OfflineGrace` (premium mantido).
7. HWID mismatch → `NotActivated`.
8. Falha de rede → `NetworkFault`, sem cache, sem premium.
9. Clock rollback (`lastContact` no futuro além de 1h) → `Expired` (fail-closed, sem mensagem enganosa).
10. Cache em disco real: roundtrip `Save`/`Load` + arquivo corrompido carrega `null`.
11. `KeyAuthPlanProvider`: NotActivated → Free, Active → Premium, default sem config → Free.
12. Fuso: clock local vs UTC com a mesma true-time não muda o estado (Active e Expired).
13. Reavaliação periódica: relógio avança → `Expired`/Free; cache renovado → `Active`/Premium.
14. Expiry-null fail-closed: `success` sem expiry → sem cache, sem Premium, sem `AddYears(1)`, mensagem de resposta inválida.

## Suite completa (verde)

- `LicenseSmoke` (14 casos) — compilado por `smoke.ps1` com `PlanProvider`, `LicenseConfig`, `LicenseHwid`, `LicenseClient`, `LicenseCache`, `LicenseGate`, `KeyAuthPlanProvider`.
- `MainFormSecuritySmoke` — botão `Ativar chave` nas páginas bloqueadas (Heal, Auto Fishing, Trainer, Tools), oculto em Premium; navegação bloqueada (cadeado) só nos módulos Premium em Free; Heal master e Push Loot desabilitados em Free; starts de Heal/Fishing/Slime/Monk/PushLoot recusados com zero worker; STOP ALL livre; reabilitação completa em Premium.
- Todos os smokes regressivos (EditionGate, supervisor, hotkeys, persistência, barras, Trainer, Push Loot, Monk, Slime/Ammo, General, F12 hook, security blockers, UI metrics) permanecem verdes.

## Modelo comercial validado

- **Free sem config**: `LicenseConfig` vazio → `NotConfigured`/Free; `General`, `Debug`, `Hotkeys` e `STOP ALL` 100% funcionais em qualquer estado de licença.
- **Premium com chave**: chave válida ativa → `Active`; `Heal`, `Auto Fishing`, `Trainer` e `Tools/Push Loot` liberados sem reiniciar.
- Credenciais via `assets\keyauth.config.txt` (ignorado pelo git), com `keyauth.config.txt.example` como modelo; ausência do arquivo mantém o app Free com mensagem clara.
- Nenhum log expõe credenciais, chave ativada ou HWID.

## Conclusão

As correções de segurança (UTC, reavaliação 60s, expiry-null), os 14 casos do núcleo, a cobertura de UI (botão "Ativar chave") e a suite completa verde sustentam a decisão **SHIP**.
