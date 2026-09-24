# Revisión Nivel 2 — reemplazo de árboles

Fecha: 2026-09-24

## Alcance realizado

- Escena modificada: `Assets/Scenes/Nivel2.unity`.
- Entorno activo: `NP_ENV_NIVEL2_PARQUE_GRANDE_FINAL`.
- Paquete importado localizado en: `Assets/Realistic Tree`.
- Carpeta de prefabs usada: `Assets/Realistic Tree/Prefabs/URP`.
- Se añadieron **26 árboles realistas** bajo `NP_ENV_NIVEL2_PARQUE_GRANDE_FINAL/09_ARBOLES_REALISTAS`.
- Se distribuyeron de forma irregular en laterales, perímetro, fondo y esquinas delanteras. El corredor central entre jugador, roca y araña quedó libre.
- Se aplicaron variaciones de rotación y escala.
- Las 26 instancias conservaron su vínculo con el prefab y su `LODGroup`.
- Para reducir carga en Quest, se desactivaron las partículas de hojas, se desactivaron colliders del decorado y solo una fracción de los árboles proyecta sombras.

## Prefabs usados

1. `Assets/Realistic Tree/Prefabs/URP/Birch/Birch 2.prefab`
2. `Assets/Realistic Tree/Prefabs/URP/Birch/Birch 7.prefab`
3. `Assets/Realistic Tree/Prefabs/URP/Ash/Ash 3.prefab`
4. `Assets/Realistic Tree/Prefabs/URP/Ash/Ash 6.prefab`
5. `Assets/Realistic Tree/Prefabs/URP/Spruce/Spruce 4.prefab`
6. `Assets/Realistic Tree/Prefabs/URP/Spruce/Spruce 8.prefab`
7. `Assets/Realistic Tree/Prefabs/URP/Chestnut/Chestnut 2.prefab`
8. `Assets/Realistic Tree/Prefabs/URP/Chestnut/Chestnut 5.prefab`

## Jerarquía ambiental final

| Objeto bajo `NP_ENV_NIVEL2_PARQUE_GRANDE_FINAL` | Estado |
|---|---:|
| `01_TERRENO_Y_CAMINOS` | Activo |
| `02_ARBOLES` | **Inactivo** |
| `03_ARBUSTOS_FLORES` | Activo |
| `04_ROCAS` | Activo |
| `05_BANCAS_Y_MOBILIARIO` | Inactivo; ya se encontraba así antes de esta tarea |
| `06_CERCAS` | Activo |
| `07_ILUMINACION` | Activo |
| `08_ZONA_EXPOSICION` | Activo |
| `09_RESCATE_VISUAL_REALISTA` | Activo |
| `09_ARBOLES_REALISTAS` | **Activo, 26 hijos** |

El grupo low-poly anterior `NP_ENV_NIVEL2_PARQUE_GRANDE_FINAL/02_ARBOLES` quedó desactivado y no se eliminó.

## Lógica protegida verificada

- Araña principal activa y sin mover: `NP_WolfSpider_Nivel2_Static`, posición mundial `(0.2737, 0.7293, 9.9564)`.
- Roca principal activa y sin mover: `Roca_Realista`, posición mundial `(0.3000, 0.0000, 10.1015)`.
- Spawn/jugador PC conservado.
- Distancia segura conservada en **8 m** y con la misma araña como objetivo.
- Temporizador/mirada estable conservado en **30 s**.
- Selector PC/RV conserva sus referencias críticas.
- Nivel 3 continúa habilitado para la transición.
- HUD y scripts de jugabilidad no se modificaron.
- XR, OpenXR y Build Settings no se modificaron durante esta intervención.
- Nivel 1, Nivel 3, Nivel 4 y Nivel 5 no se modificaron.

## Verificación técnica

- Auditoría final: **correcta**.
- Árboles nuevos: **26**.
- Árboles con `LODGroup`: **26/26**.
- Instancias vinculadas a prefab: **26/26**.
- Partículas activas en árboles nuevos: **0**.
- Colliders activos en árboles nuevos: **0**.
- Missing Scripts en Nivel 2: **0**.
- Compilación C#: **sin errores**.
- Unity finalizó en batchmode con código de retorno 0.

Registros de verificación:

- `Logs/Level2-TreeReplacement-Apply.log`
- `Logs/Level2-TreeReplacement-AuditFinal.log`
- `Logs/Level2-TreeReplacement-Compile.log`

## Archivos creados o modificados por esta intervención

- `Assets/Scenes/Nivel2.unity`
- `Assets/NeuroPhobia_Level2_ParkFinal/Editor/Level2RealisticTreeReplacement2026.cs`
- `Assets/NeuroPhobia_Level2_ParkFinal/Editor/Level2RealisticTreeReplacement2026.cs.meta` generado por Unity
- `REVISION_NIVEL2_REEMPLAZO_ARBOLES.md`

La herramienta añadida es solo de Editor y exclusiva de Nivel 2; no participa en la ejecución del juego.
