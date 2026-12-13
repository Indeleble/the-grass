# Historia 008: Aplicar tramos al terreno (modo de validación)

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/terraformacion-008-aplicar-tramo-en-validacion
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 2, 3, 6 y 11
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-01, CA-03, CA-04, CA-08a, CA-08b, CA-08c, CA-09, CA-30a, CA-77, CA-89
**Requisitos**: TR-terra-006, TR-terra-010
**ADR**: ADR-0008 (estado: aprobado), D3, D5 y D7; ADR-0002 (estado: aprobado), fases del paso; ADR-0029 — raíz de composición (aprobado; el registro lo hace montaje 020)
**Resumen del ADR**: un tramo terminado es un comando de la etapa de terreno que excava o rellena con `ITerrainEditor`.
**Versión del ADR**: ADR-0008 2026-12-01; ADR-0002 2026-12-01; ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el tramo cambia entero o nada; celdas en orden canónico.
- Prohibido: escribir la rejilla fuera del comando.
- Límite: el presupuesto de la fase 1 de ADR-0002 (se mide con /perf-profile; no es criterio de esta historia).

## Criterios de aceptación
- [ ] CA-01, CA-04: al terminar, cada celda está a la objetivo y nunca hay una altura intermedia.
- [ ] CA-08a, CA-08b, CA-08c, CA-09: columna de estratos y capa fértil como dice la regla 6.
- [ ] CA-03: sin confirmar no cambia el hash.
- [ ] CA-30a: dos ejecuciones, mismo hash.
- [ ] CA-77: tres tramos que terminan en el mismo paso se aplican por identificador en las 6 órdenes de llegada, con el mismo hash.
- [ ] CA-89: un tramo cuyo trabajo se completa en el paso k cambia la altura en la fase 1 del paso k + 1, y el agua de la fase 2 de ese paso ya la ve (espía de hidrología).

## Notas de implementación
- `ApplySegment.cs` declara el comando del tramo terminado y su `Register`; el códec va aparte. `ValidationModeExecutor` es una etapa de la fase 1: declara su etapa, y registrarla en el bucle real (SimCli y juego) es de montaje 020.

## Lo que dejaron las anteriores (comprobado en el código, 2026-12-13)
- **Los tramos no guardan sus celdas.** `Segments` solo tiene tarea y trabajo; `WorkOrders` solo la huella del encargo. `SegmentPlan.Of` da las celdas y sus alturas, pero `WorkOrderValidation.SegmentsOf` las descarta. Sin ellas no se puede aplicar un tramo (CA-01): esta historia añade a `SegmentDefinition` las celdas con su altura objetivo, las guarda en `Segments` (entran en su `WriteState`) y las rellena `WorkOrderValidation`. Parámetro opcional, para no romper los tests de 006 y 007. `[PREGUNTA: aplicada la recomendada: las celdas del tramo son estado guardado, no se recalculan al aplicar, porque el terreno ya puede haber cambiado]`
- El material de un relleno (sustrato y «con suelo») no lo sabe el tramo: viaja en el comando (`TerrainEdit.Fill(celdas, sustrato, conSuelo)`), y en validación lo recibe `ValidationModeExecutor` al construirse. `[PREGUNTA: aplicada la recomendada: hasta que 009 haga el balance de tierra]`
- El manejador mueve los estados con `WorkOrders.TryMove`: tramo `Pending` → `InProgress` → `Finished`; encargo `ConfirmedNotStarted` → `Started` → `Finished`. Comprueba `ITerrainEditor.CanApply` en `Validate`: entero o nada.
- El espesor de cada celda sale de la altura que tiene al aplicar y la objetivo guardada.
- `terrain.changes` (`TerrainGrid.ChangeRecorder`) y `water.inputs` (hidrología 015) ya existen: el espía de CA-89 puede leer `TerrainChangeSet`.
- `WorkOrders` sigue fuera del hash de la partida hasta la 022: el hash de CA-03, CA-30a y CA-77 es el de un mundo de prueba que lo incluye.

## Fuera de alcance
- Colonos y obras; balance de tierra (009). Guardado de los encargos (022). Montaje en la raíz (montaje 020).

## Archivos
- src/Simulation/World/Terraforming/ApplySegment.cs (nuevo)
- src/Simulation/World/Terraforming/ApplySegmentCodec.cs (nuevo)
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs (nuevo)
- src/Simulation/World/Terraforming/ValidationModeExecutor.cs (nuevo)
- src/Simulation/World/Terraforming/Segments.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- tests/Simulation.Tests/World/Terraforming/ApplySegmentTests.cs (nuevo)

6 archivos de 6, sin contar el de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla y comandos reales, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ApplySegmentTests|FullyQualifiedName~CommandRulesTests"`, con solo las firmas. Fallan los tests de `ApplySegmentTests` salvo el de registro (la declaración es firma):
```
Validation_AConfirmedOrder_... [FAIL] System.NotImplementedException (ValidationModeExecutor.Run)
Apply_ASegmentAlreadyFinished_IsRejected [FAIL] System.NotImplementedException (ApplySegmentHandler.Validate)
Codec_WritesAndReadsBackTheCommand [FAIL] System.NotImplementedException : silt,gravel
```

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-007-confirmar-y-validez.md y production/stories/rejilla-del-terreno/historia-005-excavar-y-rellenar.md
- Desbloquea: historias 009, 013, 014a y 017 de esta épica
- Conflictos: `WorkOrderValidation.cs` con 009 y 013; `Segments.cs` con 012 y 014a; no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
