# Historia 012: Cota de la plataforma y rampas de las ramas

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-geometria
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 1 (U1)
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, CA-42 y matriz de uniones (ladera); criterios de ADR-0016 (validación 2)
**Requisitos**: TR-trazado-003
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D4 «Cota»
**Resumen del ADR**: la plataforma es un plano inclinado, horizontal de lado y en rampa en el sentido de la ladera, definido por tres enteros; la rasante llega en `union_rampa_m`; `double` y redondeo a 0,1 mm.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: alturas `int32` en 0,1 mm; `GeoRound`.
- Prohibido: trascendentes.
- Límite: —

## Criterios de aceptación
- [x] CA-GEO012-1: GIVEN una ladera THEN la plataforma es horizontal de lado y en rampa en el sentido de la ladera; en llano, horizontal. — `Of_FlatGround_GivesALevelPlatform`, `Of_Hillside_PutsThePlatformOnAPlaneSlopingWithTheGround`, `HeightAt_AcrossTheSlope_IsLevel`
- [x] CA-GEO012-2: los vértices compartidos tienen una sola altura; cada rama llega a la plataforma en `union_rampa_m` sin salto. — `Of_AnyJunction_GivesOneHeightPerSharedVertex`, `HeightOnStrip_AlongTheRamp_…WithoutAJump`, `Of_BranchShorterThanTheRamp_…`
- [x] CA-42 (parte de dominio): GIVEN una unión con un camino existente THEN manda su cota y se informa `manda_camino_existente`. — `Of_JunctionWithAnExistingRoad_TakesItsHeightAndSaysSo` (código `existing_road_prevails`)
- [x] CA-GEO012-4: `union_rampa_m` ≤ 0 lanza `ArgumentOutOfRangeException`. — `Of_RampNotPositiveOrNegativeMaximumRise_Throws`
- [x] Determinismo: alturas iguales en dos construcciones. — `Of_Twice_GivesTheSameHeights`
- [x] Rendimiento: sin presupuesto propio.

## Notas de implementación
- Las alturas del terreno llegan como entrada: no se lee la rejilla.

## Fuera de alcance
- Rasante y cortes: caminos y terraformación.

## Archivos
- src/Simulation/Geometry/JunctionElevation.cs (nuevo)
- src/Simulation/Geometry/JunctionBuilder.cs
- src/Simulation/Geometry/JunctionPieces.cs
- tests/Simulation.Tests/Geometry/JunctionElevationTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometria/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con solo las firmas, `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~JunctionElevationTests"` (2026-12-10):
```
System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Geometry.JunctionElevation.Of(...) JunctionElevation.cs
Con error! - Con error: 76, Superado: 0, Omitido: 0, Total: 76
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` (2026-12-10): Simulation 4363 y Presentation 605, 0 fallos; build sin warnings; `dotnet format --verify-no-changes` limpio. Commits: test `6cee0648` → feat `a7e3506e`.

## Desviaciones
- Soak aplazado: no existe SimCli.
- Los tests van en `tests/Simulation.Tests/Geometry/` (como el resto), no en `Geometria/`.
- Un archivo más de los previstos: `JunctionPieces.cs` guarda el eje y el corte de cada rama.
- El plano se calcula en enteros exactos, no en `double` como dice ADR-0016 D4. Pendiente de la sesión principal: decidir si D4 se anota (el ADR no se ha tocado).
- Manifiesto 2026-12-08b (la historia nació con 2026-12-03c).

## Decisiones
- Decidido (2026-12-10): el terreno entra como un plano en el nodo (cota y subida por millón hacia +X y +Z); lo ajusta quien lee la rejilla.
- Decidido (2026-12-10): la plataforma limita su pendiente a la máxima del tipo (caminos, regla 1, U1), acortando la subida en la misma dirección.
- Decidido (2026-12-10): con un camino existente manda su cota en el nodo; la inclinación sigue siendo la del terreno. El motivo se informa siempre que hay camino existente.
- Decidido (2026-12-10): la rampa es lineal desde el corte de la rama; en una rama más corta que `union_rampa_m` se acorta para llegar al perfil en su extremo.
- Decidido (2026-12-10): el perfil propio de cada rama lo aporta quien llama, por `IBranchProfile` (rasante y cortes quedan fuera).

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS · Autorrevisión (la misma sesión que implementó) · Archivos: JunctionElevation, JunctionBuilder, JunctionPieces
1. Las tiras no tienen vértices donde acaba la rampa — Consecuencia: una malla que solo interpole `VertexHeights` reparte la rampa por toda la tira — Propuesta: deuda (disparador: malla de caminos; debe subdividir y llamar a `HeightOnStrip`).
2. Un vértice compartido por dos tiras absorbidas toma la cota de la primera — Consecuencia: `HeightOnStrip` de la otra puede dar otra cota en ese punto — Propuesta: deuda, junto a TD-245.
3. Cada unión hace su rampa sin mirar la del otro extremo del tramo — Consecuencia: en un tramo más corto que los dos cortes y las dos rampas, las cotas intermedias pueden no casar — Propuesta: deuda (disparador: evaluador de caminos).
4. `junction_ramp_m` no está en `data/logistics/roads/junctions.jsonc` — Consecuencia: el evaluador no tiene de dónde leerlo — Propuesta: deuda (disparador: carga de las uniones en el evaluador).
5. `JunctionBuilder.cs` supera las 600 líneas (ya las superaba) — Consecuencia: cuesta de leer — Propuesta: deuda (sacar `BranchAxis` a su archivo en un commit de refactor).

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-010-union-de-un-nodo.md
- Desbloquea: evaluador de caminos

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica.)
- [ ] /revisar-codigo aprobado. (No ejecutado: autorrevisión en línea, aceptada por el usuario.)

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 6 de 6 · **Desviaciones**: soak aplazado porque no existe SimCli (NOT ASSESSED, aceptada); `JunctionPieces.cs` no estaba previsto (3 archivos de código); plano en enteros exactos y no en `double` (ADR-0016 D4); sin `/revisar-codigo` · **Evidencias**: `tests/Simulation.Tests/Geometry/JunctionElevationTests.cs`; test `6cee0648` antes de feat `a7e3506e`; al cerrar, con `main` fusionado: build sin warnings, 4417 + 605 en verde, `dotnet format` limpio
**Revisión**: APPROVED WITH SUGGESTIONS (autorrevisión en línea, sin contexto limpio ni skill `/revisar-codigo`) · **Captura revisada por**: N/A
**Deuda de la revisión**: sugerencia 1, TD-304; 2, TD-305; 3, TD-306; 4, TD-307; 5, TD-247 (ya anotada).
## Decisiones fuera del diseño
- El terreno entra como un plano en el nodo (`JunctionElevation.cs`) · se queda, 2026-12-10
- La plataforma no supera la pendiente máxima del tipo de camino (`JunctionElevation.cs`) · se queda, 2026-12-10
- Con un camino existente se toma su cota y la inclinación es la del terreno (`JunctionElevation.cs`) · se queda, 2026-12-10
- Rampa lineal, que se acorta en una rama corta (`JunctionElevation.cs`) · se queda, 2026-12-10
- El perfil de cada rama lo aporta quien llama, `IBranchProfile` (`JunctionElevation.cs`) · se queda, 2026-12-10
