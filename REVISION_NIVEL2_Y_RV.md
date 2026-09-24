# Revisión de Nivel2 y RV

Fecha: 2026-09-24  
Proyecto: `C:\NeuroPhobia_RESCATE`  
Unity: `6000.3.7f1`

## Alcance

La intervención se limitó a `Nivel2`, assets visuales exclusivos de Nivel2, una herramienta de editor exclusiva y una corrección aditiva de OpenXR. No se modificaron `Nivel1`, `Nivel3`, `Nivel4` ni `Nivel5`. No se hizo build.

## Estado funcional conservado

- Entorno activo: `NP_ENV_NIVEL2_PARQUE_GRANDE_FINAL`.
- Entorno anterior conservado e inactivo: `NP_ENV_NIVEL2_JARDIN_REALISTA`.
- Roca: `Roca_Realista`, activa, posición mundial `(0.3000, 0.0000, 10.1015)`.
- Araña: `NP_WolfSpider_Nivel2_Static`, activa, posición mundial `(0.2737, 0.7293, 9.9564)`.
- Spawn PC: `NP_DesktopPlayer_Normalizado`, activo, posición `(0,0,0)`.
- Selector: `NP_Seleccion_Modo_Control`, activo y con referencias válidas a jugador PC, XR Origin y cámara PC.
- HUD actual: `NP_UI_NIVEL2_FIJA`, activo. `CanvasHUD_Nivel2` antiguo permanece inactivo.
- Distancia segura: `NP_Nivel2_Limite_DistanciaSegura`, activa, `minimumDistance = 8 m`, target = araña.
- Temporizador: `NP_Nivel2_MiradaEstable`, activo, `requiredSeconds = 30`, renderer de araña asignado.
- Transición: `nextScene = Nivel3`; Nivel3 sigue habilitado en Scenes in Build.
- No se cambiaron transforms, padres, escala ni estado de roca o araña.

## Cambios visuales

- `M_N2_Cesped` usa ahora el set PBR realista `ForestGround01`: diffuse, normal y ambient occlusion.
- `M_N2_Camino` usa el set PBR `GrassPath03`, aplicado a caminos, sendero y plaza central.
- Se añadió `09_RESCATE_VISUAL_REALISTA` con:
  - `01_HELECHOS_ALREDEDOR_ROCA`: 8 helechos laterales, fuera del eje jugador-araña.
  - `02_HELECHOS_PERIMETRO`: 18 helechos para romper el borde plano.
  - `03_FONDO_VEGETAL`: 8 helechos de fondo.
- Total: 34 instancias de `fern_02_2k.fbx`, sin colliders, con batching estático y material cutout de doble cara.
- Se generó `T_N2_Helecho_BaseAlpha.png` combinando diffuse y alpha para evitar planos rectangulares visibles.
- Las flores identificadas explícitamente como caricaturescas quedaron inactivas; no se hizo limpieza masiva.
- `05_BANCAS_Y_MOBILIARIO` se mantuvo inactivo como residuo visual no utilizado.
- Se añadió niebla lineal suave entre 30 y 58 m para disimular el límite del mapa sin afectar la exposición a unos 10 m.
- No se forzó un paquete de árboles: los assets realistas utilizables ya presentes eran los sets PBR y el helecho. Los árboles de perímetro existentes se conservaron.

## Jerarquía final del entorno

| Grupo | Estado | Uso |
|---|---:|---|
| `01_TERRENO_Y_CAMINOS` | Activo | Suelo y senderos PBR. |
| `02_ARBOLES` | Activo | Árboles de perímetro existentes. |
| `03_ARBUSTOS_FLORES` | Activo | Arbustos; flores low-poly seleccionadas inactivas. |
| `04_ROCAS` | Activo | Rocas ambientales. |
| `05_BANCAS_Y_MOBILIARIO` | Inactivo | Mobiliario residual. |
| `06_CERCAS` | Activo | Cierre/perímetro. |
| `07_ILUMINACION` | Activo | Iluminación ambiental. |
| `08_ZONA_EXPOSICION` | Activo | Roca y araña protegidas. |
| `09_RESCATE_VISUAL_REALISTA` | Activo | Helechos de foco, perímetro y fondo. |

## Roots exactos de Nivel2

Activos: `Directional Light`, `EventSystem`, `LevelManagers`, `Nivel2_AutoSetup`, `NP_DesktopPlayer_Normalizado`, `NP_ENV_NIVEL2_PARQUE_GRANDE_FINAL`, `NP_NIVEL2_FINAL`, `NP_Nivel2_Limite_DistanciaSegura`, `NP_Nivel2_MiradaEstable`, `NP_Revision_Services`, `NP_Seleccion_Modo_Control`, `NP_UI_NIVEL2_FIJA`.

Inactivos: `cubitosuwu`, `DesktopTestRig`, `NP_ENV_NIVEL2_JARDIN_REALISTA`.

## Revisión RV / Quest / OpenXR

- Android: OpenXR loader asignado; inicialización y ejecución automáticas activas.
- Standalone: OpenXR loader asignado e inicio automático desactivado. El selector inicializa XR solo al elegir RV y permite PC sin iniciar OpenXR.
- Meta Quest Support y perfiles Touch Plus/Pro ya estaban configurados.
- Corrección aplicada: `Oculus Touch Controller Profile` habilitado en Android y Standalone para Quest 2 y Quest mediante Link/Air Link.
- Android usa IL2CPP, ARM64, minimum API 32 y target API automático.
- Orientación: Auto Rotation; no controla el tracking inmersivo del visor.
- `activeInputHandler = 2` (Both), conservando PC y RV.
- Identificador Android: `com.UnityTechnologies.com.unity.template.urpblank`; sirve para pruebas locales, pero debe cambiarse antes de publicación.
- No se modificó `ProjectSettings.asset` porque no había un error bloqueante seguro.
- Scenes in Build: `MainMenu`, `Nivel1`, `Nivel2`, `Nivel3`, `Nivel4`, `Nivel5`, todas habilitadas.

## Verificación final

- Unity batch terminó correctamente con código `0`.
- Compilación de scripts: sin errores C# (`error CS` ausente).
- Auditoría de Nivel2: `Missing Scripts = 0`.
- Roca y araña: existentes, activas y visibles en jerarquía.
- Distancia: 8 m y target correcto.
- Temporizador: 30 s y renderer correcto.
- Selector PC/RV: referencias válidas.
- El diff no contiene cambios en campos funcionales críticos.

## Archivos modificados o creados

- `Assets/Scenes/Nivel2.unity`
- `Assets/NeuroPhobia_Level2_ParkFinal/Generated/Materials/M_N2_Cesped.mat`
- `Assets/NeuroPhobia_Level2_ParkFinal/Generated/Materials/M_N2_Camino.mat`
- `Assets/NeuroPhobia_Level2_ParkFinal/Generated/Materials/M_N2_Helecho_Realista.mat` y `.meta`
- `Assets/NeuroPhobia_Level2_ParkFinal/Generated/Textures/T_N2_Helecho_BaseAlpha.png` y `.meta`
- `Assets/NeuroPhobia_Level2_ParkFinal/Editor/Level2VisualRescue2026.cs` y `.meta`
- `Assets/XR/Settings/OpenXRPackageSettings.asset`
- Metadatos `.meta` generados al importar el contenido ya existente de `Assets/External/VisualRebuild`.
- `RevisionEvidence/level2-visual-rescue-audit.txt`
- `REVISION_NIVEL2_Y_RV.md`

## Cómo probar en PC

1. Abrir `Assets/Scenes/Nivel2.unity` y entrar en Play.
2. Elegir **USAR COMPUTADOR**.
3. Confirmar línea visual despejada hacia roca/araña y revisar tiling/escala de vegetación.
4. Verificar el límite de 8 m.
5. Mirar la araña durante 30 s y comprobar HUD, progreso y transición a Nivel3.

## Cómo probar en RV

1. Cambiar Build Target a Android y conectar Quest por USB con ADB autorizado.
2. Ejecutar Project Validation de XR Plug-in Management/OpenXR.
3. Hacer un Build And Run de desarrollo para ARM64/IL2CPP.
4. Verificar tracking, cámara XR, mandos, ausencia de cámara PC simultánea y HUD legible.
5. Confirmar distancia de 8 m, mirada de 30 s y transición a Nivel3.
6. Revisar rendimiento y overdraw de helechos en el visor; reducir instancias solo si el profiler lo exige.

## Pendiente de prueba física

Sin gafas reales no se pueden validar runtime OpenXR del visor, ADB, tracking 6DoF, bindings reales, confort, escala estereoscópica, HUD, rendimiento térmico/GPU, foveated rendering ni instalación del APK. La configuración está bien encaminada, pero esas comprobaciones requieren Quest real.
