# Historia 005: Editar un muro desde su ficha

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: **Bloqueada**
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: L (probable partición: demoler y subir o bajar; recortar y ampliar)
> **Rama**: sesion/dev-herramientas-005
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Bloqueada por
- La ficha: su marco, [019](historia-019-consultar-un-sitio-modelo-de-la-ficha.md) y [020](historia-020-ficha-del-sitio-en-pantalla.md) (escritas el 2026-12-14); la selección de un muro (clic o Ctrl+clic): **sin historia**.
- Los muros publicados a la vista (línea, cotas, material, estado, segmentos): **sin historia**.
- El plano de herramienta y el envío de comandos desde `Game` ([002](historia-002-muro-libre-en-la-herramienta.md)).
- Terraformación 030-1 (subir), 032-1 (bajar) y 033 (recortar y ampliar), y 038 para torcer: sin hacer. Demoler ya existe en la simulación (012b).

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 y 23; `mundo/terraformacion`, regla 9b y «Requisitos de interfaz»
**ADR**: ADR-0003, ADR-0010, ADR-0027 (aprobados)
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0010 2026-12-01; ADR-0027 2026-12-08
**Decisiones**: D82, D85, D86, D92, D96, D107, D108
**Ensamblados**: Presentation, Game · **APIs de Godot**: `Control`

## Criterios de aceptación
- [ ] CA-92: demoler desde la ficha; desactivado con motivo si el encargo está sin terminar.
- [ ] CA-102: subir, bajar, recortar y ampliar ponen en el plano solo lo que cambia.
- [ ] CA-107: el campo pide la diferencia (± m).
- [ ] CA-109: ampliar torciendo en el extremo, con captura.
- [ ] La ficha muestra material, cotas y estado, sin lado alto (D95); lo que no se puede dice su motivo.

## Archivos (orientativos)
- src/Presentation/Tools/WallSheetActions.cs
- src/Game/Tools/WallSheet.cs
- data/locale/en/ y data/locale/es/

## Casos de prueba
CA-92, CA-102, CA-107 y CA-109 de `pruebas.md`.

## Evidencias
Test xUnit de qué acciones se ofrecen y captura revisada por el usuario.

## Dependencias
- Depende de: lo de «Bloqueada por».

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
