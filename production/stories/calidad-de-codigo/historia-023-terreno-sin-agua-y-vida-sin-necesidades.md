# Historia 023: El terreno no usa el agua, ni el ciclo de vida las necesidades

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1a y A1d)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: dos cruces pequeños que mantienen el círculo. `TerrainEditor.cs:203` usa una constante de `Water`; `SettlerAges.cs` implementa un contrato que está en `Needs`.
**Qué hace**: la longitud mínima de un canal pasa junto a `FaceChannelRow`, en `World/Terrain`, y el agua la toma de ahí. `ISettlerAgeSource` pasa a `Settlers/Lifecycle`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0008 y ADR-0020 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H023-1: los cruces `World.Terrain → Water` y `Settlers.Lifecycle → Settlers.Needs` no existen y se borran de `folder-cycles-baseline.txt`.
- [ ] CA-H023-2: la longitud mínima está escrita en un solo sitio, con el comentario que justifica el valor técnico.
- [ ] CA-H023-3: sin cambio de comportamiento: batería rápida y lentas de `World` y `Water` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H023-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción (`src/Simulation/`):
- World/Terrain/FaceChannels.cs
- World/Terrain/TerrainEditor.cs
- Water/ChannelQuantisation.cs
- Settlers/Lifecycle/ISettlerAgeSource.cs (viene de `Settlers/Needs/`)
- Settlers/Lifecycle/SettlerAges.cs

## Fuera de alcance
`StandingWall` y `Substrate` (A1b y A1c): son cruces en un solo sentido, sin círculo.

## Dependencias
Depende de: 002.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa la ficha y manda donde difiera.
- Líneas base (a confirmar con el test): en `folder-cycles-baseline.txt`, se borran `World/Terrain -> Water` y `Settlers/Lifecycle -> Settlers/Needs`; `Settlers/Needs -> Settlers/Lifecycle` de 27 a 26.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
