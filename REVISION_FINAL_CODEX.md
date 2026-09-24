# REVISION_FINAL_CODEX

## Alcance de esta sesión

Bloque 1 בלבד: Quest, OpenXR, selección PC/RV y builds locales. No se modificaron escenas Nivel1–Nivel5 en esta sesión ni se procesaron capturas.

## Estado heredado y terminado

- Rama: `fix/revision-final-unity`.
- Unity detectado: 6000.3.7f1. El requisito original menciona Unity 2022.3 LTS; no se hizo downgrade.
- Standalone/Windows: `InitManagerOnStart=0`, `AutomaticLoading=0`, `AutomaticRunning=0`. El PC no inicia OpenXR automáticamente; el selector PC/RV se conserva.
- Android/Quest: `InitManagerOnStart=1`, `AutomaticLoading=1`, `AutomaticRunning=1`, loader OpenXR configurado. El selector evita reinicializar si ya existe `activeLoader`; en Android se solicita RV al arrancar. Se activan XR Origin, cámara XR y un único AudioListener.
- Meta Quest Support Android y Meta Quest Touch Plus/Touch Pro profiles están activos en OpenXR. Oculus Quest Support antiguo aparece desactivado porque el feature moderno Meta Quest Support está activo.
- Android: ARM64 (`AndroidTargetArchitectures: 2`), IL2CPP (`scriptingBackend Android: 1`), Vulkan como API configurada por el script de editor, Input System activo (`activeInputHandler: 2`).
- JDK, SDK y NDK de Unity están instalados en `Editor/Data/PlaybackEngines/AndroidPlayer`; no faltó ningún componente de Android Build Support.

## Builds y pruebas

- Build Windows posterior al último ajuste del HUD: `Succeeded`, 0 errores, 1 warning, 340159067 bytes.
- Build Android posterior al último ajuste del HUD: `Succeeded`, 0 errores, 4 warnings, 1282327622 bytes. APK: `Builds/Android/NeuroPhobia.apk`.
- EditMode anterior: 11/11 pasadas.
- PlayMode smoke anterior: 7/7 pasadas.
- Pruebas específicas HUD: la primera ejecución fue 3/4; el fallo restante pertenecía a la prueba que cambiaba directamente una propiedad privada para simular PC. El test fue corregido para usar el flujo público `ShowSelector` → `SelectComputer`; la última ejecución necesitó corregir escapes literales del archivo de test y no se repitió después de esa corrección. El runtime `FinalReviewCanvas` ya está incluido en las builds exitosas.
- XR Device Simulator no valida hardware Quest ni inicializa un OpenXR runtime real en batchmode. La validación física de Quest 3 sigue pendiente.

## Mensaje Bee

`Library/Bee/1900b0aP.dag couldn't be loaded` fue un fallo del grafo incremental temporal de Bee. El propio log continuó regenerando el DAG, terminó con `Tundra build success` y la build cerró con `Build Finished, Result: Success`. No fue un error real de compilación.

## Archivos modificados en este bloque

- `Assets/XR/XRGeneralSettingsPerBuildTarget.asset`
- `ProjectSettings/ProjectSettings.asset`
- `Assets/NeuroPhobia_PlayerFix/Scripts/Runtime/NeuroPhobiaControlModeSelector.cs`
- `Assets/Scripts/UI/FinalReviewCanvas.cs`
- `Assets/Scripts/Control/FinalReviewInput.cs`
- `Assets/Scripts/Control/FinalReviewSceneServices.cs`
- `Assets/Tests/PlayMode/FinalReviewHudTests.cs`
- Logs y evidencias en `RevisionEvidence/`

## Pendiente de este bloque

- Instalar la APK en Meta Quest 3 y confirmar físicamente loader OpenXR, render estéreo, cámara XR, tracking, AudioListener y botones RV.
- Repetir la prueba final de `FinalReviewHudTests` después de la corrección del archivo de test.
- Revisar los 4 warnings Android y el warning TMP obsoleto cuando se haga la limpieza de warnings.
- No hacer commit, merge ni push todavía.
## Bloque Nivel1 y Nivel2 (revisión dirigida)

Fecha: 2026-09-20. Se modificaron únicamente las escenas `Assets/Scenes/Nivel1.unity` y `Assets/Scenes/Nivel2.unity` mediante scripts de editor de Unity; no se tocó XR/OpenXR, configuración de builds ni Nivel3-Nivel5.

### Nivel1

- Se conservaron las seis superficies del consultorio y se añadieron cuatro refuerzos verticales en las esquinas (`Esquina_Cierre_0..3`) para cerrar visualmente posibles huecos desde ángulos oblicuos.
- Los refuerzos tienen `BoxCollider` y flags estáticos. Se añadieron colliders de caja a muebles grandes que no tenían collider; el `CharacterController` del jugador quedó normalizado a altura 1.8 m, radio 0.25 m y centro Y 0.9 m.
- La mecánica existente de gaze, respiración y transición a Nivel2 se dejó intacta. El HUD PC/RV existente de `FinalReviewCanvas` no se modificó en este bloque.
- La comprobación de escena confirma 10 colliders en el cierre y una sola cámara/AudioListener activos. La ausencia de filtraciones visuales debe confirmarse con revisión visual posterior.

### Nivel2

- Se conserva el bosque/jardín completo y `Roca_Realista`. La araña `NP_WolfSpider_Nivel2_Static` se alinea con el centro superior de la roca; su posición auditada queda aproximadamente en `(0.27, 0.73, 9.96)`, es decir, a unos 10 m del inicio.
- La araña queda inmóvil: `Animator` desactivado, `useAnimator=0`, amplitudes vertical y de rotación en cero. El mismo objeto se asigna al gaze y al límite de distancia.
- El límite se mantiene en 8 m y el gaze continuo en 30 s; no se cambió la lógica de reinicio/mejor intento ni la transición a Nivel3.
- Se añadió collider de caja a `Roca_Realista` y se desactivó vegetación que invadía el entorno inmediato de la roca. No se encontraron candidatos de agua activos en la escena; los nombres candidatos detectados fueron desactivados por el script de editor.
- No se generó vegetación dinámicamente.

### Verificación de este bloque

- `RevisionEvidence/level12-audit.txt`: escenas guardadas, roca y araña presentes, referencias de gaze/distancia coherentes, cierre Nivel1 con cuatro esquinas y colliders.
- `Logs/Level12-Apply.log`: aplicación de cambios mediante API de editor completada con código de salida 0.
- No aparecen errores C# en el log de aplicación. Permanecen únicamente dos warnings preexistentes de API obsoleta de TextMesh Pro (`enableWordWrapping`) en `Level1SequentialGazeInstaller.cs`.
- No se ejecutó una build completa, conforme a la instrucción de este bloque.

### Archivos añadidos/modificados en este bloque

- `Assets/Scenes/Nivel1.unity`
- `Assets/Scenes/Nivel2.unity`
- `Assets/Editor/Level12Apply.cs` y su `.meta`
- `Assets/Editor/Level12Review.cs` y su `.meta`
- `Assets/Editor/Level12Details.cs` y su `.meta`
- `RevisionEvidence/level12-audit.txt`
- `Logs/Level12-Apply.log`

Pendiente: revisión visual manual de Nivel1 desde esquinas y techo, visibilidad de roca/araña desde el inicio, coherencia visual de vegetación y comprobación física de colisiones en Play Mode.
## Bloque Nivel3 (revisión dirigida)

Fecha: 2026-09-21. Se modificó únicamente `Assets/Scenes/Nivel3.unity` y se añadieron herramientas de auditoría/editor para este nivel. No se tocaron Nivel1, Nivel2, Nivel4, Nivel5, XR, Player Settings ni builds.

- Se conservaron el sótano, sus paredes, tuberías, barriles, cajas, estantería y lámparas. Se desactivaron residuos de decoración `Mega`, tuberías de techo, marcas y advertencias que estaban fuera del volumen jugable; no se eliminaron assets.
- Se añadieron `BoxCollider` ligeros a paredes, columnas/pilares y props grandes sin collider. El `CharacterController` del jugador quedó en altura 1.8 m, radio 0.25 m y centro Y 0.9 m.
- La escena queda con una araña principal (`NP_WolfSpider_Nivel3_Patrol`) y dos estímulos visuales estáticos (`Arana_Estimulo_1`, `Arana_Estimulo_2`), total objetivo tres. Los estímulos no tienen lógica, Animator ni collider.
- La patrulla principal usa `Level3SpiderPatrolV2`, velocidad 0.13 y ruta corta A=(-2.20,0.18,5.00), B=(-0.80,0.18,5.00), con límites de seguridad. El modelo se alineó con el transform que patrulla para evitar desplazamientos visuales.
- `FinalBasementCheckpoints` y `Level3AdaptiveCalmV2` apuntan a la misma araña principal. CP1 conserva distancia horizontal de 3 m y CP2 de 1 m. La pausa, overlay de respiración y reanudación adaptativa se conservaron.
- La auditoría final registra una cámara y un AudioListener activos, siete luces activas, cero Missing Scripts y referencias coherentes. No se ejecutó build completa.

Evidencia: `RevisionEvidence/level3-audit.txt`, `Logs/Level3-Apply2.log`, `Logs/Level3-Audit-Final3.log`.

Pendiente: revisión visual manual de objetos suspendidos o atravesados desde todos los ángulos y prueba Play Mode de colisiones y accesibilidad de ambos checkpoints.
## Bloque Nivel4 (revisión dirigida)

Fecha: 2026-09-21. Se modificó únicamente `Assets/Scenes/Nivel4.unity` y el runtime de la sesión de terrario; no se tocaron Nivel1, Nivel2, Nivel3, Nivel5, XR, Player Settings ni builds.

- Se activó y conservó `Old House scene` con sus suelos y decoración. No se reemplazó la casa. Se desactivó solamente la carcasa de laboratorio superpuesta (Piso, Techo, Paredes y luces) para que la ambientación doméstica siga siendo dominante.
- Se añadieron BoxCollider ligeros a arquitectura y muebles grandes activos. El terrario conserva base, marcos, cristales, tapa, bisagra y botón de apertura con colliders.
- `FinalTerrariumSession` queda como flujo funcional: observación inicial, apertura mediante clic/gatillo mirando el botón y contacto controlado. La araña se mueve suavemente hacia la mano XR o el target virtual PC y el contacto continuo requerido es 10 s.
- Se dejó una sola araña visual activa dentro del terrario, con Animator y material existentes; las variantes duplicadas y la araña/patrulla antiguas quedaron inactivas.
- El HUD activo muestra `NIVEL 4 · INTERACCIÓN CONTROLADA`, instrucciones por fase, `Contacto: X.X / 10 s` y el mensaje final. Los orbes y el controlador de exposición anterior están desactivados solo en Nivel4.
- La auditoría final registra una cámara, un AudioListener, dos luces, 85 colliders y cero Missing Scripts. La transición a Nivel5 permanece en `FinalTerrariumSession`.

Evidencia: `RevisionEvidence/level4-audit.txt`, `Logs/Level4-Apply2.log`, `Logs/Level4-Audit-Final2.log`.

Pendiente: revisión visual manual de integración casa/terrario, materiales y colisiones; prueba Play Mode de apertura/contacto en PC y RV.

## Bloque Nivel5 (auditoría inicial; implementación pendiente)

Fecha: 2026-09-23. Se realizó lectura estática de Nivel5 y de sus sistemas existentes. No se modificó la escena ni scripts en este bloque; no se repitieron auditorías de niveles anteriores ni se ejecutaron builds, commit o push.

- Se identificó `NP_Apartamento_Final` activo con sala/cocina, habitación y baño; conviene conservarlo. La fábrica y las mecánicas antiguas están bajo raíces inactivas.
- Existen `TaskManager`, las cuatro tareas solicitadas, cinco arañas precolocadas y `SpawnManager`, que activa entre una y cinco según `PhobiaGrade`, sin generación continua.
- El movimiento ya cuenta con `FinalSpiderObstacleGuard`; sus colisiones y apoyos necesitan verificación en Unity.
- El flujo existente guarda `SessionReport` localmente independientemente del backend. No registra explícitamente la cantidad de arañas activas.
- El título del HUD se impone desde código; el HUD no muestra progreso parcial de ventana. El estado `SESSION_END` no detiene por sí solo el controlador PC ni el movimiento de arañas.
- Se solicitó aclaración de alcance para permitir cambios mínimos en scripts exclusivos de Nivel5 y herramientas de auditoría, ya que esos requisitos no se resuelven editando solamente la escena. Respuesta pendiente.

Evidencia: `RevisionEvidence/level5-audit.txt` (inicial y parcial).

Pendiente registrado antes del reinicio: auditoría de geometría en Unity, implementación autorizada, comprobación de compilación, Missing Scripts, referencias, pruebas funcionales y revisión visual. Este estado queda actualizado por la recuperación siguiente.

## Nivel5: recuperación y finalización tras reinicio

Fecha: 2026-09-23. Se leyeron ambos informes, git status y git diff --stat antes de continuar. Los scripts de implementación y verificación ya existían; el log Level5-Apply.log terminaba en un crash nativo de Unity/Burst sin evidencia de aplicación completada. Se conservaron todos los cambios heredados.

- Se ejecutó la herramienta existente Level5Implementation.Apply únicamente sobre Nivel5: panel HUD ampliado, título `NIVEL 5 · ACTIVIDADES COTIDIANAS`, cuatro tareas y progreso `Ventana: 0.0 / 5 s`; colliders de mesa y cama ajustados a sus coordenadas locales, apoyo de las cinco arañas y radio de la primera ruta ajustados.
- Se conservó la implementación recuperada de lámpara, puerta, nevera y observación continua de ventana durante 5 segundos; completar las cuatro tareas termina la sesión, detiene controlador PC, tareas, métricas y movimiento/animación de arañas. El código también desactiva proveedores de locomoción XR del jugador, sin modificar OpenXR.
- SpawnManager activa 1–5 arañas según PhobiaGrade. El campo aditivo `SessionReport.activeSpiderCount` se llena desde Nivel5 y se serializa en el JSON local; los JSON antiguos sin campo se deserializan con 0.
- Unity 6000.3.7f1 completó compilación y aplicación con salida 0, sin errores C#. Cero Missing Scripts en Nivel5 y referencias críticas válidas. Persisten dos warnings CS0618 preexistentes de TMP en Level1SequentialGazeInstaller, que no se modificó.
- La primera prueba falló porque su rayo horizontal al interruptor atravesaba la lámpara de pie. Se corrigió solo el test para observar en diagonal desde altura 1.6 m; se mantuvo la validación de obstáculos y alcance real de 3 m.
- La segunda ejecución Play Mode pasó 152 comprobaciones para grados 1–5: interacción y respuesta visual de lámpara/puerta/nevera, ventana parcial y reinicio, fin 4/4, parada PC/arañas, título y ajuste del texto final, JSON con backend inaccesible, compatibilidad antigua y botón de regreso a MainMenu.

Evidencia: `Logs/Level5-Recovery-Apply.log`, `Logs/Level5-Recovery-Runtime2.log`, `RevisionEvidence/level5-geometry-verification.txt`, `RevisionEvidence/level5-runtime-tests.txt` y `RevisionEvidence/level5-runtime-grade1.json` hasta `grade5.json`.

Alcance de esta recuperación: escena Nivel5, corrección de su prueba de editor y estos informes/evidencias. Sin modificaciones intencionales a Nivel1–4, OpenXR ni Player Settings; sin reset, checkout, commit, push ni builds completas. Se usó `-burst-disable-compilation` solo como argumento de los procesos de verificación para evitar el crash previo, sin cambiar la configuración del proyecto.

Límites: las pruebas automatizadas invocan las interacciones y el botón por código y comprueban raycasts; no sustituyen una partida manual con clic/gatillo. Los colliders y 64 muestras de ruta por araña están comprobados, pero queda pendiente revisión visual de materiales, accesibilidad/collisiones durante una partida y validación física RV. Las pruebas se ejecutaron en batchmode con `-nographics`.
