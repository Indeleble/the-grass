# Historia 009: Escritura en temporal y renombrado

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: En curso — (antes: Lista) desbloqueada el 2026-12-06 al aprobarse ADR-0025 (TR-guardado-007): carpeta, nombre de archivo, limpieza de temporales y ensamblado (`Content`, `src/Content/Saves/`) decididos. La parte de `project.godot` (carpeta de usuario propia) y el barrido al arrancar son de `Game`: historia aparte, por crear.
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-guardado-009
> **Versión del manifiesto**: 2026-12-03c (al ejecutarse `/dev-story` se pone al día con la 2026-12-06) [PREGUNTA: aplicada la recomendada — la regla del manifiesto (temporal y renombrado, sin rutas en `Simulation`) no cambia; la principal confirma la versión]
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 24 y caso 10
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-32, CA-36
**Requisitos**: TR-guardado-007
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D7; ADR-0025 — Archivos de guardado (estado: aprobado, 2026-12-06)
**Resumen del ADR**: el archivo se escribe en un temporal junto al destino y se vuelca a disco antes de renombrar (`AtomicFileWrite`); `Commit` solo si el coordinador dio el guardado por correcto; `IsSaveFile` y el saneado del nombre; carpeta `%APPDATA%\The Grass\saves`, extensión `.tgsave`; el barrido de temporales huérfanos solo borra el patrón exacto y no entra en subcarpetas.
**Versión del ADR**: 2026-12-06 (ADR-0025)
**Ensamblado**: Content (`src/Content/Saves/`, carpeta nueva autorizada por ADR-0025), usado por `Game` y SimCli
**APIs de Godot**: Ninguna en esta historia (la carpeta de usuario del proyecto es de `Game`)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: temporal y renombrado; `Simulation` recibe un `Stream`.
- Prohibido: rutas o carpetas en `Simulation`.
- Límite: —

## Criterios de aceptación
- [ ] CA-36: GIVEN la escritura interrumpida a la mitad WHEN se vuelve a arrancar THEN el guardado anterior carga y el archivo a medias no aparece.
- [ ] CA-32 (parte de archivo): GIVEN un destino que falla por falta de espacio THEN no se borra ningún archivo y el anterior sigue intacto.
- [ ] Determinismo: no toca la simulación.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- La causa del fallo para el mensaje (TR-guardado-011) y `partida_id` (TR-guardado-009) son de la épica de Presentación del guardado.

## Fuera de alcance
- Lista de partidas, rotación y nombres visibles: Presentación.

## Archivos
- `src/Content/Saves/AtomicFileWrite.cs` y su test (los demás, según ADR-0025: `IsSaveFile`, saneado, barrido; contar los archivos al ejecutar `/dev-story` y partir si pasan de 6 sin tests)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Saves"` — todos los tests de `AtomicFileWriteTests` y `SaveFilesTests` fallan con `System.NotImplementedException : The method or operation is not implemented.` (firmas vacías de `AtomicFileWrite`, `SaveFiles`), la razón esperada.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ADR-0025 (aprobado)
- Desbloquea: guardado mínimo en el juego (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
