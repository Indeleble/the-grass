# Historia 045: SimCli repite una grabación

> **Épica**: montaje (`production/epics/montaje.md`) · **Estado**: Hecha (2026-12-30) · **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Sesión**: **principal** (`tools/SimCli/` está reservado a la sesión principal; una sesión en paralelo no puede reclamarlo)
> **Origen**: petición del usuario, 2026-12-28, parte 1 de 2
> **Especificación**: [partida/tiempo](../../../docs/10-sistemas/partida/tiempo/especificacion.md), regla 10 (aprobada)
> **ADR**: ADR-0003 D8, ADR-0029 D1 (aprobados) · **Requisito**: TR-tiempo-003
> **Hash**: no cambia. **Paga**: TD-471

## Criterios de aceptación
- [ ] CA-H045M-1: `--recording <archivo> --days <n>` crea la partida con la semilla de la grabación, da cada orden en su paso y escribe el resumen habitual con el hash hasta cerrar el día n.
- [ ] CA-H045M-2: dos ejecuciones de la misma grabación escriben las mismas líneas (salvo `timing`).
- [ ] CA-H045M-3: el resumen dice cuántas órdenes se han repetido, cuántas quedan después del día n, cuántas se grabaron sin resultado (la partida se cortó mientras se aplicaban) y cada una cuyo resultado difiere del grabado.
- [ ] CA-H045M-4: si el hash de `data/` no es el de la grabación, sigue y lo avisa por la salida de error con los dos hashes.
- [ ] CA-H045M-5: `--recording` con `--seed`, sin archivo, o con un archivo que no existe o no es una grabación, falla nombrando el argumento o el archivo. Una grabación cortada se repite hasta donde llega y se avisa.
- [ ] CA-H045M-6: sin `--recording`, la salida es la de antes, byte a byte.

## Archivos (3)
`tools/SimCli/Program.cs`, `tools/SimCli/SimCliOptions.cs`, `tools/SimCli/RunReport.cs`.

## Qué reproduce una repetición y qué no
- **Las órdenes**: todas, en su paso y con su secuencia. Con el mismo solver y los mismos datos, el hash es el mismo (`SessionRecordingTests`).
- **El agua**: el juego la calcula en la GPU y SimCli en la gemela de CPU. Solo se garantiza la tolerancia de ADR-0001 D11, no el mismo hash (`determinismo.md`): el hash con río de la repetición no se compara con el del juego, y lo que lee el agua (hierba, estados de celda) puede variar en los bordes.
- **Las órdenes que dependen del agua** pueden aceptarse en un sitio y rechazarse en el otro. `replay_difference` las nombra.
- **Coste**: con río, un día tarda unos 9 min con dos ejecuciones a la vez; `--no-river` es mucho más rápido, pero repite las órdenes en un valle sin caudal.
- **No medido**: una partida grabada con ventana y GPU frente a su repetición. Se hará con la primera grabación real del usuario.

## Dependencias
044.

## Evidencias
**Fallo inicial** (r1068, contra el SimCli anterior): los 3 tests de `SimCliRecordingTests` fallan con `Assert.Equal`, Expected 0, Actual 2 (`unknown argument '--recording'`).
**Verde final** (principal, 2026-12-28, Release): `SimCliRecordingTests` 3/3.

## Revisión de código
Revisado como parte de `production/informes/revisiones/previa-r1068-grabacion.md` (APROBADA): la propuesta que aplicó la principal.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: decisiones menores sin recopilar
