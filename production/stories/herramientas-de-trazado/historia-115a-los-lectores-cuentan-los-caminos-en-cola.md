# Historia 115a: Los lectores de la captura cuentan los caminos en cola

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: M · **Modelo**: Opus
> **Origen**: partición de la [115](historia-115-la-vista-previa-cuenta-los-caminos-en-cola.md) (2027-01-01); hallazgo J2
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 4 y 8 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D7 y D8
> **Cambia la simulación**: no (el manejador aplica lo mismo; solo se comparte su cálculo)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
Ver la 115. Aquí va la parte sin herramienta: unos lectores que envuelven los de la captura con el resultado de los planos en cola, en su orden.

## Criterios de aceptación
Tests antes que la implementación.
- [ ] CA-H115-2: con A en cola, la evaluación de B da la misma huella que con A ya aplicado: cruce en X, unión en T, unión a un extremo de A y tres planos encadenados.
- [ ] CA-H115-3: con A en cola, un B que se solapa con A sin nodo sale no construible, con su motivo.
- [ ] CA-H115-8: con S construido, A en cola que lo cruza y B anclado a S en otro punto, la consulta de B da la misma huella que con A ya aplicado. S se lee como `Split`. También en terreno ondulado y con encargos reales.
- [ ] CA-H115-6 (parte): con la cola vacía se devuelven los mismos lectores de hoy.
- [ ] Los tests del manejador de construir camino siguen en verde sin tocarlos.

## Archivos (5 de producción)
- src/Simulation/Preview/RoadsAfterOrders.cs (nuevo)
- src/Simulation/Roads/RoadBuildProjection.cs (nuevo: qué nodos, tramos y encargos salen de un plano, sacado del manejador)
- src/Simulation/Roads/BuildRoadHandler.cs (usa lo anterior; ninguna regla se duplica)
- src/Simulation/Preview/CaptureReaders.cs
- src/Simulation/Preview/CaptureWorkOrderSites.cs (encargos previstos)

Si el recuento real pasa de 5, se para y se consulta. El cambio en el manejador es un refactor: commit aparte.

## Dependencias
- 114 y 119 (hechas).
- Desbloquea: 115b.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no debe cambiar.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
