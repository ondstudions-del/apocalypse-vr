# APOCALYPSE VR

**Desarrollado por OND-S**  
Supervivencia por oleadas · Terror · Acción FPS · PC / WebGL / Android VR / iOS VR  
**Completamente gratuito · Sin micropagos · Sin cuentas**

## Estado

Fase 1–2 en construcción: proyecto Unity 6000.6 LTS (URP), sistemas de combate, oleadas, guardado local, shell web y CI.

## Requisitos

- Unity Hub + **Unity 6000.6.12f1** (Cardboard requiere ≥ 6000.0.58f2)
- Módulos: Android, iOS, WebGL
- Git en PATH

## Arranque rápido

1. Abrir esta carpeta en Unity Hub
2. Esperar resolución de paquetes (incluye Cardboard XR desde GitHub)
3. Menú **APOCALYPSE → Build Prototype Scenes**
4. Abrir escena `MainMenu` y pulsar Play

### Controles (Web / Editor)

| Acción | Entrada |
|---|---|
| Apuntar | Mouse |
| Disparar | Clic izquierdo / RT |
| Recargar | R / botón oeste |
| Armas | 1–4, Q/E, LB/RB |
| Pausa | Esc / P / Start |

## Estructura

Ver `Documentation/ARCHITECTURE.md`.

## Builds

Ver `Documentation/BUILD_GUIDE.md`.

## Licencias de assets

Ver `Documentation/ASSET_LICENSES.md`.

## Web

Carpeta `Web/` — landing + `play.html` para el build WebGL (`Web/Build/`).
