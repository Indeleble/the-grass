# Historia 025: Leer la lista de partidas guardadas sin cargarlas

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Lista (archivos contados el 2027-01-02)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), reglas 3, 4, 23 y 25; casos 9 y 14
**Pruebas**: `pruebas.md` de la misma carpeta: CA-25, CA-30, CA-31 y CA-35 (sin la pantalla)
**ADR**: ADR-0012 (aprobado), D3; ADR-0025 (aprobado), D2 · **Ensamblado**: Content · **APIs de Godot**: ninguna
**Comprobado en el código (2027-01-02)**: `SaveHeaderCodec.ReadHeader` y `SaveMetadataCodec.TryRead` leen solo el principio del archivo, una detrás de otra. `SaveFiles.IsSaveFile` reconoce los archivos. Nadie recorre la carpeta.

## Criterios de aceptación
- [ ] CA-H025g-1: da una entrada por archivo `.tgsave`, del más reciente al más antiguo por la fecha del archivo, con lo que pide la regla 23. Los temporales no salen.
- [ ] CA-H025g-2: no lee las secciones: una lista de archivos cortados justo después de los metadatos sale completa.
- [ ] CA-H025g-3: cabecera ilegible: entrada «dañada» con su nombre de archivo. Versión más nueva o anterior: entrada con ese motivo, no «dañada». Metadatos ilegibles: entrada con la cabecera y sin nombre.
- [ ] CA-H025g-4: borrar una entrada quita solo su archivo; si ya no existe o no hay permiso, lo dice sin lanzar.
- [ ] CA-H025g-5: una carpeta que no existe da una lista vacía; un archivo bloqueado por otro programa no impide ver los demás.

## Archivos
Contados sobre el código (2027-01-02), 2 de producción (`src/Content/Saves/`):
- SaveList.cs (nuevo)
- SaveListEntry.cs (nuevo)

Tests: `tests/Simulation.Tests/Saves/SaveListTests.cs` (nuevo), con archivos escritos por `SaveFileWriter`.

## Fuera de alcance
La pantalla (033) y la confirmación de borrar (034).

## Dependencias
- Depende de: 006, 009 y 011 (hechas).
- Desbloquea: 033 y 036.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
