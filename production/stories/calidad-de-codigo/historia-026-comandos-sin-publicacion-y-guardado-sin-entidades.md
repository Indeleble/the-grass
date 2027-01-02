# Historia 026: Los comandos no usan la publicación, ni el guardado las entidades

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1i)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `PlayerOutcomePublisher` está en `Commands` y publica. El guardado usa de `Entities` una sola constante, `ContentRefColumn.None`.
**Qué hace**: el publicador pasa a `Publication`. La constante «sin contenido» se define en `Saving` y `ContentRefColumn` la toma de ahí.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0003, ADR-0010 y ADR-0012 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H026-1: los cruces `Commands → Publication` y `Saving → Entities` no existen y se borran de `folder-cycles-baseline.txt`.
- [ ] CA-H026-2: el valor de «sin contenido» está escrito una sola vez; `ContentRefColumn.None` sigue existiendo y vale lo mismo.
- [ ] CA-H026-3: sin cambio de comportamiento: batería rápida y lentas de `Saving`, `Entities` y `Commands` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H026-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción (`src/Simulation/`):
- Publication/PlayerOutcomePublisher.cs (viene de `Commands/`)
- Saving/ContentIdList.cs
- Saving/ContentIdResolver.cs
- Entities/ContentRefColumn.cs

## Fuera de alcance
Mover `ContentRefColumn`.

## Dependencias
Depende de: 002.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa la ficha y manda donde difiera.
- Depende de la 027 (va después: al revés aparece un cruce nuevo).
- Líneas base (a confirmar con el test): en `folder-cycles-baseline.txt`, se borran `Commands -> Publication` y `Saving -> Entities`; tras la 027, también las entradas que deja.
- Pruebas lentas: las carpetas que cita la ficha para `HydraulicWorks`, `Preview` o `Commands` no existen o se llaman de otro modo (`Guardado`, sin lentas; `Publicacion`); se pasan las de esos nombres reales que toque el cambio.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
