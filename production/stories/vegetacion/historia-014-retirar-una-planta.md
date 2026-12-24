# Historia 014: Retirar una planta y lo que da

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-014-retirar-una-planta
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Regla 21 (retirar); F11
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-21 (la parte de retirar)
**Requisitos**: TR-veg-008, TR-terra-006
**ADR**: [ADR-0003](../../../docs/40-decisiones/adr-0003-comandos.md) — comandos (estado: aprobado); [ADR-0006](../../../docs/40-decisiones/adr-0006-entidades.md) — entidades (estado: aprobado)
**Resumen del ADR**: 0003: el dueño valida y aplica el comando; su resultado se consulta durante el paso en que se aplicó y no es estado (D5); 0006: las plantas van en una tabla propia por columnas, en orden de id y sin índice id → fila; vegetación da los ids.
**Versión del ADR**: 0003 = 2026-11-30, 0006 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Un comando retira una planta: desaparece del estado, sin cepa ni tocón, y su id no se reutiliza.
- [ ] Entrega madera, leña y residuo según F11: un chopo con S ≥ 0,9 da 0,4 / 0,2 / 0,15 m³; con S = 0,45, 0,2 / 0,1 / 0,075; una muerta en pie, lo mismo que tenía al morir.
- [ ] Un comando sobre una planta que ya no existe se ignora y no entrega nada; entre dos del mismo paso, gana el primero en el orden total.
- [ ] Contrato del resultado: quien envió el comando lee con su tiquete un `PlantYield` (madera, leña y residuo, tres `Volume`) durante el paso en que se aplicó, y en el siguiente ya no está. `ResultValue` lleva la suma de los tres en cm³. Un rechazo no da `PlantYield`.
- [ ] El resultado no entra en el hash ni en el guardado. La vegetación no crea montones.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Entra en el MVP porque la zanja y la presa pasan por el soto: sin esto queda un chopo en pie sobre la zanja. Es lo que espera terraformación 024.
- `CommandOutcome.ResultValue` es un solo `long`. ADR-0003 (alternativas de D5) prevé un resultado tipado cuando un comando devuelva más de un entero, y este es el caso. `[PREGUNTA: aplicada la recomendada: lo guarda vegetación en una consulta propia por tiquete, con la misma vida que el resultado del comando, sin tocar la cola ni ModApi]`. Terraformación 024 depende de este contrato.
- El manejador se registra en el `Handle(queue)` de `SessionVegetation` que deja la 012: `GameSession.cs` no se toca. La baja de la fila ya la da la 009: `PlantTable.cs` tampoco.
- Volúmenes en enteros (`Volume`), con el redondeo de `PlantSpecies`.

## Fuera de alcance
- Talar, tocones y rebrote.
- Dónde caen la madera y la leña, y retirar al excavar: terraformación 024.

## Archivos
> Al retomarla se recuentan: `SessionVegetation.cs` y `VegetationDayProcess.cs` ya existirán, creados por la 029 para la hierba.

- src/Simulation/Vegetation/RemovePlantCommand.cs (nuevo; comando y códec)
- src/Simulation/Vegetation/RemovePlantHandler.cs (nuevo; manejador y consulta del resultado)
- src/Simulation/Vegetation/PlantYield.cs (nuevo; F11)
- src/Simulation/Session/SessionCommands.cs
- src/Simulation/Session/SessionVegetation.cs
- Test: tests/Simulation.Tests/Vegetation/RemovePlantTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 012.
- Desbloquea: terraformación 024, 015.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
