# Historia 014: Acequias: del trazo a las caras

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha (desbloqueada por S-7d el 2026-12-03: TFx cumple la carga de estrés, +2,9 %; nota posterior de ADR-0020)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/geometria-compartida-014-acequias-caras-y-uniones
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md` (estado: aprobado), regla 32 (trazado libre de acequias)
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas-extension.md` (casos de acequias); ADR-0020 «Criterios de validación» 7 (parte de resolución)
**Requisitos**: TR-trazado-009 (E2), TR-trazado-012 (acequias)
**ADR**: ADR-0020 — Canales y obras hidráulicas (estado: aprobado), D2, D9, D10; ADR-0016 — Geometría compartida (estado: aprobado), D3, D4, D5 y nota del 2026-12-03
**Resumen del ADR**: función pura y entera que resuelve el trazo canónico a la cadena de caras: largo total `T` en mm, reparto `L_k` = `T/n`, regla de la esquina exacta y de la ida y vuelta, sin largo mínimo ni fusión de caras.
**Versión del ADR**: ADR-0020 2026-12-03; ADR-0016 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: formas a caras solo con la resolución de `Simulation.Geometry`, la misma para la herramienta y el manejador.
- Prohibido: `float`; valores de diseño en el código (radio mínimo en `data/`).
- Límite: referencia de ADR-0020, ~35 µs por trazo.

## Criterios de aceptación
- [x] CA-G014-1: GIVEN un trazo de rectas y arcos THEN la polilínea en mm parte los arcos por mitades hasta 10 mm de flecha y `T` es la suma de segmentos, cada uno redondeado una sola vez con `GeoRound`.
- [x] CA-G014-2: GIVEN la polilínea THEN las caras son sus cruces con la rejilla (celdas semiabiertas de 2000 mm) ordenados por fracción exacta; en una esquina exacta manda la celda cuyo centro queda más cerca y, en empate, la de menor índice.
- [x] CA-G014-3: GIVEN un trazo que vuelve por la cara que acaba de cruzar THEN se quitan la excursión y sus dos cruces y su largo sigue en `T`.
- [x] CA-G014-4: GIVEN n caras THEN `L_k` = ⌊T·(k+1)/n⌋ − ⌊T·k/n⌋ y la suma es `T` en todo trazo; CA-39 de obras hidráulicas con el trazo de centro a centro da 1,414 m ± 0,001 a 45°.
- [x] CA-G014-5: GIVEN un trazo que vuelve a pasar por una cara propia THEN el resultado es `cara_con_canal`; GIVEN una cara ya ocupada por otra obra (lector de prueba) THEN `cara_ocupada`.
- CA-G014-6: **trasladado** (decisión del usuario, 2026-12-03) a la primera historia del núcleo del agua, que tendrá el solver de GPU y su banco: repetir sin acequias a 4 km que TFx cueste ≤ 5 % más que el núcleo sin canales y ≤ 0,5 puntos más que TF (S-7d midió +1,4 % y 0,6 puntos); si no cumple, se consulta al usuario.
- [x] Determinismo: mismo trazo, misma cadena, en cualquier equipo. (enteros exactos; ChannelFacesTests)
- [ ] Rendimiento: coste de resolver un trazo anotado.

## Notas de implementación
- La unión acequia–acequia no es otra primitiva: cada acequia es su trazo, con su `T`; la celda común se deriva de la tabla de caras (D2), que es de la rejilla.
- El radio mínimo (`radio_curva_min_acequia_m`, 2 m, rango 2–50) entra como parámetro; el dato lo crea la historia de obras hidráulicas.

## Fuera de alcance
- Comando y comparación de la lista de caras en el manejador, solera F1, tabla de caras, estado y reconstrucción de la cadena (obras hidráulicas y rejilla). Hidráulica, conducto y compuerta. Forma visible (ADR-0017).

## Archivos
- src/Simulation/Geometry/ChannelResolve.cs
- src/Simulation/Geometry/ChannelChain.cs
- src/Simulation/Geometry/ChannelWalker.cs
- src/Simulation/Geometry/GridResolve.cs (solo `partial`)
- tests/Simulation.Tests/Geometry/ChannelFacesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometria/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~ChannelFacesTests"` — los 16 tests de `ChannelFacesTests` fallan con `System.NotImplementedException : The method or operation is not implemented.` (firma `GridResolve.ResolveChannel` sin comportamiento).
**Verde final** (lo rellena /dev-story):
`dotnet test --filter ChannelFacesTests` — 16 pasan, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` OK. Batería completa: 6458 de 6459 en Simulation.Tests y 1023 en Presentation.Tests; el único fallo, `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo), pasa solo y es ajeno a esta historia (intermitente bajo la carga de la batería; 7 min).
**Corrección del test:** el test de 45° esperaba `[1414,1414,1414,1414]`, pero T = 5657 y el reparto de CA-G014-4 da `[1414,1414,1414,1415]`; corregido en commit aparte antes de implementar.
**Soak:** aplazado (no existe SimCli). **Rendimiento:** sin medir; queda para la historia del banco del agua.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] «Celda cuyo centro queda más cerca» (CA-G014-2): se mide la distancia del centro al segmento que sale de la esquina (producto vectorial exacto en enteros); en empate, menor índice. Con puntos de control sobre una esquina da lo mismo que sin ellos.
- Un punto sobre una línea de la rejilla es de la celda de índice mayor; un trazo que solo toca una línea y vuelve no cruza nada.
- `FaceTooLong`: el reparto de una cara que no cabe en `ushort`. Con fallo, `Faces` queda vacío y `LengthMm` es T (`0` fuera del mapa).
- Fuera del mapa: algún vértice de la polilínea con coordenada fuera de `[0, celdas·2000)`.
- `ChannelWalker.cs` es un cuarto archivo de `src/` (3 en la historia + 1; ≤ 6) y la ruta de los tests es `tests/Simulation.Tests/Geometry/`.

## Revisión de código
Autorrevisión (`/revisar-codigo`, sesión sin ventana), sin defectos:
- Arquitectura: solo `Simulation`, sin Godot; sin `float`; sin valores de diseño (el 2000 es `CellSizeMm`, constante técnica existente); el radio mínimo no entra aquí.
- Determinismo: enteros y `Int128`/`long` exactos para el orden de cruces; un solo redondeo por cuerda con `GeoRound`; `HashSet` solo para pertenencia, sin iterarlo.
- Código limpio: métodos cortos; `ChannelWalker` de unas 190 líneas.
- Sugerencia pendiente: medir el coste por trazo (~35 µs de ADR-0020) cuando exista el banco.

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-006-ajuste-del-trazo-libre-de-caminos.md; historia-007-celdas-de-una-forma-e1.md
- Desbloquea: comandos de acequias

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-12 · **Criterios**: CA-G014-1 a 5 y determinismo (CA-G014-6 trasladado; el coste por trazo, sin medir, TD-418) · **Desviaciones**: sin soak (no hay línea base; decisión del usuario del 2026-12-04) · **Evidencias**: `ChannelFacesTests`; build y format limpios; tests sobre `6371e8c7`, 7632 de 7634 (1 omitido; el único fallo, el presupuesto de tiempo del azar, pasa solo)
**Revisión**: autorrevisión sin defectos (arriba) · **Captura**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» · se quedan como `[PREGUNTA: aplicada la recomendada]`, 2026-12-12.
