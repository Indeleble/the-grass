# Historia 014: Acequias: del trazo a las caras

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso (desbloqueada por S-7d el 2026-12-03: TFx cumple la carga de estrés, +2,9 %; nota posterior de ADR-0020)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/geometria-compartida-014-acequias-caras-y-uniones
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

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
- [ ] CA-G014-1: GIVEN un trazo de rectas y arcos THEN la polilínea en mm parte los arcos por mitades hasta 10 mm de flecha y `T` es la suma de segmentos, cada uno redondeado una sola vez con `GeoRound`.
- [ ] CA-G014-2: GIVEN la polilínea THEN las caras son sus cruces con la rejilla (celdas semiabiertas de 2000 mm) ordenados por fracción exacta; en una esquina exacta manda la celda cuyo centro queda más cerca y, en empate, la de menor índice.
- [ ] CA-G014-3: GIVEN un trazo que vuelve por la cara que acaba de cruzar THEN se quitan la excursión y sus dos cruces y su largo sigue en `T`.
- [ ] CA-G014-4: GIVEN n caras THEN `L_k` = ⌊T·(k+1)/n⌋ − ⌊T·k/n⌋ y la suma es `T` en todo trazo; CA-39 de obras hidráulicas con el trazo de centro a centro da 1,414 m ± 0,001 a 45°.
- [ ] CA-G014-5: GIVEN un trazo que vuelve a pasar por una cara propia THEN el resultado es `cara_con_canal`; GIVEN una cara ya ocupada por otra obra (lector de prueba) THEN `cara_ocupada`.
- CA-G014-6: **trasladado** (decisión del usuario, 2026-12-03) a la primera historia del núcleo del agua, que tendrá el solver de GPU y su banco: repetir sin acequias a 4 km que TFx cueste ≤ 5 % más que el núcleo sin canales y ≤ 0,5 puntos más que TF (S-7d midió +1,4 % y 0,6 puntos); si no cumple, se consulta al usuario.
- [ ] Determinismo: mismo trazo, misma cadena, en cualquier equipo.
- [ ] Rendimiento: coste de resolver un trazo anotado.

## Notas de implementación
- La unión acequia–acequia no es otra primitiva: cada acequia es su trazo, con su `T`; la celda común se deriva de la tabla de caras (D2), que es de la rejilla.
- El radio mínimo (`radio_curva_min_acequia_m`, 2 m, rango 2–50) entra como parámetro; el dato lo crea la historia de obras hidráulicas.

## Fuera de alcance
- Comando y comparación de la lista de caras en el manejador, solera F1, tabla de caras, estado y reconstrucción de la cadena (obras hidráulicas y rejilla). Hidráulica, conducto y compuerta. Forma visible (ADR-0017).

## Archivos
- src/Simulation/Geometry/ChannelResolve.cs
- src/Simulation/Geometry/ChannelChain.cs
- tests/Simulation.Tests/Geometria/ChannelFacesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometria/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~ChannelFacesTests"` — los 16 tests de `ChannelFacesTests` fallan con `System.NotImplementedException : The method or operation is not implemented.` (firma `GridResolve.ResolveChannel` sin comportamiento).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-006-ajuste-del-trazo-libre-de-caminos.md; historia-007-celdas-de-una-forma-e1.md
- Desbloquea: comandos de acequias

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
