# Historia 003: Talud y muro como fórmulas (F4, F5)

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r66-terraformacion
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 8, F4 y F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-11, CA-12, CA-13, CA-14, CA-79
**Requisitos**: TR-terra-003 (resultado exacto; el talud no tiene TR propio, TR-terra-005 es el rango de la altura)
**ADR**: ADR-0004 (estado: aprobado)
**Resumen del ADR**: sin trigonometría de coma flotante en el resultado: las tangentes se obtienen con las funciones deterministas.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: roca a 90° sin calcular la tangente; mismo resultado en todos los equipos.
- Prohibido: `Math.Tan` en estado.
- Límite: ninguno.

## Criterios de aceptación
- [x] CA-11: Δh 0 → 0; limo 25°, Δh 2 → 4,29 m; 10° → 11,34 m; grava 35° → 2,86 m; roca → 0. (`Width_on_flat_ground`, `No_drop_needs_no_batter_even_on_a_steeper_slope`)
- [x] CA-12: ladera uniforme: 19,5 m, 2,41 m, no aterriza a 24,99°, 25° y 30°; 23,08° sí y 23,09° no. (`Width_on_a_uniform_slope`, `A_batter_that_does_not_meet_the_ground_has_no_width`, `With_a_wall_the_same_drop_holds_on_that_slope`)
- [x] CA-13: perfil por estratos: 5,00 m, 15,72 m, 3,57 m con pared de roca de 1 m. (los cinco tests de estratos; la pared de roca como entidad es de la historia 013: aquí solo su ancho 0)
- [x] CA-14: alturas máximas de muro por material y el talud del exceso. (`A_wall_holds_up_to_its_maximum_and_leaves_the_rest`, `The_rest_above_the_wall_is_battered`)
- [x] CA-79: relleno de limo sobre ladera de 20° con `ancho_talud_max_m` 50: Δh 5,1 m aterriza y 5,2 m no. (`A_fill_of_5_1_m_over_a_20_degree_slope_lands`, `A_fill_of_5_2_m_over_a_20_degree_slope_does_not_land`)

## Notas de implementación
- Las pendientes entran como razones exactas (rise/run), no como grados en coma flotante.

## Fuera de alcance
- El talud sobre la rejilla (005).

## Archivos
- src/Simulation/World/Terraforming/Batter.cs
- src/Simulation/World/Terraforming/RetainingWallProfile.cs (la altura del muro reutiliza `WallMaterial.HeightUnits`)
- tests/Simulation.Tests/World/Terraforming/BatterTests.cs

## Desviaciones y decisiones
- La dependencia 001 estaba `Implementada`, no `Hecha` (ya integrada en `main`): se sigue asumiéndolo.
- Manifiesto 2026-12-08b → 2026-12-12b: sin reglas nuevas para Funcionalidad; solo se actualiza la versión.
- Sin soak (no hay usuario del código nuevo en el paso de simulación; anotado por decisión del 2026-12-04).
- Decisiones propias: el ancho se devuelve en metros como `double?` (`null` = no aterriza); un estrato con ángulo ≥ 90° es roca (ancho 0); el ángulo de relleno (θ_min) lo pone quien llama.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BatterTests"` sobre las firmas: todos los casos de `BatterTests` fallan con `System.NotImplementedException` en `Batter.WidthM` y `RetainingWallProfile.Of` (p. ej. `Rock_under_silt_is_vertical`, `The_rest_above_the_wall_is_battered`).
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` sin warnings, `dotnet format --verify-no-changes` limpio, `dotnet test TheGrass.sln`: Simulation 7429/7429 y Presentation 1119/1119.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `Batter.cs`, `RetainingWallProfile.cs`, `BatterTests.cs`
1. La tangente en grados (`Batter.Tangent`) repite la de `MapGeneration` (`WadiSection`, `Outcrops`, `ValleyProfile`). — Consecuencia: un cambio de la forma de calcularla hay que hacerlo en cuatro sitios, y un bit distinto cambia resultados. — Propuesta: deuda (disparador: la próxima historia que toque `MapGeneration` o necesite otra copia); unificarla toca archivos fuera de esta historia.

## Dependencias
- Depende de: production/stories/terraformacion/historia-001-parametros-en-datos.md y production/stories/numeros-exactos/historia-008-detmath-trig-potencias-conversion.md
- Desbloquea: historia 005 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
