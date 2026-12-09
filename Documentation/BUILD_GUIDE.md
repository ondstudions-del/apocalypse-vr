# BUILD GUIDE — APOCALYPSE VR

## Requisitos

- Unity Hub 4.x
- Unity Editor **6000.6.12f1** (o ≥ 6000.0.58f2 para Cardboard)
- Módulos: Android Build Support, iOS Build Support, WebGL Build Support
- Git en PATH
- Android: JDK/SDK vía Unity Hub, API mínima 26, target 35
- iOS: macOS + Xcode + certificados (no simular firma en Windows)

## Abrir el proyecto

1. Unity Hub → Open → carpeta del repositorio
2. Esperar resolución de paquetes (incluye Cardboard desde Git)
3. Window → Package Manager → verificar URP, Input System, XR Management, Cardboard

## Cardboard (Android / iOS)

Seguir la guía oficial:  
https://developers.google.com/cardboard/develop/unity/quickstart

Puntos críticos:

- XR Plug-in Management → activar **Cardboard XR Plugin** (no asumir OpenXR)
- Android: IL2CPP, ARM64, OpenGLES3/Vulkan, Input System Package
- `mainTemplate.gradle` + dependencias AndroidX según documentación Cardboard
- iOS: Camera Usage Description, min iOS 12.0

## Builds locales

### WebGL

```
File → Build Settings → WebGL → Build → Builds/WebGL
```

Desplegar el contenido de `Builds/WebGL` + página en `Web/` a Hostinger.

### Android APK

```
File → Build Settings → Android → Build → Builds/Android/ApocalypseVR.apk
```

### iOS

Solo en macOS. Generar Xcode project → firmar → Archive → IPA.

## CI (GitHub Actions)

Ver `.github/workflows/`:

- `web-build.yml` — WebGL + artifact
- `android-build.yml` — APK (requiere secretos de firma)
- `ios-build.yml` — runner macOS + certificados (no afirmar IPA listo sin firma real)

## Secretos (nunca en el repo)

- `ANDROID_KEYSTORE_BASE64`
- `ANDROID_KEYSTORE_PASS`
- `ANDROID_KEY_ALIAS`
- `ANDROID_KEY_PASS`
- Certificados iOS / perfiles vía secrets del runner macOS
