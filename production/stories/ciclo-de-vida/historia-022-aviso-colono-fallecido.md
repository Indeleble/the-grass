# Historia 022: Aviso `settler_died`

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Bloqueada — la épica de avisos (catálogo y `IAlertSink`) no está creada; ADR-0022 está aprobado
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/ciclo-de-vida-022-aviso-colono-fallecido
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 26, requisito 16
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-70, CA-18 (aviso único)
**Requisitos**: TR-ciclo-007, TR-idioma-002
**ADR**: ADR-0022 — Avisos (estado: aprobado); ADR-0027 (estado: aprobado)
**Resumen del ADR**: emitir es anotar en el búfer con `IAlertSink`, solo hechos ocurridos; los avisos publican tipo y parámetros, no frases.
**Versión del ADR**: ADR-0022 2026-12-02 · ADR-0027 2026-12-05
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un solo tipo, `settler_died`, informativo, sin pausa; nombra al colono (id), edad y causa como parámetros tipados; agrupa los del mismo día; punto de vista: la plántula o, sin ella, el hogar del difunto.
- Prohibido: avisos de nacimiento, embarazo, pareja o muerte de un árbol; previsiones; texto en inglés o español dentro del aviso.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [ ] CA-70: GIVEN el aviso WHEN muere un colono THEN es informativo, no pausa, lleva colono, edad y causa y agrupa los del mismo día; su punto de vista es la plántula o, sin ella, el hogar del difunto.
- [ ] CA-18 (aviso): GIVEN tres muertes el mismo día THEN se emite un solo aviso con los tres.
- [ ] GIVEN el nacimiento, una pareja nueva, un embarazo o la muerte de un árbol funerario THEN no se emite ningún aviso.

## Notas de implementación
- La entrada de catálogo vive en `data/ui/alerts/` (el glosario renombra `data/avisos/`); el texto, en `data/locale/` (ADR-0027); ambos son de la épica de avisos para su forma y de esta historia para su fila.
- **Actualización 2026-12-08:** la causa que lleva el aviso es `natural_causes` (antes `risk`), una de las tres privaciones o la de un mod. Sus textos los crea la historia 029 (`natural_causes` «Causas naturales», `water_deprivation` «Sed», `food_deprivation` «Hambre», `heat_deprivation` «Frío»); el aviso solo lleva la causa como parámetro. Una muerte por sorteo no añade «con carencia».

## Fuera de alcance
- La composición del texto y la zona de avisos (Presentación).

## Archivos
- src/Simulation/Settlers/Lifecycle/SettlerDiedAlert.cs
- data/ui/alerts/settler_died.jsonc
- tests/Simulation.Tests/Settlers/Lifecycle/SettlerDiedAlertTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 009; épica de avisos (sin crear)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
