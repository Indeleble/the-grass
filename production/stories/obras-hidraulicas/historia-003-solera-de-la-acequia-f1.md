# Historia 003: La solera de una acequia (F1) y su volumen excavado

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH2 y OH9
> **Estado**: Hecha (2026-12-30)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1104-acequia-datos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1104: implementada)

## Contexto
**Origen**: la herramienta (014) y el manejador (005) tienen que dar la misma solera para la misma cadena (ADR-0020, pautas: misma función en los dos). La cadena de caras con su largo `T/n` ya sale de `GridResolve.ResolveChannel` (`src/Simulation/Geometry/ChannelResolve.cs:16`, geometría compartida 014).
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 (solera que nunca sube, tope constructivo) y F1.
**Pruebas**: CA-03, CA-04, CA-05, CA-39 (la solera y V; la cadena ya la cubre la 014).
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0020 (aprobado), D2 (paso 5: F1 con los `L_k`; soleras fijadas = altura de puntos del mismo trazo); ADR-0004 (aprobado), enteros.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `ChannelChain` da las caras en orden desde el arranque y su largo (`src/Simulation/Geometry/ChannelChain.cs`). La fila de la rejilla guarda la solera como `BedUnits` bajo la cota de la cara (`FaceChannels.cs:14`). No hay cálculo de solera en `src/`.

## Criterios de aceptación
- [x] Función pura `DitchBed.Resolve(cadena, cota de cada cara, tipo, pendiente)`: la cota de la cara es la menor de sus dos celdas; `solera_0 = cota_0 − profundidad`, `solera_i = mín(solera_{i−1} − pendiente × L_i, cota_i − profundidad)`, todo en enteros de `Elevation` (la pendiente como `Ratio`, el producto redondeado una vez). Devuelve, por cara, la solera como `BedUnits` bajo su cota y el volumen excavado total. Test antes (aserción que falla, CA-03: 10 caras en llano, pendiente 0,003, L = 2 m, la solera baja 60 unidades por cara).
- [x] CA-04: terreno que sube 0,5 m en 4 caras: la solera no sube, la profundidad crece y V sale de F1 (en m³ con la unidad que use el montón de terraformación).
- [x] CA-05: si en una cara `cota − solera` > `max_ditch_depth_m`, devuelve el fallo «demasiado honda» (`ditch_too_deep` `[PREGUNTA: aplicada la recomendada: id nuevo del glosario, lo añade la principal]`) con el índice de la primera cara que lo supera; el trazo entero se rechaza `[PREGUNTA: aplicada la recomendada: la especificación dice «el tramo que lo supera no se puede trazar» y conserva los anteriores (CA-05); con obra al instante y un solo comando por plano (extensión, regla 27) no hay tramos: se rechaza el trazo y la herramienta marca esa parte; partirlo es de las obras con colonos]`.
- [x] CA-39: recta a 45° por centros, pendiente 0,003: la solera baja 0,0042 m ± 0,0001 entre caras y V usa los `L_k`.
- [x] Sin soleras fijadas en el MVP: la función recibe la lista vacía y su firma ya la admite (OH9: un solo trazo) `[PREGUNTA: aplicada la recomendada: fijar la solera de un punto (extensión, regla 32) queda para después de lo jugable mínimo]`.

## Archivos
Producción: 2 (≤ 5).
- src/Simulation/HydraulicWorks/DitchBed.cs (nuevo)
- src/Simulation/HydraulicWorks/DitchReasons.cs (nuevo: los ids de rechazo de la acequia, que también usa la 005)
Tests: `tests/Simulation.Tests/HydraulicWorks/DitchBedTests.cs` (nuevo).

## Fuera de alcance
- Soleras fijadas e invertir sentido (herramienta, después de lo jugable mínimo).
- El montón de tierra (regla 4): ver «Fuera de alcance» de la 005.

## Deuda
- Ninguna conocida en archivos nuevos; `comprobar-deuda.ps1` en la fase 2.

## Qué cambia en el hash, la huella y el soak
Nada (función pura sin uso todavía).

## Dependencias
- Depende de: 001.
- Desbloquea: 005, 014.
- En paralelo con: 002, 004.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchBedTests"` con firmas vacías: fallan todos con `System.NotImplementedException : The method or operation is not implemented.` (`Resolve_FlatGround_LowersTheBedSixtyUnitsAFace`, `GroundOf_TwoCells_IsTheLowerOne`, …).
**Verde final** (lo rellena /dev-story): Batería de la rama (2026-12-29, con la 001 y la 003): rápidas de `TheGrass.sln`, 3677 + 11361 pasan, 0 fallan, 1 omitido; lentas en Release: `Content` 381, `Session` 37, `SimCli` 30, 0 fallan. `dotnet format --verify-no-changes` sin cambios. SimCli `--seed 1 --days 1` con río: día 1 12:00 `b51f042d117a7f13` (igual que la referencia), 24:00 `6afe0a3b8f8d1725`; `data_hash` `ba4cc911cac4a8af…`. Tras los arreglos de la revisión (`6cbc0970e`, 2026-12-29): rápidas 3677 + 11379 pasan, 0 fallan, 1 omitido; lentas en Release de `Content`, `Session` y `SimCli`, 448 pasan, 0 fallan; formato sin cambios; hash con río y `data_hash` iguales a los de arriba.
**Desviaciones**: el volumen esperado del caso de CA-39 estaba mal calculado a mano en el test (866 742 cm³ en vez de 866 373); se corrigió en un commit `test` aparte, antes del `feat`. `Resolve` tiene 5 parámetros (umbral orientativo: 4) porque la ficha pide también las soleras fijadas.
**Decisiones propias**: V en cm³ (`Volume`), sumado exacto y redondeado una vez al final; los redondeos van al más cercano, mitades hacia arriba; la caída usa el largo de la propia cara (`L_i`, F1); profundidad igual al máximo se acepta; pendiente negativa lanza `ArgumentOutOfRangeException` (la 005 debe rechazarla antes); una solera fijada lanza `NotSupportedException` en vez de ignorarse; `GroundOf` da la cota de la cara, para que herramienta y manejador usen la misma.

## Revisión de código
Revisión independiente `r1106-revision-datos` (`previa-r1104-acequia-datos.md`, 2026-12-29): CON DEFECTOS. Arreglados aquí, aprobadas en el repaso (2026-12-29) del revisor:
- Hallazgo 1 (desbordamiento con pendientes válidas): la solera se calcula en `Int128` con `Exact.Rounded`, sin copia local; una pendiente enorme acaba en `ditch_too_deep`. Fallo inicial: `System.OverflowException` en los cuatro casos nuevos.
- Hallazgo 2 (cadena no válida aceptada): `ArgumentException` si la cadena trae `Fault` o si no hay una cota por cara. Fallo inicial: `Assert.IsType() Failure: Value is null`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
