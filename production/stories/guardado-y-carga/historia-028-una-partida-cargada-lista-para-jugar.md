# Historia 028: Una partida cargada queda lista para jugar

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (023; archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), reglas 5, 20 y 23
**ADR**: ADR-0029 (aprobado), ADR-0024 (aprobado) D5, ADR-0012 (aprobado) D13 · **Ensamblado**: Game (archivo sin tipos de Godot) · **APIs de Godot**: ninguna
**Absorbe**: montaje 039 (TD-486, el agua de una partida cargada va en la GPU) y la parte (b) de TD-525 (quien carga pregunta si los datos difieren).
**Comprobado en el código (2027-01-02)**: `HostedGame` solo tiene `Create`. Su grabación empieza en el paso 0 y solo guarda la semilla y las órdenes: SimCli no podría repetir la de una partida cargada.

## Criterios de aceptación
- [ ] CA-H028g-1: `HostedGame` carga un archivo y da la partida en pausa a 1x, en su paso y fecha, con el mismo hash que al guardar; al reanudar avanza.
- [ ] CA-H028g-2 (CA-H039-1): el solver de agua de la partida cargada es el que da el anfitrión, comprobado con uno de prueba.
- [ ] CA-H028g-3: un rechazo devuelve su motivo y su detalle, sin dejar hilos ni archivos abiertos.
- [ ] CA-H028g-4: si cambian los datos o los mods, el primer intento se rechaza con ese motivo; repetido con el permiso del jugador, entra.
- [ ] CA-H028g-5: la partida recuerda su identificador y el archivo del que viene; una nueva recibe un identificador propio, que no entra en la simulación.
- [ ] CA-H028g-6: el reloj usa los segundos por paso guardados, no los de `data/`.
- [ ] CA-H028g-7: una partida cargada no se graba. `[PREGUNTA: aplicada la recomendada: una grabación desde la mitad no se puede repetir]`

## Archivos
Contados sobre el código (2027-01-02), 2 de producción (`src/Game/`):
- HostedGame.cs
- GameOrigin.cs (nuevo, sin Godot: identificador y archivo de origen)

Tests: `tests/Presentation.Tests/Hosting/HostedGameLoadTests.cs` (nuevo, `Slow`) y `ArchitectureTests.cs` (`MountsTheGame` admite `SessionLoad`).

## Dependencias
- Depende de: 023. Las pruebas escriben su archivo como los tests de `Session`, o con la 024 si ya está.
- Desbloquea: 029.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se ve en la 029)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
