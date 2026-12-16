# Estado del proyecto

Fuente única y corta del estado actual. La actualiza la sesión principal al integrar (`/integrar`). Los detalles están en los documentos enlazados: aquí solo hay punteros y cifras. Última actualización: **2026-12-16**.

## Dónde estamos
- **Fase:** producción de la Base, bajo la puerta parcial del 2026-12-02 (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`).
- **Foco (2026-12-11):** completar la base del juego: terreno, hidrología y caminos.
- **Historias:** 582: 467 hechas, 3 sin cerrar (render 016 y 017, y montaje 017 en curso), 69 listas (10 de ellas en la épica aplazada muros-editables), 36 bloqueadas y 7 partidas (`tools/contar-historias.ps1`, 2026-12-16). El 2026-12-16 se cerraron 218 en lote (`/story-done lote`, `tools/cerrar-lote.ps1`); regla y tope de 20 en `.claude/rules/sesiones.md`. Batería completa PASS: 10.371 (`production/informes/baterias/`). Por épica: `production/epics/indice.md`.
- **Del 2026-12-14, ya en `main`:**
  - Agua: solver de GPU (hidrología 029 a 029f y 041) montado en `Game`; el agua en la raíz (montaje 018), con la gemela multinúcleo y optimizada y la partida sin río (`SimCli --no-river`).
  - Caminos: 010a, 010b-1 a 010b-3 (`roads.build`), 016 (rejilla de rutas) y 017 (validación de la pasarela).
  - Terraformación: demoler, cancelar, encargos de un camino y muros que sujetan los dos lados (012b, 014a, 014c, 015, 028 y 029).
  - Sin programar: muros editables y apilados (027, 030 a 038), activación del agua solo hacia donde llega (hidrología 044) e interfaz de muros (épica `herramientas-de-trazado`).
- **Del 2026-12-15, ya en `main`:** la partida avanza desde `Game` sin bloquear (herramientas 007, bucle-y-hash 015, TD-484 resuelta); entrada de Godot (render 018) y cámara lejana (render 013); cierre de Godot sin caídas (hidrología 045, TD-514 y TD-515); terraformación 019-1 a 019-3 (lote de terrazas con taludes entre partes), 020 y 017; caminos 010c y 023. Batería completa: 10.028 en verde.
- **Del 2026-12-15 y 16, ya en `main`:** render 006a, 006b, 015a, 015b, 016 (Terrain3D 1.1.0), 017 (subida por fotograma, p99 1,99 ms), 024 (puente de la lámina del agua a una textura, 0,15 ms) y 025 (datos del agua dibujada); herramientas 012, 014a y 014b; hidrología 019 y 020; terraformación 013b, 013c, 016a, 016b-1 a 016b-3, 016c-1, 016c-2 (el cierre vacía los acopios pisados) y 026, con D120 a D124; caminos 019, 024b y 024c (la pasarela a nivel de regla: ninguna ruta la cruza aún, fichas 029a a 029g) y la corrección de CA-60 y de la regla 12 (D124). Las pruebas de tiempo ya no dependen del reloj (TD-476 y TD-516 resueltas). Batería completa: 10.176 en verde.
- **Del agua visible:** fichas 024, 025 y 026 de render (D123): plano con color y transparencia, sin olas ni reflejos. Falta la 026 (malla y sombreador), que espera a render 019. TD-485 (el solver calcula cada paso entero) se escribe como historia y se lanza tras la 026.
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
1. Para ver el valle: render 019 (escena del valle), 026 (agua), 020 (faldón) y 022 y 023 (caminos dibujados); herramientas 013, 015 a 018.
2. Para construir un camino: terraformación 025 y 022 (esperan a 014b), caminos 011, 018, 020, 021, 029a a 029e y la huella (`RoadFootprints`, historia propia); montaje 020 y 019 (pueden pedir partirse).
3. Reservas al vaciar un acopio (016c-3, en curso), antes de cablear `ClearingOfStores` en la raíz.
4. Muros: 030 a 035 y 038; las historias de humedad del suelo (019 a 023).
5. Soak y renovación de la línea base (D18, necesita tu visto bueno): cierra también montaje 017 (en curso).
6. Render 016 (media celda, corregida en el sombreador, D-media-celda) y 017 (p99 de subida con el mapa de 2.000, repetir con la máquina en reposo); render 019 con el p99.
7. Terraformación 013: la base de un afloramiento sobre roca cuenta como pared (D126); registrar `terraforming.release_ended_order` al cablear ADR-0029; nota en ADR-0013 D5 sobre psi (admin).

## Sin historia o sin decidir
- Bases de la interfaz (D114, prioridad): herramientas-de-trazado 007 a 021, sin permisos ni ADR pendientes (D115 y D117). Los caminos construidos se dibujan con render 022 y 023 (D116).
- Falta la historia de canales (H2 de la revisión del agua; nota en ADR-0020).
- ADR corto del puente necesidades–recursos (bloquea montaje 012).
- Requisito mínimo de tarjeta gráfica (D71).

## Herramientas para agentes
- `tools/lanzar-sesion.ps1`: lanza una sesión sin ventana y apunta su coste en `production/informes/metricas/uso-de-sesiones.csv`.
- `tools/validar-docs.ps1`: cabeceras, enlaces, referencias ADR y TR, sin gastar un modelo.
- `tools/contexto-historia.ps1 <historia>`: qué leer para una historia (rutas y líneas), sin leer los documentos grandes enteros.
