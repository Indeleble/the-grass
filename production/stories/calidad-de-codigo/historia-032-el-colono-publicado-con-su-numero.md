# Historia 032: El colono publicado lleva su número, no un tipo de colonos

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1h)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `ColonistFrame.Id` es `SettlerId`, de `Settlers/Lifecycle`. Los demás identificadores publicados (caminos, acequias, acopios) ya son `long`.
**Qué hace**: `ColonistFrame.Id` y `AddColonist` pasan a `long`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0006 y ADR-0010 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H032-1: el cruce `Publication → Settlers.Lifecycle` no existe y se borra de `folder-cycles-baseline.txt`.
- [ ] CA-H032-2: sigue prohibido publicar dos veces el mismo colono en un paso, con el mismo error.
- [ ] CA-H032-3: sin cambio de comportamiento: batería rápida en verde; en los tests solo cambia cómo se escribe el identificador; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H032-4: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción (`src/Simulation/Publication/`):
- ColonistFrame.cs
- PublicationWriter.cs
- StepPublication.cs

Todavía nadie llama a `AddColonist` desde `src/`: solo los tests.

## Fuera de alcance
Publicar colonos de verdad.

## Dependencias
Depende de: 002. Conviene hacerla antes de la primera historia que publique colonos.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa la ficha y manda donde difiera.
- Líneas base (a confirmar con el test): en `folder-cycles-baseline.txt`, se borra `Publication -> Settlers/Lifecycle`.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
