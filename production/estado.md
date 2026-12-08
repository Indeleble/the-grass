# Estado del proyecto

Fuente única y corta del estado actual. La actualiza la sesión principal al integrar (`/integrar`). Los detalles están en los documentos enlazados: aquí solo hay punteros y cifras. Última actualización: **2026-12-08**.

## Dónde estamos
- **Fase:** producción de la Base, bajo la puerta parcial del 2026-12-02 (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`).
- **Historias:** 132 hechas de 256 (comandos 002, 003, 004, 010 y 011; bucle-y-hash 028; geometría-compartida 002, 003, 004, 005, 006, 007, 009, 010, 013, 016 y 017; ciclo-de-vida 001 a 009; entidades 007, 011 y 012; textos-traducibles 001 a 014, 016 y 023; guardado 009; mediciones 031 y 016) (nuevas épicas: ciclo-de-vida con 26 y textos-traducibles con 23; guardado-y-carga 009 hecha). Falta crear textos-traducibles 024. Tabla por épica: `production/epics/indice.md`.
- **Código:** con `main` y textos-traducibles 023, `dotnet test TheGrass.sln` da 3678 tests de Simulation y 578 de Presentation en verde, sin omitidos (2026-12-08, en el worktree de la 023). Los tests de cero asignaciones han fallado antes en worktrees (TD-189, mitigada sin reproducir). Las tres listas de nombres (ciclo-de-vida 002) están revisadas y aceptadas.
- **ADR aprobados:** 28 (0001 a 0028); ninguno en borrador. 0014, 0015, 0017, 0018, 0019 y 0028 aprobados el 2026-12-07, sin pasar `/architecture-review`; sus preguntas abiertas llevan disparador. Lista: `docs/40-decisiones/README.md`.
- **Manifiesto de control:** versión 2026-12-07f (`docs/20-arquitectura/manifiesto-de-control.md`).
- **Deuda técnica:** `production/informes/deuda-tecnica.md` (217 entradas, 97 abiertas; cada una con su historia o su disparador). **TD-204 (alta): un evaluador podría escribir en el estado desde la vista previa;** disparador, el primer evaluador concreto. **TD-210 (alta): piezas solapadas en uniones oblicuas junto a curvas cerradas;** va en geometría-compartida 011. **TD-216 (alta): un mod puede impedir el arranque con metadatos de idioma erróneos** (TD-200 cubierta solo en parte); va en textos-traducibles 024, antes de la 017.
- **Última push a `origin`:** 9dbb79b. Lo posterior no está subido.

## En curso
- Hecha la migración de identificadores a inglés (ADR-0026, historias `registro-de-contenido` 032 a 037): código, datos y tests de `Content`, tiempo, azar y recursos. Quedan en español solo los nombres de lo que aún no tiene código (se aplican al implementarlo).
- `interfaz/idioma-y-textos`: especificación en borrador, revisada de forma independiente (NEEDS REVISION → corregida y decididas sus 6 preguntas el 2026-12-06); **aprobada el 2026-12-06 y propagada** a `opciones-y-mods`, `avisos` y `tiempo` (`production/informes/cambios-de-diseno/impacto-2026-12-06-idioma-y-textos.md`). Falta la especificación del ux-designer de la fila del selector y de la marca de advertencia.
- Spike del motor para ADR-0027: CONCLUYENTE, todo PASS en el editor y en el exportado (`docs/30-investigacion/spike-traduccion-motor.md`); pendiente la nota posterior en ADR-0027 (admin).
- Sesiones vivas y reclamos: `powershell -NoProfile -File "C:\GameDev\The Grass\tools\reclamos.ps1" -Accion listar`.

- SP-6b (rutas) y SP-8 (render y luz) hechos, resultado parcial, medidos en el portátil (referencia provisional). ADR 0014, 0015, 0017, 0018, 0019 y 0028 corregidos con la ronda 11 (`production/informes/decisiones-2026-12-07.md`) y **aprobados el 2026-12-07**. R1 propagado a colonos/trabajo, ocio, transporte y logística. Entidades 011 hecha (2026-12-07, sin soak).

## Decisiones recientes (todas en `production/informes/decisiones-2026-12-05.md`)
- Idioma: técnico solo en inglés británico; juego traducible (PO + ICU, `data/locale/<lang>/`), inglés y español.
- Colonos con sexo y orientación (cambio aplicado en `colonos/ciclo-de-vida`, `partida/inicio-y-fin` y el panel del colono).
- Guardado: `%APPDATA%\The Grass\saves`, `.tgsave`, escritura atómica (ADR-0025).

## Siguiente
1. Elegir la siguiente historia para `/dev-story` (bucle-y-hash 028 hecha).
2. Crear las épicas propuestas por `historias-post-adr` (rutas-y-conectividad, colonos-transporte, caminos, trabajo-y-asignación, almacenamiento-y-logística, render-del-terreno, render-de-instancias, luz-y-entorno) y las ya citadas como bloqueo (rejilla del terreno, agua, vegetación, zonas, avisos).
3. Revisión de arquitectura de los seis ADR (CONCERNS, `docs/20-arquitectura/revision-arquitectura-2026-12-07.md`): notas aplicadas con las decisiones R16 a R24. SP-6c (negativo) y SP-6d (parcial) hechos y propagados (ADR-0014/0002/0015, TR, manifiesto 2026-12-07e): R25 (ocio cerca de donde está el colono, N = 4, sin campos de casa ni desfase del ocio) resuelve el pico del ocio; las búsquedas de ≈ 1 km son pasos de frontera con tope propio provisional (R34), así que el criterio 4 de ADR-0014 no se cumple en sentido estricto. Queda por decidir si cuatro casos medidos fuera de esos topes necesitan otro (nota de ADR-0014, punto 5); topes definitivos con hardware objetivo.
4. Preguntas que siguen abiertas: qué tiempo mide la escalera de degradación con VSync o límite de fotogramas (antes de programar `DegradationPolicy`); duración de la medida de fps del primer arranque; mods 0,1 ms sin medir con mods reales.
5. `SimCli` (no existe todavía): lo necesitan el soak y las simulaciones.

## Herramientas para agentes
- `tools/lanzar-sesion.ps1`: lanza una sesión sin ventana y apunta su coste en `production/informes/metricas/uso-de-sesiones.csv`.
- `tools/validar-docs.ps1`: cabeceras, enlaces, referencias ADR y TR, sin gastar un modelo.
- `tools/contexto-historia.ps1 <historia>`: qué leer para una historia (rutas y líneas), sin leer los documentos grandes enteros.
