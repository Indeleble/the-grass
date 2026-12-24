# Historia 021: Cancelar o gastar una reserva exige ser su titular

> **Épica**: recursos-y-materiales · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A8 de `triaje-deuda-y-errores-2026-12-24.md` (segunda mitad). **Paga**: TD-379.
> **Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (aprobada), regla 8 · **ADR**: ADR-0003 (aprobado)
> **Cambia la simulación**: rechaza comandos que hoy se aceptan mal y cambia el hash de las partidas con reservas hechas por comando (se anota su emisor). Nada visible.

## Defecto comprobado
`ReservationCommands.cs:166-180`: `CancelReservationHandler` solo mira la cantidad; `ResourceSites.CanUnreserve` (`ResourceSites.cs:269-273`) no recibe titular. Un mod cancela lo que reservó otro. Lo mismo al sacar contra una reserva (`ResourceCommands.cs:279-294`) y al recogerla (`PickUpHandler`, `TransferHandlers.cs:105-119`, `TransferSource.Reserved`).

## Criterios de aceptación
- [ ] CA-H021-1: el mod A reserva por comando y queda anotado como titular; el mod B cancela la misma cantidad y se rechaza con un motivo propio, sin cambios. Hoy falla: se aplica.
- [ ] CA-H021-2: el mod A cancela lo suyo como hoy, y lo comprometido vuelve a su compromiso.
- [ ] CA-H021-3: el mod B no puede sacar contra lo reservado por A (`Reservation` en el comando de salida). Hoy falla: se aplica.
- [ ] CA-H021-4: ningún comando cancela lo reservado por el puerto interno de la simulación.
- [ ] CA-H021-5: el mod B no puede recoger (`PickUpResourceCommand`, `Reserved`) lo reservado por A; A sí. Hoy falla: B se lo lleva.
- [ ] CA-H021-6: un comando de sistema sigue recogiendo lo reservado por el puerto interno (`EarthReservationTests.Deliver`, sin cambios); el de un mod se rechaza.

## [PREGUNTA: aplicada la recomendada]
El titular es el emisor del comando (sistema o mod), no el grupo de compromiso: el grupo 0 no identifica a nadie. Lo reservado por el puerto interno lo puede recoger o sacar cualquier comando de sistema (así recoge hoy el transporte lo que reserva terraformación, `EarthReservations.cs:118-131`), no un mod. Lo reservado por un mod solo lo gasta ese mod, tampoco el transporte. Sustituye lo anotado en la historia 008 («no se comprueba quién reservó»).

## Archivos (3)
`src/Simulation/Resources/ReservationCommands.cs`, `ResourceCommands.cs`, `TransferHandlers.cs`.

## Dependencias
Depende de: recursos-y-materiales 020.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
