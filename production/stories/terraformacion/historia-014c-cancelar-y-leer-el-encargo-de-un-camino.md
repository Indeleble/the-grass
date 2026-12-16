# Historia 014c: Cancelar y leer el encargo de un camino

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/terraformacion-014c-cancelar-y-leer-el-encargo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001.
**Origen**: decisión D72; parte de terraformación de la antigua caminos 010.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 12; `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6 y «Estados y transiciones»
**Pruebas**: base de CA-54 y CA-21 de `logistica/caminos/pruebas.md` (se verifican en caminos 010c)
**Requisitos**: TR-terra-004, TR-cam-008
**ADR**: ADR-0003 (aprobado); ADR-0016 (aprobado), D8
**Resumen del ADR**: la cancelación es atómica con el comando que la pide; quien solo lee no recibe acceso de escritura.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo no salido vuelve a su origen.
- Prohibido: deshacer lo terminado (salvo el muro sin lados); que caminos escriba los encargos sin pasar por el puerto.
- Límite: ninguno.

## Criterios de aceptación
- [x] El puerto de encargos de un camino (`IRoadWorkOrders`) cancela un encargo dentro del comando que lo pide, con el mismo efecto que `terraforming.cancel` (015): sin empezar, no cambia nada; empezado, lo terminado se queda y lo reservado vuelve.
- [x] Un encargo que no se puede cancelar (terminado, cancelado, desconocido o Bloqueado, hasta la 025) se rechaza sin cambiar nada.
- [x] El puerto deja leer el estado de un encargo (sin empezar, empezado, terminado, cancelado, bloqueado), sin escribir.
- [x] La cancelación de un tramo no cambia los encargos de los demás tramos de su camino.

## Notas de implementación
- `terraforming.cancel` ya existe (015): se reutiliza su manejador, sin duplicar la lógica.
- Un encargo cuyas celdas ya planea entero otro anterior nace Terminado (revisión de 014a-1, punto 3): el orden entre tramos lo resuelve caminos 010c.

## Fuera de alcance
- `roads.cancel` y el avance de la obra (caminos 010c). La interfaz de lectura de movimientos de tierra de la vista previa (caminos 010a).

## Archivos
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- tests/Simulation.Tests/World/Terraforming/RoadWorkOrdersCancelTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): commit `45d048d6`; `RoadWorkOrdersCancelTests.cs: error CS0246: IRoadWorkOrderReader no se encontró` (el puerto aún no tenía lectura ni cancelación).
**Verde final** (lo rellena /dev-story): commit `a86ef4cb`; rápidas 7507 (Simulation) y 1303 (Presentation) en verde, `dotnet format --verify-no-changes` limpio; la carpeta `Terraforming` no tiene pruebas lentas. Sin soak (desviación acordada).

## Dependencias
- Depende de: production/stories/terraformacion/historia-014a-1-puerto-lector-y-grupo-del-camino.md y production/stories/terraformacion/historia-015-cancelar.md (las dos implementadas)
- Desbloquea: production/stories/caminos/historia-010c-obra-en-validacion-y-cancelar.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED · Archivos: RoadWorkOrders.cs, CancelWorkOrderHandler.cs y sus tests. Sin cambios obligatorios ni sugerencias.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
