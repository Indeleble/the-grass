# Estado del proyecto

Fuente única y corta del estado actual. La actualiza la sesión principal al integrar (`/integrar`). Los detalles están en los documentos enlazados: aquí solo hay punteros y cifras. Última actualización: **2026-12-13**.

## Dónde estamos
- **Fase:** producción de la Base, bajo la puerta parcial del 2026-12-02 (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`).
- **Foco (2026-12-11):** completar la base del juego: terreno, hidrología y caminos.
- **Historias:** 485: 249 hechas, 109 sin cerrar (107 implementadas y 2 en curso), 105 listas y 22 bloqueadas (contadas en `main`; las sesiones vivas aún no están integradas). Último integrado: hidrología 015, terraformación 007 y caminos 004. Tabla por épica: `production/epics/indice.md`.
- **Plan en marcha:** `production/informes/plan-correccion-2026-12-12.md` (aprobado). En la épica `montaje` (ADR-0029), 19 historias implementadas y 1 en curso (017) sin cerrar; la raíz aún no monta el agua, los caminos ni la terraformación (montaje 018 a 020).
- **Soak:** sin línea base (permiso concedido el 2026-12-11; la crea montaje 017, en curso y pendiente de /story-done; se renueva solo con el visto bueno del usuario, D18). Las historias de `Simulation` se cierran sin soak.
- **Tests:** última batería completa anotada, 2026-12-13 (caminos 004): 7629 de Simulation y 1129 de Presentation en verde. Fallan a veces dos tests de tiempo con la batería cargada (TD-396 y el del validador de patrones) y alguno en worktrees (TD-189).
- **ADR:** 29 aprobados (0001 a 0029). Lista: `docs/40-decisiones/README.md`.
- **Manifiesto de control:** 2026-12-12 (`docs/20-arquitectura/manifiesto-de-control.md`).
- **Deuda técnica:** `production/informes/deuda-tecnica.md`: 473 entradas, 320 abiertas. Antes del evaluador o de la malla de caminos: TD-204, TD-245 y TD-305 (geometría 018 y 019, ya implementadas). Ninguna historia implementa aún `IWaterSettlingDay`: asignado a generación 021. El montaje resuelve TD-232, 266, 269, 273, 285, 287, 314, 345, 359, 378, 402 y 409.
- **Sin subir:** `main` va muy por delante de `origin/main`.

## En curso
- Sesiones vivas y reclamos: `powershell -NoProfile -File "C:\GameDev\The Grass\tools\reclamos.ps1" -Accion listar`.

## Decisiones recientes
- `production/informes/decisiones-2026-12-12.md` (D1 a D22: agua, ADR-0029, terraformación antes de caminos, orillas del canal, marca propia de reloj, soak y carpetas autorizadas). Notas en ADR-0002, 0012, 0020 y 0029 aplicadas.
- Del 2026-12-13, en el mismo archivo: D33 a D46 (agua en GPU; la rejilla nunca se ve, también en las capas de información).
- Anteriores: `decisiones-2026-12-07.md` y `decisiones-2026-12-05.md`.

## Siguiente
1. Seguir la base: hidrología (016 en adelante), terraformación (008 hasta 014a) y caminos (005 en adelante).
2. Montaje 018 (agua), 019 (caminos) y 020 (terraformación) los conectan a la raíz; 014 y 015 quedan listas.
3. Cerrar las 109 historias sin cerrar.
4. Agua en GPU, en este orden: hidrología 040 → 043 → 042 → 029 → 029d → 029b → 029c.

## Sin historia o sin decidir
- Falta la historia de canales (H2 de la revisión del agua; nota en ADR-0020).
- ADR corto del puente necesidades–recursos (bloquea montaje 012).
- Alcance de terraformación antes del primer camino: `[PREGUNTA: aplicada la recomendada: hasta 014a]`.

## Herramientas para agentes
- `tools/lanzar-sesion.ps1`: lanza una sesión sin ventana y apunta su coste en `production/informes/metricas/uso-de-sesiones.csv`.
- `tools/validar-docs.ps1`: cabeceras, enlaces, referencias ADR y TR, sin gastar un modelo.
- `tools/contexto-historia.ps1 <historia>`: qué leer para una historia (rutas y líneas), sin leer los documentos grandes enteros.
