# Historia 050: La cara de un muro oblicuo

> **Épica**: terraformacion · **Estado**: Bloqueada (falta la decisión de la `[PREGUNTA]`) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: por fijar
> **Origen**: TD-482 (`production/informes/deuda-tecnica.md`), tanda A1 de `triaje-deuda-y-errores-2026-12-24.md`
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada) · **ADR**: ADR-0016 (aprobado)

## Problema
La cara de cada celda de muro sale de una de las 8 orientaciones, no del trazo (`src/Simulation/World/Terraforming/Walls.cs`): mide 2 m o 2,828 m. En un muro oblicuo, el trabajo y el material no coinciden con la línea dibujada.

La [088d](../herramientas-de-trazado/historia-088d-muro-libre-para-embalsar.md) redondea cada tramo recto a la más cercana de las ocho direcciones y deja TD-482 fuera de su alcance.

## Pregunta pendiente
`[PREGUNTA para el usuario: ¿qué hace un muro trazado en oblicuo, y en qué historia se paga TD-482?]`

Sin respuesta no hay criterios de aceptación, diseño ni archivos: se escriben al desbloquearla.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
