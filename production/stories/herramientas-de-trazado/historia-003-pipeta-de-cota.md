# Historia 003: Pipeta de cota en muro y en rellenar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: **Bloqueada**
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-003
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Bloqueada por
- [002](historia-002-muro-libre-en-la-herramienta.md) (y con ella el plano de herramienta y `Game`).
- La subherramienta rellenar en modo área: **sin historia**.
- La acción «cuentagotas» (P, Mayús+P) conectada a la entrada de Godot: render 018.
- La coronación de los muros publicada a la vista (hoy solo se lee dentro de la simulación, `StandingWalls.TryGetCrown`): **sin historia**.

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 12, 19 y 23; `mundo/terraformacion`, reglas 1 y 9a
**ADR**: ADR-0010 (aprobado)
**Versión del ADR**: ADR-0010 2026-12-01
**Decisiones**: D99, D102, D105
**Ensamblados**: Presentation, Game · **APIs de Godot**: `InputEvent` (vía el resolutor)

## Criterios de aceptación
- [ ] CA-106: rellenar toma 101,9 m sobre el muro y la cota del suelo a su pie.
- [ ] CA-105, primera parte: con «sigue el terreno», la pipeta a 101,9 m pasa la coronación a «plana por arriba» y el campo muestra 101,9 m; no hay segmento donde el suelo está a la cota o por encima (D101).
- [ ] CA-127 (terraformación): el relleno con la cota tomada del muro queda a ras de la coronación.
- [ ] El tipo «con desnivel» no usa la pipeta de cota objetivo.

## Archivos (orientativos)
- src/Presentation/Tools/ElevationEyedropper.cs
- src/Game/Tools/ElevationField.cs
- src/Game/Tools/WallToolPanel.cs

## Casos de prueba
CA-105 y CA-106 de `pruebas.md` de herramientas de trazado.

## Evidencias
Test xUnit de la lógica y captura revisada por el usuario.

## Dependencias
- Depende de: [001](historia-001-altura-y-cota-de-coronacion.md), [002](historia-002-muro-libre-en-la-herramienta.md) y lo de «Bloqueada por».

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
