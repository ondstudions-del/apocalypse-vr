# TESTING — APOCALYPSE VR

## Estado actual

| Área | Estado | Notas |
|---|---|---|
| Proyecto Unity / URP | OK | Unity 6000.6.12f1 abre el proyecto |
| Compilación C# | OK | Batchmode return 0 (2026-03-24) |
| Escenas prototipo | OK | MainMenu, City, Hospital, Subway generadas |
| Prototipo combate | Smoke OK | Batchmode: daño/muerte City/Hospital/Subway |
| Landing Hostinger | OK | https://apocalypse.ond-s.com |
| Audio Mixkit | OK | Bound a armas/enemigos |
| Guardado local | Código listo | Probar persistencia al cerrar |
| Cardboard VR | Plugin resuelto | Falta prueba en dispositivo |
| WebGL build | Pendiente | Workflow listo |
| APK / IPA | Pendiente | No afirmar listo sin build real |

## Checklist de combate (prototipo)

- [ ] Disparar (clic / gatillo)
- [ ] Recargar (R / botón oeste)
- [ ] Cambiar armas (1-4, Q/E, hombros)
- [ ] Impactar enemigos (raycast hitscan)
- [ ] Eliminar enemigos y recibir monedas
- [ ] Recibir daño y morir → pantalla fin de partida

## Checklist oleadas

- [ ] Oleada 1 inicia con pocos enemigos
- [ ] Progresión aumenta cantidad / tipos
- [ ] Jefe cada 5 oleadas
- [ ] Contador de oleada visible

## Checklist guardado

- [ ] Cerrar y reabrir conserva monedas / récords
- [ ] Archivo en `Application.persistentDataPath`
- [ ] Backup `.bak.json` tras segundo guardado

## Cómo probar en Editor

1. Abrir proyecto en Unity 6000.6.x
2. Menú `APOCALYPSE → Build Prototype Scenes`
3. Abrir `MainMenu` → Play
4. JUGAR → verificar combate en City

## Automatización

- EditMode/PlayMode tests en `Tests/` (se amplían por sistema crítico)
- CI: `.github/workflows/web-build.yml` (requiere secretos Unity)
