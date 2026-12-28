# Historia 045: SimCli repite una grabación

> **Épica**: montaje (`production/epics/montaje.md`) · **Estado**: Lista · **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Sesión**: **principal** (`tools/SimCli/` está reservado a la sesión principal; una sesión en paralelo no puede reclamarlo)
> **Origen**: petición del usuario, 2026-12-28, parte 1 de 2
> **Especificación**: [partida/tiempo](../../../docs/10-sistemas/partida/tiempo/especificacion.md), regla 10 (aprobada)
> **ADR**: ADR-0003 D8, ADR-0029 D1 (aprobados) · **Requisito**: TR-tiempo-003
> **Hash**: no cambia. **Paga**: TD-471

## Criterios de aceptación
- [ ] CA-H045M-1: `--recording <archivo> --days <n>` crea la partida con la semilla de la grabación, da cada orden en su paso y escribe el resumen habitual con el hash hasta cerrar el día n.
- [ ] CA-H045M-2: dos ejecuciones de la misma grabación escriben las mismas líneas (salvo `timing`).
- [ ] CA-H045M-3: el resumen dice cuántas órdenes se han repetido, cuántas quedan después del día n y cada una cuyo resultado difiere del grabado.
- [ ] CA-H045M-4: si el hash de `data/` no es el de la grabación, sigue y lo avisa por la salida de error con los dos hashes.
- [ ] CA-H045M-5: `--recording` con `--seed`, sin archivo, o con un archivo que no existe o no es una grabación, falla nombrando el argumento o el archivo. Una grabación cortada se repite hasta donde llega y se avisa.
- [ ] CA-H045M-6: sin `--recording`, la salida es la de antes, byte a byte.

## Archivos (3)
`tools/SimCli/Program.cs`, `tools/SimCli/SimCliOptions.cs`, `tools/SimCli/RunReport.cs`.

## Dependencias
044.

## Evidencias
**Fallo inicial**:
**Verde final**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
