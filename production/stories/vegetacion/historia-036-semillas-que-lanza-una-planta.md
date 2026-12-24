# Historia 036: Dónde caen las semillas

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/vegetacion-036-semillas-que-lanza-una-planta
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F12; reglas 16 y 26
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-25 (el sorteo), CA-26, CA-27
**Requisitos**: TR-veg-004
**ADR**: [ADR-0005](../../../docs/40-decisiones/adr-0005-azar-determinista.md) — azar determinista por clave (estado: aprobado); [ADR-0004](../../../docs/40-decisiones/adr-0004-numeros-exactos.md) — números exactos (estado: aprobado)
**Resumen del ADR**: 0005: cada tirada sale de semilla, propósito y clave; no hay generador con estado; 0004: sin `float` en `Simulation`; `double` con `DetMath`; lo que se conserva, en enteros.
**Versión del ADR**: 0005 = 2026-11-30, 0004 = 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] CA-26: al empezar la primavera solo lanzan las adultas vivas de especies de primavera, ⌊20 × σ⌋ por chopo; las jóvenes y las muertas, nada; en la primavera del año 1, nada.
- [ ] Cada destino cae dentro del radio de la especie; uno fuera del mapa se pierde.
- [ ] CA-27: cambiar el orden de carga del catálogo no cambia los destinos; las especies van por su id de texto y las plantas por su id.
- [ ] Los tres sorteos se hacen siempre, germine o no: el resultado de un propágulo no mueve los siguientes.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- `KeyedRandom.BaseOf` permite calcular la base una vez por planta (TD-005, ya cerrada): se usa aquí.

## Fuera de alcance
- Decidir si germinan (037).

## Archivos
- src/Simulation/Vegetation/SeedDispersal.cs (nuevo)
- src/Simulation/Vegetation/VegetationRollPurposes.cs
- Test: tests/Simulation.Tests/Vegetation/SeedDispersalTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 001, 011.
- Desbloquea: 037.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
