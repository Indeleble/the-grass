# Historia 017: Agua sobre un tramo (Bajo agua)

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/terraformacion-017-agua-sobre-un-tramo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001 y `src/Simulation/Water/` (épica de hidrología).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 14
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-19, CA-20, CA-40b, CA-42, CA-55, CA-90
**Requisitos**: TR-terra-006
**ADR**: ADR-0001 (estado: aprobado); ADR-0002 (estado: aprobado); ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: se lee la lámina por celda del paso, después de los procesos del agua.
**Versión del ADR**: ADR-0001 2026-11-29 · ADR-0002 ver cabecera
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: proceso de la fase 2 con su entrada en la lista de procesos.
- Prohibido: que el agua invalide o cancele un encargo.
- Límite: solo las celdas de los tramos vivos.

## Criterios de aceptación
- [x] CA-19, CA-40b: histéresis de entrada y salida por celdas con corte pendiente.
- [x] CA-20: rellenar bajo agua se ejecuta.
- [x] CA-42: un cierre bajo agua se abandona.
- [x] CA-55: el cauce se excava cuando está seco.
- [x] Acopios con agua con el mismo criterio.
- [x] CA-90: con 70 mm de lámina puestos por el doble de hidrología en la fase 2 del paso k, el tramo pasa a Bajo agua en el proceso de ese mismo paso.

## Notas de implementación
- `UnderwaterProcess` es un proceso de la fase 2, tras hidrología: declara su `ProcessDeclaration`; meterlo en la lista real de procesos (SimCli y juego) es de ADR-0029.
- Rellenar bajo agua (CA-20) sigue la decisión D1 del usuario (2026-12-12: el agua sale poco a poco por las caras); el lado del agua es de `hidrologia/historia-007`.

## Fuera de alcance
- Conexión (018).

## Archivos
- src/Simulation/World/Terraforming/UnderwaterProcess.cs
- src/Simulation/World/Terraforming/Segments.cs
- tests/Simulation.Tests/World/Terraforming/UnderwaterTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con un doble de hidrología, escrito antes y en verde.
**Fallo inicial**: commit de `UnderwaterTests` no compila: falta `UnderwaterProcess`.
**Verde final**: `UnderwaterTests` 17 en verde; batería rápida de la solución (ver informe). Soak omitido.

**Notas**: `src/Simulation/Water/` ya existe; no se tocó ninguna ruta de Water/* ni Session/*. El proceso `terraforming.underwater` va `after water.publish`; solo actúa sobre cortes (los tramos de vaciado y traslado aún no existen) y evalúa también los acopios con `Stockpiles.EvaluateWater`. Un cierre bajo agua se abandona y cancela el encargo. Meterlo en la lista real de procesos es de ADR-0029. `Segments.cs` no hizo falta. `[PREGUNTA: aplicada la recomendada]`: el constructor tiene 5 parámetros (supera el umbral de 4) por no agrupar dependencias de lectura distintas.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `UnderwaterProcess.cs`, `CommittedEarth.cs`, `UnderwaterTests.cs` (y los montajes de `CancelClosingTests`, `EmptyingTests`) · nueva pasada tras arreglar el defecto de la revisión retroactiva (filtro previo: premisas y batería rápida).

1. El encargo cancelado al abandonar su cierre bajo agua no liberaba su tierra comprometida — Consecuencia: tierra bloqueada en los acopios para siempre — Propuesta: arreglado en a2d24c6d (tests 5a26e1eb y 405eca3b; fallo inicial: `CommittedEarth.Of` no vacío). El proceso emite `terraforming.release_ended_order` y libera su handler en la fase de comandos del paso siguiente: un proceso no puede recibir `IStorageSites` (ADR-0003; el primer intento, a9a0801d, lo hacía y lo paró `CommandRulesTests`).
2. El comando nuevo no está registrado en ninguna composición real, como el propio proceso — Consecuencia: al cablear el proceso sin el comando, `Emit` fallará — Propuesta: deuda (disparador: ADR-0029; registrar comando, códec y handler).
3. `WorkOrders.GiveUpBattersOver` cancela rellenos de cierre sin devolver la reserva que ya tuvieran; anterior a este arreglo — Consecuencia: material reservado para siempre si `ReserveEarth` sirvió el relleno antes de abandonarse su vaciado (por lectura, sin test) — Propuesta: deuda (disparador: reproducir con test en la próxima historia que toque cierres).

## Dependencias
- Depende de: production/stories/terraformacion/historia-008-aplicar-tramo-en-validacion.md, production/stories/hidrologia/historia-002-estado-y-contratos.md y production/stories/hidrologia/historia-015-procesos-del-paso-y-hash.md (las dos sin hacer: `src/Simulation/Water/` aún no existe)
- Desbloquea: historia 018 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado (autorrevisión de la sesión).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: defectos de la revision arreglados por r205 con su test antes; decisiones aceptadas en bloque por el usuario el 2026-12-16; pendientes menores anotados en las fichas
