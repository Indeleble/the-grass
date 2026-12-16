# Historia 004: Vista previa de las zonas no construibles del muro

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: **Bloqueada**
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-004
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Bloqueada por
- Terraformación 021 (evaluador del plano, lista): tiene que dar el motivo **por segmento**, no solo del encargo entero; su historia no lo pide todavía. `[PREGUNTA: aplicada la recomendada: añadirlo como criterio a la 021 cuando se ejecute]`
- Terraformación 036 (`muro_demasiado_alto` en muro libre): sin hacer.
- El hilo de la vista previa en `Presentation`, [012](historia-012-consulta-de-la-vista-previa-en-un-hilo.md) (escrita el 2026-12-14), y el dibujo del plano sobre el terreno en `Game` ([002](historia-002-muro-libre-en-la-herramienta.md)).

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 23
**ADR**: ADR-0016 (aprobado), D8 y D9
**Versión del ADR**: ADR-0016 2026-12-02
**Decisiones**: D37, D45, D100, D101
**Ensamblados**: Presentation, Game · **APIs de Godot**: mallas de la vista previa (a concretar)

## Criterios de aceptación
- [ ] CA-105, segunda parte: con la pipeta a 102,0 m, la zona de la celda de 98,9 m se ve no construible.
- [ ] La marca sigue la forma dibujada, sin casillas (D37), con rayado, icono y motivo en texto: nunca solo color (regla 3).
- [ ] La siguiente zona con problema se alcanza con «siguiente problema» (regla 4).
- [ ] Se marca igual una bajada que deja un segmento a 0 (`muro_demasiado_bajo`, CA-107).

## Archivos (orientativos)
- src/Presentation/Tools/ProblemSpans.cs
- src/Game/Tools/PlanPreviewMesh.cs
- data/locale/en/ y data/locale/es/

## Casos de prueba
CA-105 de `pruebas.md`; capturas de llano, ladera y muro curvo.

## Evidencias
Test xUnit de los tramos marcados y captura revisada por el usuario.

## Dependencias
- Depende de: lo de «Bloqueada por».

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
