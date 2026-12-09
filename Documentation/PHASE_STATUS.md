# Estado de fases — APOCALYPSE VR

**Última verificación:** 2026-12-08  
**Editor:** Unity 6000.6.12f1 (`C:\Program Files\Unity 6000.6.12f1`)

## Stack verificado (no inventado)

| Componente | Versión / origen | Estado |
|---|---|---|
| Unity Editor | 6000.6.12f1 | Instalado y abre el proyecto |
| URP | 17.6.0 (builtin) | Asignado (`APOCALYPSE_URP`) |
| Input System | 1.20.2 | Compila en 6000.6 |
| XR Management | 4.5.4 | Compatible (sin `modules.vr`) |
| XR Legacy Input Helpers | 3.0.1 | Compatible |
| Cardboard XR | git `googlevr/cardboard-xr-plugin` | Resuelto; settings Android/iOS |
| OpenXR | No instalado | No usado como sustituto Cardboard |
| Android Player | Módulo instalado | SDK local + NDK 28.x |
| WebGL Player | Módulo instalado | Build live |

## Fase 1 — Preparación

- [x] Proyecto Unity + estructura `Assets/APOCALYPSE/...`
- [x] URP / Input System / XR / Cardboard en manifest
- [x] Documentación (ARCHITECTURE, BUILD, TESTING, LICENSES, CHANGELOG)
- [x] Git inicializado + `.gitignore`
- [x] GitHub Actions (WebGL / Android / iOS)
- [x] Shell web `Web/` para Hostinger
- [x] Compilación de scripts OK (batchmode return 0)

## Fase 2 — Prototipo funcional

- [x] Escenas: MainMenu, City, Hospital, Subway
- [x] Combate hitscan, oleadas, HUD, guardado, jefes
- [x] Smoke test batchmode OK
- [x] Audio Mixkit + Poly Haven Lantern (parcial)
- [x] WebGL Succeeded + deploy https://apocalypse.ond-s.com/play.html

## Fase 3 — Cardboard VR + enriquecimiento

- [x] Módulo Android instalado
- [x] `XrCardboardSetup` + `Assets/XR/XRGeneralSettingsPerBuildTarget.asset`
- [x] `VrGameplayRig` (mira cabeza, crosshair mundo, recenter)
- [x] Recentrar: Select/Y mando, tecla C, doble toque pantalla
- [x] Disparo táctil + RT/A Bluetooth; `ControllerHintUI` en escenas
- [x] MapEnricher: atmósfera City/Hospital/Subway + luces/clima
- [x] Kenney CC0: Blaster Kit, Survivors, City Kit Roads
- [x] `KenneyAssetIntegrator` → `Resources/Visuals` + props ciudad + meshes armas
- [x] `EnemyVisualFactory` usa prefabs Kenney cuando existen
- [ ] APK Android de prueba (`Builds/Android/ApocalypseVR-dev.apk`) — en curso
- [ ] Prueba en dispositivo Cardboard real
- [ ] iOS Xcode (requiere macOS)

## Web / Hostinger

- [x] Subdominio `apocalypse.ond-s.com`
- [x] Landing + play.html
- [x] Build WebGL desplegado
- [x] Quality pass: texturas Poly Haven, zombies animados, armas/SFX
- [x] WebGL rebuild quality (~23.5 MB) en `Builds/WebGL` + staged `Web/Build`
- [ ] Redeploy a apocalypse.ond-s.com (pendiente confirmación deploy)

## Siguiente paso inmediato

1. Probar Play Mode: City — zombies cojeando, disparo con flash/tracer/SFX
2. Redeploy WebGL a Hostinger cuando indiques
3. Retomar APK Android (Hub editor ya tiene SDK/NDK/OpenJDK)
