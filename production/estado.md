# Estado del proyecto

Fuente única y corta del estado actual. La actualiza la sesión principal al integrar (`/integrar`). Los detalles están en los documentos enlazados: aquí solo hay punteros y cifras. Última actualización: **2026-12-06**.

## Dónde estamos
- **Fase:** producción de la Base, bajo la puerta parcial del 2026-12-02 (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`).
- **Historias:** 77 hechas de 190 (+6 de la migración a inglés en curso). Tabla por épica: `production/epics/indice.md`.
- **Código en `main`:** `dotnet test TheGrass.sln` en verde, 2552 tests de Simulation y 55 de Presentation (2026-12-06).
- **ADR aprobados:** 22 (0001 a 0013, 0016 y 0020 a 0027). Faltan 0014, 0015, 0017, 0018 y 0019. Lista: `docs/40-decisiones/README.md`.
- **Manifiesto de control:** versión 2026-12-06b (`docs/20-arquitectura/manifiesto-de-control.md`).
- **Deuda técnica:** `production/informes/deuda-tecnica.md` (123 entradas, 12 abiertas; cada una con su historia o su disparador).
- **Última push a `origin`:** 9dbb79b. Lo posterior no está subido.

## En curso
- Migración de identificadores a inglés (ADR-0026): historias `registro-de-contenido` 032 a 037, sesión `migracion-ingles`. Hasta que acabe, el código sigue con nombres en español. No se escribe contenido nuevo.
- Sesiones vivas y reclamos: `powershell -NoProfile -File "C:\GameDev\The Grass\tools\reclamos.ps1" -Accion listar`.

## Decisiones recientes (todas en `production/informes/decisiones-2026-12-05.md`)
- Idioma: técnico solo en inglés británico; juego traducible (PO + ICU, `data/locale/<lang>/`), inglés y español.
- Colonos con sexo y orientación (cambio aplicado en `colonos/ciclo-de-vida`, `partida/inicio-y-fin` y el panel del colono).
- Guardado: `%APPDATA%\The Grass\saves`, `.tgsave`, escritura atómica (ADR-0025).

## Siguiente
1. Cerrar la migración a inglés y regenerar lo que dependa de los nombres.
2. Crear `interfaz/idioma-y-textos` (especificación) y la épica de ciclo de vida con sexo y orientación.
3. Historias de datos de ciclo de vida: listas de nombres (unas 30 por lista, para revisar) y probabilidades.
4. Mediciones pendientes con la máquina libre: entidades 016 y registro-de-contenido 031.
5. `SimCli` (no existe todavía): lo necesitan el soak y las simulaciones.

## Herramientas para agentes
- `tools/lanzar-sesion.ps1`: lanza una sesión sin ventana y apunta su coste en `production/informes/metricas/uso-de-sesiones.csv`.
- `tools/validar-docs.ps1`: cabeceras, enlaces, referencias ADR y TR, sin gastar un modelo.
- `tools/contexto-historia.ps1 <historia>`: qué leer para una historia (rutas y líneas), sin leer los documentos grandes enteros.
