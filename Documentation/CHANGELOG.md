# CHANGELOG — APOCALYPSE VR

## [0.3.1] — 2026-12-08 — Quality pass (visuales / zombies / armas)

### Añadido
- Texturas Poly Haven CC0 (brick/concrete/asphalt/metal) + materiales URP Lit
- `EnemyAnimDriver` + `ZombieAnimator`: idle/walk cojeando, attack, death
- Shambling AI (limp, weave, hit stagger, gemidos espaciales)
- `WeaponFeedback`: muzzle flash, tracer, recoil, impacto
- SFX Mixkit por arma (pistola/rifle/escopeta) + moan/attack/death zombie
- `QualityPassSetup` editor pipeline

### Cambiado
- Ciudad más densa (edificios + wrecks texturizados)
- Audio de armas/enemigos con pitch variation

## [0.3.0] — 2026-12-08 — Fase 3 / Cardboard VR + Kenney

### Añadido
- Config XR Cardboard (Android/iOS) vía `XrCardboardSetup` + XR General Settings
- `VrGameplayRig`: mira por cabeza, crosshair mundo, recenter (mando / C / doble toque)
- `ControllerHintUI` + disparo táctil / RT+A Bluetooth
- `MapEnricher`: atmósfera por mapa (lluvia / niebla / ceniza) + luces
- Integración Kenney CC0 (Blaster, Survivors, City Roads) → `Resources/Visuals`
- `KenneyAssetIntegrator` y pipeline `Phase3Setup`
- Gradle templates Android + builder APK de desarrollo

### Cambiado
- `EnemyVisualFactory` prioriza meshes Kenney; fallback procedural
- Documentación PHASE_STATUS actualizada a Fase 3

## [0.1.0] — 2026-03-24 — Fase 1 / base del prototipo

### Añadido
- Estructura de proyecto Unity (URP + Input System + XR Management + Cardboard en manifest)
- Sistemas Core: GameManager, eventos, dificultades, mapas
- Combate: PlayerLook, PlayerHealth, WeaponBase hitscan, inventario
- Enemigos: EnemyBase chase/attack, spawner con pool, WaveDirector infinito
- Jefes: BossController por fases
- Guardado JSON local con backup (`SaveService`)
- UI: menú principal, HUD, pausa, fin de partida
- Clima ligero (`WeatherDirector`)
- Perfiles de calidad Low/Mid/High
- Tienda configurable (`StoreService`) — flujo UX pendiente de decisión
- Bootstrap VR Cardboard (móvil) sin asumir OpenXR
- Shell web Hostinger (`Web/`)
- GitHub Actions: WebGL, Android, iOS (Xcode project)
- Documentación: arquitectura, build, testing, licencias
- Editor tool: `APOCALYPSE/Build Prototype Scenes`

### Notas
- Recursos 3D/audio de terceros aún no integrados (próxima iteración de assets)
- Builds nativos y WebGL pendientes de compilación real con Unity Editor
