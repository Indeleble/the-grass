# Historia 012-3: Material del muro y piedra comprometida

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-012-3-material-y-piedra-del-muro
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4, 5 y 9
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-57, CA-66, CA-93m
**Requisitos**: TR-terra-002
**ADR**: ADR-0003 (estado: aprobado); ADR-0004 (estado: aprobado); ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado), D4
**Resumen del ADR**: la reserva es un comando, todo o nada, con cantidades exactas.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: material todo o nada, en el orden de fuentes de la regla 9; números exactos.
- Prohibido: constantes de balance en el código.
- Límite: ninguno.

## Criterios de aceptación
- [x] CA-57: la reserva de madera toma acopios y existencias.
- [x] CA-66: de 12 m³ de piedra de un corte de roca, 10 quedan comprometidos con el muro de su encargo y los otros encargos no los toman.
- [x] CA-93m: el muro no reserva piedra de un acopio con agua; sin otra, pasa a Esperando material, y con 10 m³ en otro acopio sin agua los reserva de ese.

## Notas de implementación
- Parte 3 de 3 de la antigua 012 (D61, 2026-12-13).
- CA-66 y CA-93m vienen de la antigua 011 (D57). El comando de terraformación de la 011a reserva también el material del muro, todo o nada, y la piedra usa la comprometida de la 011b.
- D36 (2026-12-13): un muro sin piedra **no frena los cortes** que la producen (excepción de la regla 3 del orden). `SegmentOrder.cs` es hoy más estricto (TD-457) y no está en «Archivos».
- `[PREGUNTA: aplicada la recomendada]` CA-93m, «tampoco a través de las existencias»: aquí se cumple en la reserva del muro, que salta los acopios con agua. Que ningún otro consumidor los reserve pide emitir `resources.set_storage_availability` según el agua del acopio, que hoy no emite nadie; queda para el cableado (ADR-0029).
- El aviso de CA-93m es de la épica de avisos; aquí solo el estado.
- Riesgo: si CA-57 (existencias de la colonia) pide una consulta nueva en `Resources`, son 7 archivos: parar y consultar; CA-57 iría aparte.

## Fuera de alcance
- Retirada de muros al cancelar (015); paredes de roca (013); demolición (012b).

## Archivos
- src/Simulation/World/Terraforming/ReserveEarth.cs
- src/Simulation/World/Terraforming/EarthReservations.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- src/Simulation/World/Terraforming/Segments.cs
- src/Simulation/World/Terraforming/StockpileSurplus.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- tests/Simulation.Tests/World/Terraforming/WallMaterialReservationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `WallMaterialReservationTests`, 6 de 8 en rojo: `reserve_earth` rechazaba los tramos de muro.
**Verde final**: `World.Terraforming`, `Resources` y `Architecture` 1137/1137; batería rápida 7386 + 1303 en verde; `dotnet format` sin cambios. Sin soak (no hay desviación nueva: cierre sin soak).
**Desviaciones**: `Segments.cs` no hizo falta; en su lugar cambia `Resources/StorageSites.cs` (`ReservableLotsOf`), para CA-57: 6 archivos.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ReserveEarth, EarthReservations, CommittedEarth, StockpileSurplus, ApplySegmentHandler, StorageSites
1. La piedra comprometida no se libera por atasco de los muros (`release_stalled_earth` solo mira rellenos) — Consecuencia: un muro parado mucho tiempo retiene piedra — Propuesta: deuda (disparador: historia de obras que emite el comando)
2. `ReservableLotsOf` recorre todos los sitios, contra la intención de ADR-0015 — Consecuencia: coste en partidas con muchos almacenamientos — Propuesta: medir con SimCli
3. `reserve_earth`, `EarthReservations`, `CommittedEarth` y `EarthSource` sirven ya también piedra y madera — Consecuencia: el nombre engaña a quien lo lea — Propuesta: deuda (disparador: 012b o 015; refactor aparte)
4. `[PREGUNTA: aplicada la recomendada]` Las existencias que no son acopios no tienen posición aquí: se toman por identificador de sitio — Consecuencia: puede no salir del más cercano — Propuesta: deuda (disparador: cableado de `logistica/almacenamiento`)

## Dependencias
- Depende de: production/stories/terraformacion/historia-012-2-muro-terminado-y-talud.md
- Desbloquea: historias 012b, 015, 019 y 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
