# Historia 039: Una partida cargada en el juego calcula el agua con el solver de GPU

> **Épica**: montaje · **Estado**: Bloqueada (`Game` no carga partidas todavía) · **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Origen**: tanda A20 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-486
> **Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada) · **ADR**: ADR-0029 (aprobado), ADR-0001 (aprobado)
> **Cambia la simulación**: no.

## Comprobado en el código
La entrada propia del solver de GPU está en `NewGameRequest`; la carga recibe un `SessionRequest` con sus puertos, donde el anfitrión puede darlo. Hoy nadie carga desde `src/Game`.

## Criterios de aceptación
- [ ] CA-H039-1: al cargar una partida desde el juego, el solver del agua es el de GPU, como al crearla. Fallo inicial a comprobar al desbloquear.

## Archivos (por recontar)
`Session/SessionCreation.cs` y el anfitrión de `src/Game` que cargue.

## Dependencias
guardado-y-carga 028 pone la carga en `Game` y absorbe este criterio (CA-H028g-2, 2027-01-02). Esta ficha se cierra con ella.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
