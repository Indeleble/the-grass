# Historia 007: Comando de confirmar y validez del encargo

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r77-terraformacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 11 y 16
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-17a, CA-18, CA-29e, CA-30b, CA-30c, CA-30d, CA-61 (la consulta), CA-93a
**Requisitos**: TR-terra-004
**ADR**: ADR-0003 (estado: aprobado); ADR-0001 (estado: aprobado), D7 (canal en las caras); ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: un comando valida sin mutar y se aplica en la fase 1 en el orden total.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: motivo de rechazo con ID estable en inglés (glosario).
- Prohibido: validar con la lámina de agua del momento.
- Límite: jugador, mod y modo de validación usan el mismo comando.

## Criterios de aceptación
- [ ] CA-17a y CA-18: no construible si la huella toca un edificio o comparte celda con otro encargo sin terminar.
- [ ] CA-30b y CA-30d: identificadores en el orden de secuencia; el segundo solapado se rechaza sin cambiar el estado.
- [ ] CA-30c: mod y jugador, mismo resultado y mismo motivo.
- [ ] CA-61: consulta de huellas sin terminar para quien coloque edificios o acopios.
- [ ] CA-29e: una cara con acequia bloquea el cambio de columna de sus dos celdas, con motivo de obra hidráulica; sin la acequia se admite. La acequia es un doble del canal por cara de la rejilla (`rejilla-del-terreno/historia-008`): obras hidráulicas aún no tiene comando.
- [ ] CA-93a: el agua visible hoy (fuera del mapa estático) no invalida un corte: con agua y sin ella, misma clase, mismos motivos y mismo coste.

## Notas de implementación
- Edificios, acopios y obras hidráulicas se preguntan por la ocupación de la rejilla; el doble de test los coloca.
- `ConfirmWorkOrder.cs` declara `terraforming.confirm` (ID propuesto, va al glosario) y su `Register(CommandTypeRegistry)`; el códec va aparte. Registrarlos en SimCli y en el juego es de ADR-0029.

## Fuera de alcance
- Caminos y «respetar caminos» (014).

## Archivos
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderHandler.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- tests/Simulation.Tests/World/Terraforming/ConfirmWorkOrderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ConfirmWorkOrderTests`, solo con firmas: `Con error: 28, Superado: 1, Total: 29`; fallan con `System.NotImplementedException : The method or operation is not implemented.` El que pasa (`Validation_ReadsNothingOfTheWater`, CA-93a) es estructural: comprueba qué recibe la validación, y la firma ya lo fija.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-005-talud-sobre-la-rejilla.md, production/stories/terraformacion/historia-006-encargos-como-estado.md, production/stories/comandos/historia-012-huella-de-confirmacion.md, production/stories/rejilla-del-terreno/historia-008-canales-por-cara.md y production/stories/rejilla-del-terreno/historia-009-entidades-sobre-la-rejilla.md
- Desbloquea: historias 008, 012, 014a y 021 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
