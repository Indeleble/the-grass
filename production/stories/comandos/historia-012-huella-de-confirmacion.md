# Historia 012: Huella de confirmación

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/comandos-012-huella-de-confirmacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (confirmación atómica)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15f (rechazo al aplicar); las de trazado se cierran en su épica
**Requisitos**: TR-trazado-002
**ADR**: ADR-0003 — Comandos (estado: aprobado), D7; ADR-0002 D11 (escritor canónico)
**Resumen del ADR**: la vista previa devuelve la evaluación y su huella de 64 bits; el comando la lleva; al aplicar, el dueño evalúa con la misma función y, si no coincide, rechaza entero con «el resultado ha cambiado».
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo comando del jugador nacido de una vista previa lleva huella; si no coincide se rechaza entero.
- Prohibido: aplicar a medias.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-C012-1: GIVEN un evaluador falso (clase y motivo por parte, coste) WHEN se evalúa dos veces el mismo estado THEN la huella es la misma; si cambia una clase, un motivo, el coste o el orden de las partes, cambia.
- [ ] CA-C012-2: GIVEN un comando confirmado con huella y un estado que cambia antes de aplicarse THEN se rechaza entero con el motivo «el resultado ha cambiado» y nada cambia; sin cambio, se aplica.
- [ ] CA-C012-3 (tipo de valor): `default` de la huella (0) es una huella como otra y solo coincide si la evaluación da 0; un comando que nace de vista previa declara su campo y no se emite sin él. Vector dorado de una evaluación fija. (confirmado por el usuario, 2026-12-05: sin valor reservado para «sin huella»)
- [ ] Rendimiento: sin asignaciones por huella en régimen estable; se anota el coste.

## Notas de implementación
- La función y el escritor son los del estado (xxHash64 sobre `ICanonicalWriter`).
- Los evaluadores reales y qué parte entra en la huella (solo la estructural) son de ADR-0016, épica geometria-compartida.

## Fuera de alcance
- Vista previa de herramientas.

## Archivos
- src/Simulation/Commands/PreviewFootprint.cs
- src/Simulation/Commands/IPreviewEvaluation.cs
- tests/Simulation.Tests/Commands/PreviewFootprintTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-004-resultados-y-rechazos.md; production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md
- Desbloquea: épica geometria-compartida (evaluadores)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
