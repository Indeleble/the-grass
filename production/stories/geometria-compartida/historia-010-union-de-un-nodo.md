# Historia 010: Unión de caminos en un nodo, en forma canónica

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/dev-geometria-010
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 1; `interfaz/herramientas-de-trazado` (aprobada), «Geometría de uniones robusta»
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, matriz de uniones (T, X, Y, estrella, lateral, anchos distintos, CU-03, CU-04), invariante I9; criterios de ADR-0016 (validación 2)
**Requisitos**: TR-trazado-003
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D4
**Resumen del ADR**: plataforma con esquinas redondeadas y una tira por rama; todas las piezas comparten una lista de vértices `Mm2`; ramas en orden angular exacto desde el tramo de menor id, contornos antihorarios.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: uniones en forma canónica con lista de vértices compartida.
- Prohibido: huecos o solapes resueltos por tolerancia numérica; `float`.
- Límite: —

## Criterios de aceptación
- [x] CA-GEO010-1: GIVEN T, X, Y, estrella, lateral y anchos distintos WHEN se construyen THEN la suma de áreas de las piezas = área del contorno, en enteros (I9). — `Build_PiecesPartitionTheOutline` y los barridos `Build_*_Partitions` (ver la limitación en la revisión de código)
- [x] CA-GEO010-2: cada arista interior se usa dos veces en sentidos opuestos. — `Build_UsesEachInteriorEdgeTwiceInOppositeWays`
- [x] CA-GEO010-3: las mismas ramas en cualquier orden dan las mismas piezas y vértices. — `Build_DoesNotDependOnTheOrderOfTheBranches`
- [x] CA-GEO010-4: menos de 2 ramas o un ancho ≤ 0 lanzan `ArgumentException` (confirmado por el usuario, 2026-12-05). — `Build_FewerThanTwoBranches_Throws`, `Build_WidthNotPositive_Throws`
- [x] Determinismo: hash de piezas igual en dos construcciones. — `Build_Twice_GivesTheSameHash`
- [ ] Rendimiento: forma parte del fantasma (≤ 2 ms, se mide en la herramienta).

## Notas de implementación
- `union_radio_esquina_m` y `union_tangente_max_m` llegan tipados. El prototipo es referencia de casos, no código.

## Fuera de alcance
- Historia 011: compuestas, ids y límites. Historia 012: cota. Camino–acequia: historia 014.

## Archivos
- src/Simulation/Geometry/JunctionBuilder.cs
- src/Simulation/Geometry/JunctionPieces.cs
- src/Simulation/Geometry/SharedVertexList.cs
- tests/Simulation.Tests/Geometry/JunctionCatalog.cs
- tests/Simulation.Tests/Geometry/JunctionShapeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
- `dotnet test TheGrass.sln --filter "FullyQualifiedName~JunctionShapeTests"`: **142 fallan, 0 pasan** (`System.NotImplementedException` en `JunctionBuilder.Build` y `FindNarrowAngle`; `AngleReason` vacío).
- Fallos posteriores, cada uno con su test antes del arreglo: excepción «An item with the same key» con ramas en línea salvo el redondeo; plataforma degenerada en quiebros casi rectos; bordes que se cruzan en el interior de una curva.
**Verde final** (lo rellena /dev-story):
- `dotnet test TheGrass.sln`: **3579 + 491 pasan, 0 fallan** · `dotnet build` 0 advertencias · `dotnet format --verify-no-changes` sin cambios (2026-12-08).
- Soak: aplazado, no existe SimCli (respuesta del encargo). Captura: N/A (solo Simulation).

## Desviaciones y decisiones propias
- Ruta de tests corregida: `Geometria/` → `Geometry/`. Manifiesto: 2026-12-07f (el vigente).
- Sin subagentes (encargo): implementó la propia sesión.
- [PREGUNTA: aplicada la recomendada, margen de TD-156] Una pareja bajo el mínimo se admite si abrir cada extremo la tolerancia geométrica (1 mm) la lleva al mínimo. Alternativa: restar un margen angular fijo (p. ej. 0,05°) al convertir `junction_min_angle_deg` al cargar.
- [PREGUNTA: aplicada la recomendada, límites en esta historia] «Fuera de alcance» deja los límites a la 011, pero el encargo pide aplicar aquí el margen: se añade solo la comprobación de ángulo (`FindNarrowAngle`, motivo `junction_angle`). Ramas máximas, causas con parámetros y compuestas siguen en la 011. Alternativa: quitarla de aquí y llevarla a `JunctionLimits.cs`.
- [PREGUNTA: aplicada la recomendada, unión que no cabe] `Build` devuelve `null` si dos ramas salen en la misma dirección o una esquina llega al final de una rama. Falta el código de motivo para el evaluador (I1). Alternativa: devolverlo ya.
- [PREGUNTA: aplicada la recomendada, cambio de ancho en línea] Un ancho pasa al otro en un trapecio de largo igual a la diferencia de semianchos; igual si los bordes solo se encuentran más atrás que `union_tangente_max_m`. Alternativa: otra forma, definida en la especificación.
- «En línea»: la esquina quedaría dentro de la tolerancia geométrica; entonces no hay plataforma.
- El ángulo mínimo se comprueba en todas las parejas de ramas, no solo en las contiguas. Dos ramas del mismo tramo lanzan `ArgumentException`.
- Los 20° y el ancho de 3 m llegan en `JunctionAngleLimits`; sus claves de `data/` no existen ni están en el glosario.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: CHANGES REQUIRED · Archivos: JunctionBuilder.cs, JunctionPieces.cs, SharedVertexList.cs y sus tests
Comprobaciones automáticas OK · ADR-0016: DRIFT (punto 0) · Arquitectura CLEAN · TDD OK · Godot N/A · autorrevisión de la misma sesión que implementó.
0. **Obligatorio.** Camino oblicuo por el interior de una curva cerrada (radio 5,5–10 m): las piezas se solapan (392 de unas 9000 variantes sondeadas, ramas de 7 m; tamaño del solape sin medir). La esquina se calcula con las rectas tangentes. A 90° (CU-03) y con radios de 20 y 50 m pasa. — Consecuencia: contorno que se cruza, mal dibujo y huella dudosa. — Propuesta: llevarlo a la 011 (CU-08, uniones junto a curvas) con su test; alternativa: arreglarlo en esta historia.
1. `Build` da `null` sin motivo — Consecuencia: el evaluador no sabe qué causa mostrar — Propuesta: deuda (disparador: historia 011 o evaluador de caminos).
2. `FindNarrowAngle` y la comprobación de ángulo viven en el constructor — Consecuencia: la 011 puede duplicar los límites — Propuesta: deuda (disparador: historia 011, moverlos a `JunctionLimits.cs`).
3. `BranchAxis` (≈170 líneas) comparte archivo con `JunctionBuilder` y `Between` pasa de 30 líneas — Consecuencia: cuesta más leerlo — Propuesta: deuda (disparador: la próxima historia que toque el archivo; mover a `BranchAxis.cs`).
4. `FindNarrowAngle` muestrea los ejes curvos sin usarlos — Consecuencia: coste de más en el fantasma — Propuesta: deuda (disparador: medición del fantasma).
5. La tira llega hasta el otro extremo de la rama, con la tapa perpendicular a la última cuerda — Consecuencia: para ensamblar la red hay que cortar el tramo por sus dos nodos — Propuesta: deuda (disparador: historia 011).

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-002-predicados-exactos.md; production/stories/geometria-compartida/historia-005-muestreo-de-arcos.md
- Desbloquea: historias 011 y 012

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
