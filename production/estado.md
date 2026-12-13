# Estado del proyecto

Fuente única y corta del estado actual. La actualiza la sesión principal al integrar (`/integrar`). Los detalles están en los documentos enlazados: aquí solo hay punteros y cifras. Última actualización: **2026-12-13**.

## Dónde estamos
- **Fase:** producción de la Base, bajo la puerta parcial del 2026-12-02 (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`).
- **Foco (2026-12-11):** completar la base del juego: terreno, hidrología y caminos.
- **Historias:** 494: 249 hechas, 139 sin cerrar (137 implementadas y 2 en curso), 83 listas y 23 bloqueadas (contadas en las cabeceras de las historias en `main`; las sesiones vivas aún no están integradas). Último integrado: terraformación 012-2. `production/epics/indice.md` va por detrás (485 historias).
- **Del 2026-12-13, ya en `main`:** caminos 004 a 008 y 028; terraformación 007 a 012-2; hidrología 015, 016, 025, 040, 042 y 043; cámara 007 a 012, 014 y 021; montaje 029 y 030.
- **Plan en marcha:** `production/informes/plan-correccion-2026-12-12.md` (aprobado). En la épica `montaje` (ADR-0029), 4 historias hechas, 21 implementadas y 1 en curso (017); la raíz aún no monta el agua, los caminos ni la terraformación (montaje 018 a 020).
- **Soak:** sin línea base (permiso concedido el 2026-12-11; la crea montaje 017, en curso y pendiente de /story-done; se renueva solo con el visto bueno del usuario, D18). Las historias de `Simulation` se cierran sin soak.
- **Tests:** última batería completa anotada, 2026-12-13 (caminos 004): 7629 de Simulation y 1129 de Presentation en verde. Fallan a veces dos tests de tiempo con la batería cargada (TD-396 y TD-476) y alguno en worktrees (TD-189).
- **ADR:** 29 aprobados (0001 a 0029). Lista: `docs/40-decisiones/README.md`.
- **Manifiesto de control:** 2026-12-12 (`docs/20-arquitectura/manifiesto-de-control.md`).
- **Deuda técnica:** `production/informes/deuda-tecnica.md`: 480 entradas, 325 abiertas. Ninguna historia implementa aún `IWaterSettlingDay`: asignado a generación 021. El montaje resuelve TD-232, 266, 269, 273, 285, 287, 314, 345, 359, 378, 402 y 409.
- **Sin subir:** `main` va muy por delante de `origin/main`.

## En curso
- Sesiones vivas y reclamos: `powershell -NoProfile -File "C:\GameDev\The Grass\tools\reclamos.ps1" -Accion listar`.
- Al escribir esto: montaje 018 (r113), muros: pendiente y lado alto, D64 y D65 (r121) y caminos 009 y 012 (r122).

## Decisiones recientes
- `production/informes/decisiones-2026-12-12.md` (D1 a D22: agua, ADR-0029, terraformación antes de caminos, orillas del canal, marca propia de reloj, soak y carpetas autorizadas). Notas en ADR-0002, 0012, 0020 y 0029 aplicadas.
- Del 2026-12-13, en el mismo archivo: D33 a D46 (agua en GPU; la rejilla nunca se ve, también en las capas de información) y D47 a D65 (cadenas de historias, lámina mínima, proyecto `src/WaterGpu`, particiones y muros).
- Anteriores: `decisiones-2026-12-07.md` y `decisiones-2026-12-05.md`.

## Siguiente
1. Seguir la base: hidrología (agua en GPU: 029 → 029d → 029b → 029c), terraformación (012-3 hasta 014a) y caminos (009 en adelante).
2. Montaje 018 (agua), 019 (caminos) y 020 (terraformación) los conectan a la raíz.
3. Cerrar las 139 historias sin cerrar.

## Sin historia o sin decidir
- Falta la historia de canales (H2 de la revisión del agua; nota en ADR-0020).
- ADR corto del puente necesidades–recursos (bloquea montaje 012).
- Alcance de terraformación antes del primer camino: `[PREGUNTA: aplicada la recomendada: hasta 014a]`.

## Herramientas para agentes
- `tools/lanzar-sesion.ps1`: lanza una sesión sin ventana y apunta su coste en `production/informes/metricas/uso-de-sesiones.csv`.
- `tools/validar-docs.ps1`: cabeceras, enlaces, referencias ADR y TR, sin gastar un modelo.
- `tools/contexto-historia.ps1 <historia>`: qué leer para una historia (rutas y líneas), sin leer los documentos grandes enteros.
