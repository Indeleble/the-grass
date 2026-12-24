# Historia 020: La reserva recuerda quién la hizo

> **Épica**: recursos-y-materiales · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: tanda A8 de `triaje-deuda-y-errores-2026-12-24.md`, partida en 020 y 021. **Paga**: TD-379 (con la 022 y la 021).
> **Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (aprobada), regla 8 · **ADR**: ADR-0003 (aprobado)
> **CAMBIA EL HASH Y EL FORMATO DE GUARDADO** (estado nuevo en las reservas): OK del usuario, soak y versión de la sección. Nada visible.

## Por qué no cabía como decía el triaje
El triaje daba `Reservations.cs`, los comandos y los códecs. Se parte en tres, en este orden: 022 (los emisores llegan a `ResourceState`), 020 (la reserva guarda su titular) y 021 (los comandos lo anotan y lo exigen). Una reserva no tiene identidad (`Stock.cs:14-25`: solo cantidad y compromiso de origen), así que hoy no hay dueño que comprobar: hay que guardarlo. `Reservations.cs` y `ReservationCommandCodecs.cs` no cambian (el emisor llega en el contexto del comando; lo anota la 021).

## Criterios de aceptación
- [ ] CA-H020-1: `Hold` guarda cuánto de lo reservado es de cada titular (origen y emisor; el valor por defecto es el puerto interno de la simulación). Dos estados que solo difieren en el titular dan hashes distintos. Hoy falla: son iguales.
- [ ] CA-H020-2: guardar y cargar conserva los titulares, escritos con su ID de texto, también si cambia el conjunto de mods; una sección de la versión anterior carga con todo en el puerto interno.
- [ ] CA-H020-3: lo reservado que viaja (`ResourceSites.ReservationPart`, `ResourceSites.cs:125-130`) conserva su titular al llegar.
- [ ] CA-H020-4: la suma por titulares nunca supera lo reservado, tras reservar, cancelar y sacar.

## Archivos (4, recontados)
`src/Simulation/Resources/Stock.cs`, `ResourceSites.cs`, `ResourceState.cs`, `TransferHandlers.cs` (`HoldArithmetic`, líneas 11-60, suma, resta y reparte `Hold` campo a campo: sin él se pierden los titulares).
`Reserve`, `Unreserve`, `CanUnreserve` y `ReservationPart` de `ResourceSites` reciben el titular, opcional y por defecto el puerto interno: `StorageSites.cs` y los comandos compilan sin cambios. Un quinto archivo cabe; un sexto, parar.

## [PREGUNTA: aplicada la recomendada]
Lo reservado por un mod que ya no está al cargar pasa al puerto interno, en vez de impedir la carga.

## Dependencias
Depende de: recursos-y-materiales 022. La tanda B14 (formato de guardado de recursos) va después.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
