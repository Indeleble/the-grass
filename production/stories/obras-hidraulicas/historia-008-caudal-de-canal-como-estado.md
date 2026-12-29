# Historia 008: El caudal de canal como estado del agua (hash y guardado)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH1
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1105-acequia-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r685: creada)

## Contexto
**Origen**: una cara con canal lleva un segundo caudal, el de la acequia, con su memoria de un subpaso al siguiente (método de la cara, como el de superficie). ADR-0020 D9 lo guarda en `float32` **dentro de los tipos ya exentos** (`WaterState`), entra en el hash por sus bits y en el guardado. Se separa del cálculo (009) para que el estado y su formato se revisen solos.
**Especificación**: `agua/obras-hidraulicas` (aprobada), caso límite 13.
**Pruebas**: CA-24 (canales).
**Requisitos**: TR-agua-015.
**ADR**: ADR-0020 (aprobado), D1 (al cerrar una compuerta el caudal de canal va a 0; aquí, al borrar la fila) y D9; ADR-0001 (aprobado), D16; ADR-0004 (aprobado), exención de `float32` (nota posterior: también el caudal de canal); ADR-0012 (aprobado).
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `WaterState` guarda agua, caudal y resto por cara; `WaterStateHashing.cs` y `WaterSaving.cs` los escriben. El test de arquitectura admite `float` solo en la lista nominal de tipos exentos.

## Criterios de aceptación
- [ ] `WaterState` guarda el caudal de canal y su resto por cara con canal (disperso, por índice de cara, en el orden de la tabla) `[PREGUNTA: aplicada la recomendada: caudal de canal con resto entero propio, como el de superficie (D40); el ADR solo nombra el caudal]`. Sin canales no ocupa memoria. Test antes (aserción que falla: tras poner un caudal de canal a una cara, leerlo da 0).
- [ ] Hash: entra por sus bits, en orden de cara; sin canales el hash del estado no cambia (test de hash existente sin tocar).
- [ ] Guardado: ida y vuelta con el mismo hash con 0, 1 y 50 canales; un guardado sin canales escrito con el formato de `main` (fichero de prueba fijado en `tests/`, o el escrito por el código de antes en el mismo test) carga y da el mismo hash.
- [ ] Poner `-0,0f` en un caudal de canal se guarda como `0,0f`; un NaN o infinito lanza al escribirlo, como `SetFlow` del caudal de superficie (`WaterState.cs:171`).
- [ ] Al borrar la fila de una cara, su caudal de canal y su resto desaparecen; una fila nueva empieza en 0.
- [ ] El test de arquitectura de la exención de `float` sigue en verde sin añadir tipos a la lista (el campo vive en `WaterState`).

## Archivos
Producción: 3 (≤ 5).
- src/Simulation/Water/WaterState.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs
Tests: los de `WaterState`, hash y guardado del agua.

## Fuera de alcance
- Calcular el caudal (009); la GPU (011).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres.

## Qué cambia en el hash, la huella y el soak
Sin canales, nada (punto del día 1 12:00).

## Dependencias
- Depende de: 002.
- Desbloquea: 009, 011.
- En paralelo con: 003, 004, 005, 007.
- En serie con: historias de hidrología que toquen `WaterState.cs` o `WaterSaving.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (con las firmas vacías): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WaterChannelFlow"`, 9 de 17 fallan:
- `ChannelFlow_IsReadBack`: `Assert.Equal() Failure: Values differ` (se lee 0).
- `FlowThatDoesNotFit_Throws` y `FlowOfAFaceWithoutChannel_Throws`: `Assert.Throws() Failure: No exception was thrown`.
- `Hash_ChangesWithAChannelAndWithTheBitsOfItsFlow`: `Assert.NotEqual() Failure: Values are equal`.

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin canales no cambia: punto del día 1.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
