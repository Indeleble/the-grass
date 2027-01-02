# Historia 024: Escribir la partida en un archivo, y decir por qué falla

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (022; archivos contados el 2027-01-02)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), reglas 3, 9 y 24
**Pruebas**: `pruebas.md` de la misma carpeta: CA-32 (sin el diálogo) y CA-36 · **Requisitos**: TR-guardado-011
**ADR**: ADR-0012 (aprobado), D7 y D9; ADR-0025 (aprobado), D2 y D3 · **Ensamblado**: Content · **APIs de Godot**: ninguna
**Comprobado en el código (2027-01-02)**: `AtomicFileWrite` y `SaveFileWriter` están hechos y probados, pero nadie los une. `Game` no puede nombrar lo que espera a la simulación (`Game_NeverWaitsForTheSimulation`), así que esta unión va en `Content`.

## Criterios de aceptación
- [ ] CA-H024g-1: dada la partida, su ejecutor, los datos del guardado (nombre, tipo e identificador de partida) y una ruta, escribe el archivo entero por temporal y renombrado; el archivo carga con el mismo hash.
- [ ] CA-H024g-2: si la escritura falla a mitad, el archivo anterior queda byte a byte igual y no queda ningún temporal propio.
- [ ] CA-H024g-3: el resultado dice la causa: sin espacio, sin permiso u otro error, con el detalle técnico. No lanza excepción por un fallo de disco.
- [ ] CA-H024g-4: un guardado nuevo no pisa uno que ya existe; sustituir se pide de forma expresa.
- [ ] CA-H024g-5: cerrar la partida mientras se guarda da un resultado de fallo, no un cuelgue.

## Archivos
Contados sobre el código (2027-01-02), 2 de producción (`src/Content/Saves/`):
- GameSaveWriter.cs (nuevo)
- SaveWriteResult.cs (nuevo: resultado y causa)

Tests: `tests/Simulation.Tests/Saves/GameSaveWriterTests.cs` (nuevo), con un destino que falla al escribir.

## Fuera de alcance
El hilo desde el que se llama y los mensajes (030). Guardar en segundo plano sin parada (vertical slice).

## Dependencias
- Depende de: 022.
- Desbloquea: 030 y 036.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
