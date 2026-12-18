# Historia 015b-3: Montar la captura desde la réplica y declarar la región

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r284-herramientas-015b-3
> **Sesión**: Opus (lectores compartidos con la simulación)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: parte 3 de 3 de la [015b](historia-015b-montar-la-captura-y-poner-precio.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7 (copia de los trozos que toca el plano más un margen, reutilizados por versión); ADR-0010 (aprobado) D4 y D8.
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-H015b-2: la captura se monta en el hilo principal con los trozos de relieve, columna, ocupación y bloqueo por canal que toca el plano más el margen, reutiliza los de la captura anterior cuya versión no cambió, toma por referencia la red y los encargos, muros y acopios publicados, y lleva el paso de la publicación de la que sale.
- [ ] CA-H015b-3: la herramienta declara en `ViewInterest.ToolRegionChunks` los trozos del plano más el margen; sin herramienta abierta, la región queda vacía.
- [ ] CA-H015b-5: un trozo o un objeto publicado que el plano necesita y aún no ha llegado da error de consulta (validez desconocida), no una evaluación con datos que faltan.
- [ ] CA-H015b-6 (deuda de la revisión de 014b): GIVEN la región [3], después [] y otra vez [3] antes de la siguiente publicación THEN la captura sigue teniendo la columna, la ocupación y el bloqueo del trozo 3 (la vista los conserva) y no se queda sin coste.

## Archivos
Producción: 2, con tope de 5.
- src/Presentation/Tools/CaptureBuilder.cs (nuevo: monta la captura y declara la región)
- src/Presentation/Tools/RegionMirror.cs (nuevo: réplica de columna, ocupación y bloqueo de la región)
- tests/Presentation.Tests/Tools/CaptureBuilderTests.cs (nuevo; no cuenta)

## Fuera de alcance
Lectores y tasación (015a y 015b-2); enganchar la captura a la escena (018b-1); la medida del objetivo de 100 ms (018b-2, en el valle).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~CaptureBuilderTests"` — 8 tests con firmas vacías: «Con error: 8, Superado: 0» por `System.NotImplementedException : The method or operation is not implemented.` en `CaptureBuilder.Declare/Close/Build` (Declare_ThePlanChunks_AddsTheMarginAndKeepsTheRestOfTheInterest, Build_WithEverythingArrived_HoldsTheChunks…, Build_AChunkThePlanNeedsThatHasNotArrived…, Build_TheRegionClosedAndReopened…, etc.). Aserción esperada una vez con cuerpo: p. ej. `Assert.Equal(AroundThePlan, declared.ToolRegionChunks)`.
**Verde final**: —

## Dependencias
- Depende de: 015b-2, 022 y [render 029](../render-del-terreno-y-camara/historia-029-viewmirror-tolera-capas-que-no-replica.md) (las capas de región llegan en la misma publicación que lee el `ViewMirror` del valle); 012 y 014b (hechas). Los tests no esperan a 024; la partida real, sí.
- Desbloquea: 016, 018b-1 y 021b-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
