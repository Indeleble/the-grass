# Historia 044: Leer cantidades de los datos, en un solo sitio

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H6)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `Real` está copiado en `RoadTypeBinding.cs:34`, `SpeciesBinding.cs:41` y `SubstrateBinding.cs:32`, y `Factor` en el primero y el último.
**Qué hace**: `SourceEntryReading` los ofrece como extensiones de `SourceEntry`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0004 y ADR-0007 (aprobados) · **Ensamblado**: Content · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H044-1: tests propios, escritos antes: un valor válido y uno que no lo es, para `Real` y `Factor`; el error lleva el mismo texto, archivo y ruta que hoy.
- [ ] CA-H044-2: los tres archivos no tienen copia.
- [ ] CA-H044-3: sin cambio de comportamiento: batería rápida y lentas de `Content` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H044-4: la ficha dice si queda otra copia en `src/Content`, buscada por el cuerpo del método y no por el nombre.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción (`src/Content/`):
- SourceEntryReading.cs (nuevo)
- RoadTypeBinding.cs
- SpeciesBinding.cs
- SubstrateBinding.cs

## Fuera de alcance
`ValueReading.cs`, salvo que ya sirva: entonces se usa en vez del archivo nuevo.

## Dependencias
Ninguna.

## Evidencias
**Exigido**: tests de lectura y los existentes en verde.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
