# Historia 055: La carga respeta los subpasos de la partida guardada

> **Épica**: hidrologia · **Estado**: Bloqueada (por la [033a](historia-033a-cierre-del-dia-y-montaje-del-suelo.md)) · **Capa**: Núcleo · **Tipo**: Integración · **Estimación**: S
> **Origen**: tanda A20 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-439 (subpasos)
> **Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada), regla 17 · **ADR**: ADR-0029 (aprobado), D3
> **Cambia la simulación**: solo al cargar una partida cuyos subpasos difieren de los de `data/`.

## Criterios de aceptación
- [ ] CA-H055-1 (TD-439): al cargar una partida cuya cabecera tiene un `SubstepsPerNaturalDay` distinto del de `data/`, el calendario de subpasos de humedad usa el de la cabecera (como el paso del mundo y el calendario, montaje 028). Hoy no lo lee nadie.

## Archivos (3)
`Session/SessionLoad.cs`, `Session/GameSession.cs` (el valor viaja en `SessionRequest`, como `SavedTime`), `Session/SessionWater.cs` (monta el suelo, 033a).

## Dependencias
033a. `Session/GameSession.cs` está reclamado por r323: esperar a que se libere.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
