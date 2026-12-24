# Historia 008: Puerto entre la vegetación y el agua

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/vegetacion-008-puerto-de-cobertura-y-consumo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 19, 20 y 24
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-31 (el contrato)
**Requisitos**: TR-agua-017
**ADR**: [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) — humedad y acuífero (estado: aprobado); [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) — raíz de composición (estado: aprobado)
**Resumen del ADR**: 0013: vegetación lee la foto diaria de H y entrega cobertura y coeficiente de consumo (T_plantas sin ET0) por trozos sucios; 0029: cada sistema se monta en la raíz con sus puertos; la lista dorada fija el orden de los procesos.
**Versión del ADR**: 0013 = 2026-12-01, 0029 = 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Hay un puerto por el que el agua lee, por trozo, la cobertura y el coeficiente de consumo (T_plantas sin ET0) que la vegetación cerró el día anterior, y qué trozos han cambiado.
- [ ] Su neutro da cobertura y consumo 0 en todo el mapa y ningún trozo cambiado; con él, el hash de la partida es el de antes de esta historia.
- [ ] Un doble de prueba entrega valores distintos cada día y sirve a las historias de hidrología sin que exista la vegetación.
- [ ] El puerto está en la lista de `SessionPorts` y, con el neutro, `vegetation` sigue entre los sistemas ausentes.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Puerto primero (`sesiones.md`, práctica 6): hidrología y vegetación se necesitan una a otra. La interfaz la define quien la lee (ADR-0029 D7).
- La forma de los enteros es la de `Infiltration`, `SoilBucket` y `ShoreCover` (`CoverQ16`).

## Fuera de alcance
- Que el agua lo use (035).

## Archivos
- src/Simulation/Water/IPlantCover.cs (nuevo)
- src/Simulation/Session/AbsentPorts.cs
- src/Simulation/Session/SessionPorts.cs
- Test: tests/Simulation.Tests/Session/PlantCoverPortTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Ninguna.
- Desbloquea: 033, 035.
- Conflictos: `SessionPorts.cs` y `AbsentPorts.cs` están reclamados por r323.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
