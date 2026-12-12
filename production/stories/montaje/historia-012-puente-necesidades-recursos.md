# Historia 012: Puente necesidades–recursos

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Bloqueada — falta el ADR corto del puente (ADR-0029 D10, pregunta cerrada 9)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M (provisional)
> **Rama**: sesion/dev-montaje-012
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `colonos/necesidades` y `produccion/recursos-y-materiales` (aprobadas)
**Requisitos**: TR-nec-004 [PREGUNTA: aplicada la recomendada: el ADR del puente fija los TR exactos]
**ADR**: ADR-0029 (aprobado), D7 y D10 historia 12; ADR-0015 (aprobado), reservas por comando; **ADR del puente: sin escribir**
**Resumen del ADR**: necesidades reserva por colono, necesidad y fuente con un `Ratio` y suelta de forma síncrona; recursos reserva por sitio, variante, cantidad entera y grupo, por comando y con respuesta en la fase 1 siguiente. El adaptador tendría estado (colono → grupo) que entra en el hash y en el guardado y hoy no tiene dueño. Mientras, vale el neutro de 009.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: A1
**Comprobado en el código (2026-12-12)**: `INeedReservations`/`INeedSources` (`INeedSources.cs:56-64`) frente a `ReserveCommand(SiteId, LotVariant, long, CommitGroupId)` (`ReservationCommands.cs:10`); `SupplyPoint.Free` es `Ratio`.

## Lo que tiene que decidir el ADR antes de escribir los criterios
1. Dueño del estado del adaptador (colono → grupo de compromiso) y su sección de guardado.
2. Conversión de `Ratio` (escalado por k) a cantidad entera: redondeo y dónde se acumula el resto.
3. Destino de `Release` síncrono frente a la respuesta en la fase 1 siguiente.
4. Un solo dueño de la liberación al morir (revisión de montaje, M-4). Hoy `SourceSelection.SettlerDied` ya suelta por `INeedReservations.Release` (`SourceSelection.cs:139`) y ADR-0029 D4 prevé además que recursos se suscriba a las muertes: con el puente real habría doble liberación o dependencia del orden. Además, `NeedsLifecycleEvents` solo ignora el orden de `others` mientras una única pieza emita comandos; si emiten dos, el orden entra en las secuencias de la cola y en el hash (010a lo fija mientras tanto).

5. (Revisión r36) Cuándo y cómo se sustituye el neutro: el adaptador es un puerto de `SessionPorts` (`Reservations`) y, si emite comandos de recursos, necesita origen en la tabla de emisores de la raíz (010a) y su estado, envoltorio de guardado (D3 punto 4). Que `needs_resources_bridge` salga de `AbsentSystems` al montarlo.

## Criterios de aceptación
- [ ] Se escriben al desbloquear, desde el ADR. Mínimos previstos: reserva y consumo de una fuente real con conservación (auditoría de 016 sin violaciones); muerte con reserva viva la suelta; guardar y cargar con reservas a medias da el mismo hash.

## Archivos
- Por fijar con el ADR (previsto: un adaptador en `src/Simulation/Settlers/Needs/` o `src/Simulation/Resources/`, su estado guardable y la sustitución del neutro en `SessionPorts`).

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde.

## Dependencias
- Depende de: ADR del puente (aprobado); 006, 008a, 010a, 016.
- Desbloquea: cualquier partida con colonos que consuman existencias.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
