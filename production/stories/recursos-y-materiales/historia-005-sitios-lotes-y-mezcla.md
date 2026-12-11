# Historia 005: Sitios, lotes y mezcla exacta

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r1-recursos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), reglas 3 y 4; F1; Casos límite
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-06, CA-07, CA-07b, CA-08, CA-08b, CA-08c, CA-09
**Requisitos**: TR-recur-002
**ADR**: ADR-0004 — Números exactos (D3, aprobado); ADR-0006 (aprobado); ADR-0012 (D1, aprobado)
**Resumen del ADR**: cantidades `long` en unidad mínima y Σ q·a en `Int128`; reparto con resto explícito; tablas propias en orden de id.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: recursos es el dueño único de las cantidades; `IHashableState` e `ISavableState` con test en la primera historia con estado (esta).
- Prohibido: acumular en `double`; recorrer `Dictionary` de entidades; reutilizar ids.
- Límite: —

## Criterios de aceptación
- [ ] CA-06: 10 000 sumas y restas de 0,1 m³ dejan exactamente 0; 0,1 + 0,2 = 0,3.
- [ ] CA-07 y CA-07b: lotes por variante discreta; en almacenamiento y montón se juntan; en tránsito y obra, no; sitios distintos no se juntan.
- [ ] CA-08, CA-08b, CA-08c: mezcla ponderada con Σ q·a exacto (valor 1/3 como `Ratio`).
- [ ] CA-09: un lote a 0 desaparece sin excepción.
- [ ] CA-REC005-5: exportar → importar → mismo hash; una cantidad que desbordaría lanza `OverflowException` sin cambiar nada.
- [ ] Determinismo: sitios y lotes en orden estable.
- [ ] Rendimiento: sin índices a escala (ADR-0015).

## Notas de implementación
- Tipos de cantidad de la épica de números; lista de IDs de texto al exportar.
- Las escrituras de esta historia son internas; los comandos con tipo y dueño llegan en la 006.

## Fuera de alcance
- Existencias (007), reservas (008), traspasos (009).

## Archivos
- src/Simulation/Resources/ResourceSites.cs
- src/Simulation/Resources/Lot.cs
- src/Simulation/Resources/ResourceState.cs
- tests/Simulation.Tests/Recursos/LotMixingTests.cs
- tests/Simulation.Tests/Recursos/ResourceStateRoundTripTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Recursos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Tests.Resources.LotMixingTests|FullyQualifiedName~Tests.Resources.ResourceStateRoundTripTests"` con solo las firmas: todos los tests nuevos fallan con `System.NotImplementedException : The method or operation is not implemented.` (p. ej. `LotMixingTests.Deposit_OneTenthAndTwoTenths_MakeExactlyThreeTenths`, `ResourceStateRoundTripTests.ExportThenImport_GivesTheSameBytes_AndKeepsTheNextId`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-001-definicion-tipada-del-catalogo.md; production/stories/numeros-exactos/historia-002-cantidades-por-magnitud.md; production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md; épicas bucle-y-hash y entidades
- Desbloquea: historias 006 a 012 y 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
