# Estado del proyecto

Fuente única y corta del estado actual. La actualiza la sesión principal al integrar (`/integrar`). Los detalles están en los documentos enlazados: aquí solo hay punteros y cifras. Última actualización: **2026-12-07**.

## Dónde estamos
- **Fase:** producción de la Base, bajo la puerta parcial del 2026-12-02 (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`).
- **Historias:** 108 hechas de 246 (ciclo-de-vida 001 a 006 y 008; entidades 007 y 012; textos-traducibles 001 a 011 y 014; guardado 009; mediciones 031 y 016) (nuevas épicas: ciclo-de-vida con 26 y textos-traducibles con 22; guardado-y-carga 009 hecha). Tabla por épica: `production/epics/indice.md`.
- **Código en `main`:** `dotnet test TheGrass.sln` en verde, 2912 tests de Simulation y 442 de Presentation (2026-12-07). Las tres listas de nombres (ciclo-de-vida 002) están revisadas y aceptadas.
- **ADR aprobados:** 28 (0001 a 0028); ninguno en borrador. 0014, 0015, 0017, 0018, 0019 y 0028 aprobados el 2026-12-07, sin pasar `/architecture-review`; sus preguntas abiertas llevan disparador. Lista: `docs/40-decisiones/README.md`.
- **Manifiesto de control:** versión 2026-12-07 (`docs/20-arquitectura/manifiesto-de-control.md`).
- **Deuda técnica:** `production/informes/deuda-tecnica.md` (123 entradas, 12 abiertas; cada una con su historia o su disparador).
- **Última push a `origin`:** 9dbb79b. Lo posterior no está subido.

## En curso
- Hecha la migración de identificadores a inglés (ADR-0026, historias `registro-de-contenido` 032 a 037): código, datos y tests de `Content`, tiempo, azar y recursos. Quedan en español solo los nombres de lo que aún no tiene código (se aplican al implementarlo).
- `interfaz/idioma-y-textos`: especificación en borrador, revisada de forma independiente (NEEDS REVISION → corregida y decididas sus 6 preguntas el 2026-12-06); **aprobada el 2026-12-06 y propagada** a `opciones-y-mods`, `avisos` y `tiempo` (`production/informes/cambios-de-diseno/impacto-2026-12-06-idioma-y-textos.md`). Falta la especificación del ux-designer de la fila del selector y de la marca de advertencia.
- Spike del motor para ADR-0027: CONCLUYENTE, todo PASS en el editor y en el exportado (`docs/30-investigacion/spike-traduccion-motor.md`); pendiente la nota posterior en ADR-0027 (admin).
- Sesiones vivas y reclamos: `powershell -NoProfile -File "C:\GameDev\The Grass\tools\reclamos.ps1" -Accion listar`.

- SP-6b (rutas) y SP-8 (render y luz) hechos, resultado parcial, medidos en el portátil (referencia provisional). ADR 0014, 0015, 0017, 0018, 0019 y 0028 corregidos con la ronda 11 (`production/informes/decisiones-2026-12-07.md`) y **aprobados el 2026-12-07**. R1 propagado a colonos/trabajo, ocio, transporte y logística. Desbloqueada entidades 011.

## Decisiones recientes (todas en `production/informes/decisiones-2026-12-05.md`)
- Idioma: técnico solo en inglés británico; juego traducible (PO + ICU, `data/locale/<lang>/`), inglés y español.
- Colonos con sexo y orientación (cambio aplicado en `colonos/ciclo-de-vida`, `partida/inicio-y-fin` y el panel del colono).
- Guardado: `%APPDATA%\The Grass\saves`, `.tgsave`, escritura atómica (ADR-0025).

## Siguiente
1. Aprobar `interfaz/idioma-y-textos` tras su revisión y propagar a `opciones-y-mods`, `avisos` y `tiempo`.
2. Crear la épica de ciclo de vida con sexo y orientación y la historia de `Game` para la carpeta de usuario.
3. Historias de datos de ciclo de vida: listas de nombres (unas 30 por lista, para revisar) y probabilidades.
4. Mediciones pendientes con la máquina libre: entidades 016 y registro-de-contenido 031.
5. `SimCli` (no existe todavía): lo necesitan el soak y las simulaciones.

## Herramientas para agentes
- `tools/lanzar-sesion.ps1`: lanza una sesión sin ventana y apunta su coste en `production/informes/metricas/uso-de-sesiones.csv`.
- `tools/validar-docs.ps1`: cabeceras, enlaces, referencias ADR y TR, sin gastar un modelo.
- `tools/contexto-historia.ps1 <historia>`: qué leer para una historia (rutas y líneas), sin leer los documentos grandes enteros.
