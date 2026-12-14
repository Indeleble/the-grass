# Estado del proyecto

Fuente única y corta del estado actual. La actualiza la sesión principal al integrar (`/integrar`). Los detalles están en los documentos enlazados: aquí solo hay punteros y cifras. Última actualización: **2026-12-14**.

## Dónde estamos
- **Fase:** producción de la Base, bajo la puerta parcial del 2026-12-02 (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`).
- **Foco (2026-12-11):** completar la base del juego: terreno, hidrología y caminos.
- **Historias:** 533: 249 hechas, 171 sin cerrar (169 implementadas y 2 en curso), 75 listas, 35 bloqueadas y 3 partidas (contadas en las cabeceras el 2026-12-14). Por épica: `production/epics/indice.md`.
- **Del 2026-12-14, ya en `main`:**
  - Agua: solver de GPU (hidrología 029 a 029f y 041) montado en `Game`; el agua en la raíz (montaje 018), con la gemela multinúcleo y optimizada y la partida sin río (`SimCli --no-river`).
  - Caminos: 010a, 010b-1 a 010b-3 (`roads.build`), 016 (rejilla de rutas) y 017 (validación de la pasarela).
  - Terraformación: demoler, cancelar, encargos de un camino y muros que sujetan los dos lados (012b, 014a, 014c, 015, 028 y 029).
  - Sin programar: muros editables y apilados (027, 030 a 038), activación del agua solo hacia donde llega (hidrología 044) e interfaz de muros (épica `herramientas-de-trazado`).
- **Plan en marcha:** `production/informes/plan-correccion-2026-12-12.md` (aprobado). La raíz (ADR-0029) monta ya el agua; faltan los caminos y la terraformación (montaje 019 y 020).
- **Soak:** la línea base la crea montaje 017 (en curso, pendiente de /story-done); se renueva solo con el visto bueno del usuario (D18).
- **Tests:** la batería completa la pasa la principal al integrar (D112 acortó la prueba del hash por paso y arregló los dos fallos por el grupo de hilos). Fallan a veces dos tests de tiempo con la batería cargada (TD-396 y TD-476) y alguno en worktrees (TD-189).
- **ADR:** 29 aprobados (0001 a 0029). Lista: `docs/40-decisiones/README.md`.
- **Manifiesto de control:** `docs/20-arquitectura/manifiesto-de-control.md`.
- **Deuda técnica:** `production/informes/deuda-tecnica.md`.
- **Sin subir:** `main` va muy por delante de `origin/main`.

## En curso
- Sesiones vivas y reclamos: `powershell -NoProfile -File "C:\GameDev\The Grass\tools\reclamos.ps1" -Accion listar`.

## Decisiones recientes
- `production/informes/decisiones-2026-12-12.md`: D66 a D112 son del 2026-12-13 y 14 (agua en GPU y en `Game`, muros libres, editables y apilados, pipeta de cota, pasarela como tipo de camino, activar el agua solo hacia donde llega).
- Anteriores: en el mismo archivo, D1 a D65; `decisiones-2026-12-07.md` y `decisiones-2026-12-05.md`.

## Siguiente
1. Hidrología 044 (activación del agua) y las historias de humedad del suelo (019 a 023).
2. Muros: 027 → 036 y 037 → 030 a 035 y 038.
3. Montaje 019 (caminos) y 020 (terraformación).
4. Cerrar las 171 historias sin cerrar.

## Sin historia o sin decidir
- Bases de la interfaz (D114, prioridad): escritas el 2026-12-14 como herramientas-de-trazado 007 a 021. Falta un ADR para la 021 (consulta de la simulación en la ficha), el permiso de `src/Game/Tools/` y una historia de dibujo de los caminos construidos (render).
- Falta la historia de canales (H2 de la revisión del agua; nota en ADR-0020).
- ADR corto del puente necesidades–recursos (bloquea montaje 012).
- Requisito mínimo de tarjeta gráfica (D71).

## Herramientas para agentes
- `tools/lanzar-sesion.ps1`: lanza una sesión sin ventana y apunta su coste en `production/informes/metricas/uso-de-sesiones.csv`.
- `tools/validar-docs.ps1`: cabeceras, enlaces, referencias ADR y TR, sin gastar un modelo.
- `tools/contexto-historia.ps1 <historia>`: qué leer para una historia (rutas y líneas), sin leer los documentos grandes enteros.
