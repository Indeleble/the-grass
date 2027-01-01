# Historial del estado del proyecto

Copia íntegra de `production/estado.md` tal como estaba el 2027-01-01, antes de reducirlo a una página (AI-13). Es historial: sus cifras, colas y «siguientes» no están vigentes. El estado actual está en `production/estado.md`.

---

# Estado del proyecto

Fuente única y corta del estado actual. La actualiza la sesión principal al integrar (`/integrar`). Los detalles están en los documentos enlazados: aquí solo hay punteros y cifras. Última actualización: **2026-12-26**.

## Dónde estamos
- **2027-01-01:** 852 hechas, **27 sin cerrar** (tope 20). Cerradas en lote 36 de obras hidráulicas con el sí del usuario (`baterias/2027-01-01-bateria-b.md`); quedan 13 de obras con captura o medida pendiente. Auditorías de calidad e integral hechas; `main` en GitHub tras cada batería verde. Siguiente: cerrar lógica de terraformación, capturas, medidas de calidad 2-5, montaje 049.
- **2026-12-30:** 816 hechas, **5 sin cerrar** (obras 017a sin revisión anotada, vegetación 032b por la hierba en grava y otras 3), 108 listas, 132 bloqueadas. Cerradas en lote 75 con el sí del usuario, con `baterias/2026-12-30-bateria-b.md`; las visibles, sin verlas. Lista para revisar jugando: pasarelas, caminos en curva, muro y presa, acequias, zanjas, sombras y hierba. Siguiente: demoler muro (herramientas 157) y rehacer el degradado de la hierba.
- **2026-12-27:** 741 hechas, **0 sin cerrar**, 109 listas, 139 bloqueadas. Cerradas en lote 20 de `herramientas-de-trazado` (085 a 152 y 068b/d), con `baterias/2026-12-27-bateria-e.md`.
- **Fase:** producción de la Base, bajo la puerta parcial del 2026-12-02 (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`).
- **Foco (2026-12-11):** completar la base del juego: terreno, hidrología y caminos.
- **2026-12-26 (noche):** 698 hechas, **0 sin cerrar**, 126 listas, 145 bloqueadas (las visuales, aprobadas sin revisar cada captura: faltan las pruebas manuales del usuario). Batería completa PASS en 25,4 min (`2026-12-26-bateria-b.md`). Integradas hoy además: textos 028-028c, herramientas 041, 041c, 079b-5, 131, 139, 146, terraformación 045b y 049, rejilla 014 y tests más rápidos. Tiempos: `production/informes/revisiones/tiempos-2026-12-26.md` (medidas en curso).
- **Cierre del 2026-12-26:** 999 historias: 595 hechas, 76 sin cerrar (implementadas), 135 listas, 141 bloqueadas y 47 partidas (`tools/contar-historias.ps1`). 22 cerradas hoy con el sí del usuario; quedan por cerrar tras integrar r847 las herramientas 055b, 088b3 y 104, y tras el soak vegetación 028 y 029. Plan para el resto: `production/informes/revisiones/triaje-cierre-2026-12-26.md`.
- **Historias (foto antigua):** 621: 468 hechas, 4 sin cerrar (render 016, 017, 027 y 028a), 78 listas (10 en muros-editables y 8 en pasarelas, aplazadas), 48 bloqueadas y 23 partidas (`tools/contar-historias.ps1`, 2026-12-16, tras partir muchas fichas). Soak del 2026-12-16 PASS WITH CONCERNS y línea base renovada con el agua montada (`production/informes/soak/soak-s1-d30-2026-12-16.md`). El 2026-12-16 se cerraron 218 en lote (`/story-done lote`, `tools/cerrar-lote.ps1`); regla y tope de 20 en `.claude/rules/sesiones.md`. Batería completa PASS: 10.371 (`production/informes/baterias/`). Por épica: `production/epics/indice.md`.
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
> **Para la sesión que organiza (nota del 2026-12-17):** el usuario cambió la cola (D129) en otra sesión, que **no ha lanzado nada ni va a lanzar**. Qué se lanza, cuándo y en qué parejas lo organizas tú. Te encuentras:
> - La cola nueva, justo debajo. Manda sobre el orden de los puntos 1 a 4.
> - Dos fichas nuevas sin revisar por `/story-readiness`: herramientas 026 y 027. Archivos contados antes de existir `ValleyView.cs` (lo crea render 019a): recontar al desbloquearlas.
> - Generación 021: revisar y reescribir la ficha antes de lanzarla, con la nota D60 que ya lleva.
> - Lo que frena el paso a es remedir el p99 de render 017, que pide la máquina en reposo.
> - Obra al instante: ya lo hace el modo de validación (`ValidationModeExecutor`, caminos 010c); no hace falta historia. Montaje 019b sigue haciendo falta para que alguien llame a `RoadWorkProgress.Advance`.
> - Posible desfase: `GameSession` ya monta `SessionTerraforming`, pero la épica de montaje da la 020b por bloqueada. Conciliar antes de lanzar esa rama.
> - Los cambios de esta nota y de D129 (estado, decisiones, épica de herramientas, fichas herramientas 026 y 027, ficha de generación 021) están **sin commit en `main`**.

**Primer hito visible (D129, 2026-12-17): agua y tiempo.** Valle con río, pausa y velocidades, caminos trazables que se construyen al instante. MVP sin colonos. Orden:
- a. Remedir el p99 de render 017 → render 019a → 019b (valle en pantalla con cámara).
- b. Tras 019b: render 026 (dibujar el agua) y herramientas 026 → 027 (pausa, velocidades y reloj).
- c. En paralelo: generación 021 (empezar con el río lleno). Figura bloqueada por un motivo caducado: **revisar la ficha contra el código antes de lanzarla**.
- d. En paralelo: la ruta hacia un camino construido (punto 1) y las ★ de `herramientas-de-trazado` hasta 018b-2 y render 023.
- Se retrasa hasta después del hito: ficha de consulta (herramientas 019 a 021), hidrología que no haga falta para ver correr el río, menú, semilla, guardar y cargar, cancelar y demoler desde la interfaz.

Épicas aplazadas el 2026-12-16 (no se lanzan hasta el primer hito visible): `muros-editables` (030-1 a 038) y `pasarelas` (018, 029a a 029g, 010d). Terraformación y caminos, congeladas.
1. Ruta hacia un camino construido (fichas partidas el 2026-12-16): ola 1 en paralelo, terraformación 022a y 022b, caminos 021a, montaje 019p; montaje 020a en serie por `Session/`; luego 020b, 019a y 019b (renuevan línea base con OK). Fuera de la ruta: caminos 021b y 020, montaje 019c, caminos 022, terraformación 023.
2. Ruta hacia ver el valle: render 027 y 028a hechas; falta remedir el p99 de la 017 con la máquina en reposo (criterio previo de la 019a), 019a/019b/019c, 028b, 020, 022 y 023 (herramientas 013a → 013b y 015 → 016, 017 → 018). Capturas de render 027 por revisar (`production/informes/capturas/2026-12-16-render-027-*`).
3. Hidrología (se hace entera, pero **detrás del hito de D129**; fichas partidas el 2026-12-16): en paralelo, 021, 022, 023, 024, 026 y 028; después 032a → 032b, 033a/b, 034a/b, 035 a 039 y 046 tras render 026.
4. Terraformación 039 (D126, afloramiento sobre roca como pared y fuga de `GiveUpBattersOver`); registrar `terraforming.release_ended_order` al cablear ADR-0029.

## Sin historia o sin decidir
- Bases de la interfaz (D114, prioridad): herramientas-de-trazado 007 a 021, sin permisos ni ADR pendientes (D115 y D117). Los caminos construidos se dibujan con render 022 y 023 (D116).
- Falta la historia de canales (H2 de la revisión del agua; nota en ADR-0020).
- ADR corto del puente necesidades–recursos (bloquea montaje 012).
- Requisito mínimo de tarjeta gráfica (D71).

## Herramientas para agentes
- `tools/lanzar-sesion.ps1`: lanza una sesión sin ventana y apunta su coste en `production/informes/metricas/uso-de-sesiones.csv`.
- `tools/validar-docs.ps1`: cabeceras, enlaces, referencias ADR y TR, sin gastar un modelo.
- `tools/contexto-historia.ps1 <historia>`: qué leer para una historia (rutas y líneas), sin leer los documentos grandes enteros.
