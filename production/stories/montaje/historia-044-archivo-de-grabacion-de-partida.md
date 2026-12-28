# Historia 044: El archivo de grabación de una partida

> **Épica**: montaje (`production/epics/montaje.md`) · **Estado**: Lista · **Capa**: Base · **Tipo**: Lógica · **Estimación**: M
> **Rama**: sesion/r1068-grabacion · **Origen**: petición del usuario, 2026-12-28 (ayudas de depuración del MVP), parte 1 de 2; la parte 1 se reparte en 044, 045 y 046 para no pasar de 6 archivos por historia
> **Especificación**: [partida/tiempo](../../../docs/10-sistemas/partida/tiempo/especificacion.md), regla 10 (aprobada)
> **ADR**: ADR-0003 D5, D8 y D11, ADR-0025 D5, ADR-0029 D2 (aprobados) · **Requisito**: TR-tiempo-003
> **Hash**: no cambia. **Paga**: TD-257 (en la grabación), TD-258

## Contexto
`OrderLog` guarda en memoria las órdenes del jugador y `CommandCodecs.WriteOrderLog` sabe escribirlas, pero nada las lleva a disco: si el juego se cierra, se pierden. Aquí se hacen el archivo y su lectura; 045 lo repite en SimCli y 046 lo conecta al juego.

El formato de las órdenes es el que ya existe: cada bloque del archivo es lo que escribe `WriteOrderLog` para un registro de una orden. Lo nuevo es solo la cabecera y la longitud delante de cada bloque, para poder añadir al final y reconocer un final cortado.

## Criterios de aceptación
- [ ] CA-H044M-1: GIVEN una sesión que se graba WHEN el jugador da una orden THEN el bloque queda escrito **antes** de que su dueño la aplique y otra vez con su resultado; si el dueño lanza una excepción, la orden ya está en la grabación.
- [ ] CA-H044M-2: los comandos de sistemas y mods no se graban.
- [ ] CA-H044M-3: GIVEN una grabación leída WHEN se repite desde la misma semilla THEN el hash final es el de la partida grabada y no hay diferencias de resultado.
- [ ] CA-H044M-4: si al repetir una orden da otro resultado que el grabado, o no llega a darse, la repetición la nombra con su paso, su secuencia y los dos resultados.
- [ ] CA-H044M-5: grabar no cambia el hash de la partida.
- [ ] CA-H044M-6: el archivo se lee con otro proceso escribiéndolo, sin cerrarlo, y conserva semilla, hash de `data/`, compilación y mods.
- [ ] CA-H044M-7: un archivo cortado en cualquier byte del último bloque se lee hasta el bloque anterior y lo dice; uno que no es una grabación se rechaza con `InvalidDataException`.
- [ ] CA-H044M-8: al crear una grabación quedan como mucho las que se piden, contando la nueva: se borran las más antiguas por nombre y sus archivos acompañantes, y ningún otro archivo de la carpeta.
- [ ] CA-H044M-9: un fallo de disco al escribir no llega a la simulación: la grabación se detiene y guarda el motivo.

## Archivos (5)
`src/Simulation/Commands/CommandQueue.cs`, `src/Simulation/Commands/OrderLogReplay.cs`, `src/Simulation/Session/GameSession.cs`, `src/Content/Saves/GameRecording.cs` (nuevo), `src/Content/Saves/GameRecordingWriter.cs` (nuevo).

## Fuera de alcance
SimCli (045), el juego (046), el agua (047). Grabar una partida cargada: el juego todavía no carga partidas; una grabación empieza siempre en el paso 0.

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial**:
**Verde final**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
