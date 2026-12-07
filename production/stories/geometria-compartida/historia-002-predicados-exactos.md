# Historia 002: Predicados enteros exactos

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-002
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), «Geometría de uniones robusta»
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, matriz de uniones (degenerados); criterios de ADR-0016 (D2)
**Requisitos**: TR-trazado-003
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D2; ADR-0004 (D10)
**Resumen del ADR**: orientación, lado, punto en polígono, orden angular y comparaciones con ángulos mínimos se deciden en enteros exactos (`long`/`Int128`); los ángulos de `data/` se convierten a un par entero.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: decisiones discretas en enteros exactos.
- Prohibido: decidir con ángulos o distancias de trascendentes.
- Límite: coordenadas hasta 8 000 000 mm sin desbordar.

## Criterios de aceptación
- [ ] CA-GEO002-1: GIVEN puntos en los extremos del mapa (0 y 8 000 000) WHEN se calcula orientación y lado THEN no desborda y da el signo exacto, incluido el colineal (0).
- [ ] CA-GEO002-2: punto en polígono distingue dentro, fuera y sobre el borde, también en un vértice.
- [ ] CA-GEO002-3: orden angular de ramas por cuadrante y producto vectorial; dos direcciones idénticas dan empate explícito.
- [ ] CA-GEO002-4: GIVEN un ángulo mínimo de `data/` WHEN se comparan dos ramas a ese ángulo, 0,01° menos y 0,01° más THEN decide sin trascendentes en la comparación.
- [ ] CA-GEO002-5: un ángulo fuera de (0°, 180°) al convertirlo lanza `ArgumentOutOfRangeException` (confirmado por el usuario, 2026-12-05); un vector nulo, `ArgumentException`.
- [ ] Determinismo: la conversión del ángulo usa `DetMath`.
- [ ] Rendimiento: sin asignaciones.

## Notas de implementación
- `long` para productos de diferencias; `Int128` con tres factores.

## Fuera de alcance
- Intersecciones derivadas: historias 005 y 010.

## Archivos
- src/Simulation/Geometry/Predicates.cs
- src/Simulation/Geometry/IntegerAngle.cs
- tests/Simulation.Tests/Geometry/PredicatesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~Geometry.PredicatesTests"`, con solo las firmas:
`Con error: 60, Superado: 0, Total: 60`. Motivo en todos: `System.NotImplementedException` en `Predicates` o `IntegerAngle` (en los `Assert.Throws`, «Actual: typeof(System.NotImplementedException)»).

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-001-puntos-en-milimetros-y-redondeo.md; production/stories/numeros-exactos/historia-008-detmath-trig-potencias-conversion.md
- Desbloquea: historias 007, 009, 010, 011

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
