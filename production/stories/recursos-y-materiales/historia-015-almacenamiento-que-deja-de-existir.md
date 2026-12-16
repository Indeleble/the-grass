# Historia 015: Almacenamiento que deja de existir

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r3-recursos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), Casos límite (almacenamientos)
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-22b
**Requisitos**: TR-recur-001
**ADR**: ADR-0003 — Comandos (D6, aprobado)
**Resumen del ADR**: el dueño del almacenamiento lo pide por comando y recursos lo aplica entero en una operación.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: operación atómica.
- Prohibido: perder cantidades.
- Límite: —

## Criterios de aceptación
- [ ] CA-22b: 3 m³ (1 reservado) pasan a montones en sus celdas, la reserva se cancela y F4 cuadra; el comprometido también se cancela.
- [ ] CA-REC015-2: un almacenamiento vacío desaparece sin montones; un ID de sitio inexistente rechaza el comando.
- [ ] Determinismo: reparto entre celdas en orden de índice, con el reparto entero de la épica de números.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- Las celdas las entrega el dueño. (confirmado por el usuario, 2026-12-05: reparto entero igual entre sus celdas si la especificación no fija otro)

## Fuera de alcance
- Vaciado pedido por el jugador: logística.

## Archivos
- src/Simulation/Resources/TransferCommands.cs
- src/Simulation/Resources/TransferHandlers.cs
- tests/Simulation.Tests/Recursos/RemovedStorageTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Recursos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): 2026-12-11, 10 de 11 con error: `resources.remove_storage` se registra pero el manejador rechaza todo y la forma solo mira que haya celdas.
**Verde final** (lo rellena /dev-story): 2026-12-11, `dotnet test --filter Resources|CommandRules`: 248 correctas, 0 con error. SimCli y `/soak-test` aplazados: no hay línea base.

**Criterios**: CA-22b `Remove_AStorageWithReservedAndCommitted_LeavesPilesWithNothingSetAside` (con F4 comprobada); CA-REC015-2 `Remove_AnEmptyStorage_LeavesNoPile` y `Remove_ASiteThatDoesNotExist_IsRejected`; determinismo `Remove_WithTheCellsInAnotherOrder_SharesTheSameWay` (`Apportion.Split` por índice de celda).

**Decisiones**:
- Comando `resources.remove_storage(almacenamiento, celdas)`; celdas repetidas o ninguna celda se rechazan por forma. Un sitio que no es almacenamiento se rechaza (`WrongKindOfSite`).
- No se comprueba quién lo emite ni si las celdas están libres: lo decide quien destruye (especificación, «Casos límite»; regla 9). [PREGUNTA: aplicada la recomendada]
- Se retiró de los tests el caso de celda negativa: `CellIndex` no permite construirla.

## Revisión de código
2026-12-11, autorrevisión (sin sesión aparte): **aprobada**. Operación entera en un comando, validada antes de cambiar nada; orden estable por celda y variante; sin números de diseño. Además de los archivos de la historia, `ResourceSites.Retire`.

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-009-traspasos-indivisibles.md; production/stories/numeros-exactos/historia-004-reparto-entero.md
- Desbloquea: almacenamiento (logística)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
