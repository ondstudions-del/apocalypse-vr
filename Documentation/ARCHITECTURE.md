# APOCALYPSE VR — Arquitectura

**Desarrollado por OND-S**  
**Motor:** Unity 6000.6 LTS (URP)  
**Lenguaje:** C#

## Resumen técnico

| Plataforma | Render | Entrada | Persistencia | VR |
|---|---|---|---|---|
| WebGL | URP Desktop | Mouse/Teclado/Touch | `PlayerPrefs` + JSON en IndexedDB vía `Application.persistentDataPath` | No |
| Android | URP Mobile | Input System + Bluetooth | JSON en `persistentDataPath` | Google Cardboard XR Plugin |
| iOS | URP Mobile | Input System + Bluetooth | JSON en `persistentDataPath` | Google Cardboard XR Plugin |

## Stack verificado

- **Unity:** 6000.6.12f1 (compatible con Cardboard XR Plugin ≥ 6000.0.58f2)
- **URP:** paquete `com.unity.render-pipelines.universal`
- **Input System:** `com.unity.inputsystem`
- **XR Management:** `com.unity.xr.management`
- **Cardboard:** `com.google.xr.cardboard` vía GitHub (`googlevr/cardboard-xr-plugin`)
- **OpenXR:** solo cuando haya dispositivo compatible; **no** sustituye Cardboard

## Capas del código

```
Core          → GameManager, GameState, EventBus, Bootstrap
Player        → Health, Look, Crosshair
Input         → GameInputActions, ControllerMonitor, BindingsUI
Weapons       → WeaponBase, Projectile, Hitscan, WeaponCatalog
Inventory     → InventoryService, WeaponSlot
Monsters      → EnemyBase, AI (chase/attack), SpawnPoints, Pool
Bosses        → BossController, BossPhases
Waves         → WaveDirector, DifficultyProfile
Rewards       → Currency, Unlocks, LootTable
Store         → StoreService (flujo configurable)
Progression   → UnlockService, Cosmetics
SaveSystem    → SaveService, SaveData v1, backup/recovery
Audio         → AudioDirector, Spatial sources
Weather       → WeatherDirector (partículas pooled)
UI            → MainMenu, HUD, Pause, GameOver, Settings
VR            → CardboardBootstrap, Recenter, Comfort
Optimization  → QualityProfiles, ObjectPool, LOD helpers
Platform      → WebGL / Android / iOS facades
```

## Flujo de partida

1. `MainMenu` → mapa + dificultad  
2. `Bootstrap` carga escena de mapa  
3. `WaveDirector` inicia oleada 1  
4. Enemigos desde pool → chase → attack  
5. Jugador dispara (hitscan/proyectil) → daño → muerte → recompensa  
6. Jefe cada N oleadas  
7. HP = 0 → GameOver → stats → menú / reinicio  
8. `SaveService` persiste progreso local

## Principios

- Sin red durante el combate
- Object pooling obligatorio para enemigos/VFX/proyectiles
- VR: posición fija, mira = orientación de cabeza
- Web primero, nativo después
- No declarar módulos terminados sin prueba real
