# Historia 021b: Paso de asentamiento en la creación

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r259-generacion-021ab
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado), regla 9
**Pruebas**: `pruebas.md` de generación (en borrador), CA-19a y CA-19b de punta a punta
**Requisitos**: TR-mapa-010, TR-agua-010
**ADR** (aprobados): ADR-0024 D1, D2, D3 y D6; ADR-0029 D7; ADR-0009 D13
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo por el orquestador, en el orden `validacion` → `generacion` → `asentamiento` → `campamento` → `fundadores`.
- Prohibido: decidir qué se asienta por tiempo real (ADR-0024 D6).

## Qué entrega
El paso real de la fase `Settlement`, en el sitio de `AbsentSettlementStep`: llama a la operación de la 021a sobre la sesión que el orquestador acaba de montar. `Game` y SimCli no se tocan: los dos crean la partida por `SessionCreation.Create`.

## Criterios de aceptación
- [x] **CA-19a de punta a punta** (`ACreatedGame_HasAVisibleSheetOnEveryChannelCellAtStep0`): `SessionCreation.Create` con la semilla `valle-1` y río devuelve una partida en el paso 0 en la que toda celda de `StaticWater.Channel` tiene lámina ≥ `visible_min_depth_m`.
- [x] **CA-19b de punta a punta** (`ACreatedGame_HasAVisibleSheetOnEveryPondCellAtStep0`): lo mismo para toda celda de `StaticWater.Pond`.
- [x] **D60 de punta a punta** (`ACreatedGame_HasItsChannelAndPondWetWithoutAStep`): en esa misma partida, sin dar pasos, cauce y charca están `Wet`.
- [x] **Sin río** (D104; `ACreatedGameWithoutItsRiver_HasNoWaterOnAnyCell`): la misma petición con `River = false` se entrega sin agua en ninguna celda, como hoy.
- [x] **Cargar no asienta** (`ALoadedGame_IsNotSettled`): cargar un guardado no ejecuta el paso; el hash de `water` es el guardado.
- [x] **El neutro desaparece** (`TheSettlementIsNoLongerANeutral`, `AbsentPortsTests`, `GameSessionTests`): `AbsentSettlementStep` no existe y `settlement` no está en `AbsentSystems`; `campamento` y `fundadores` siguen neutros.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada — el paso recibe la sesión montada por un cierre de `SessionCreation.Create` sobre su función `mount`]`. Así no se amplían `ICreationContext` ni `ICreationWorld`, que añadirían dos o tres archivos.
- Tests existentes que afirman el neutro y cambian con la historia: `SessionCreationTests`, `AbsentPortsTests`, `GameSessionTests`.
- La captura del río lleno en pausa es de render 026 (hoy bloqueada). Aviso para esa ficha: tiene que dibujar el agua **en el paso 0, en pausa**, cuando el solver ha recibido un `Load` y todavía no ha dado ningún paso.

## Hash y soak
- **Cambia el hash de toda partida nueva con río desde el paso 0**: el total y el del sistema `water` (lámina, R resúmenes pendientes y estados por celda), y con ellos todos los puntos posteriores. El terreno no cambia, ni el hash del valle. Con `--no-river` no cambia nada.
- El punto del día 1 12:00 de referencia deja de valer. Los demás sistemas se comparan uno a uno (`--per-system` o equivalente) con la ejecución de `main`: se espera que no diverjan; cualquier otra divergencia se explica antes de cerrar.
- **Soak: renovación de la línea base** `baseline-s1-d30.json`, con OK del usuario (30 días, A y B a la vez), y de ella sale `baseline-s1-d10.json`, que hoy no existe. La hace la principal, a ser posible junto con otra renovación pendiente.
- **Coste sin medir**: con el cauce lleno hay mucha más agua que calcular desde el primer paso. Antes de lanzar los 30 días se mide un día con río; si el tiempo por día se dispara, se para y se consulta.

## Fuera de alcance
- 021c: días del solver, CA-19c.
- Progreso y aborto de la creación (estado-de-la-partida 005).
- Dibujar el agua (render 026).

## Archivos
Reales: 4 de producción.
- `src/Simulation/Session/SessionCreationSteps.cs` (`SettlementStep`)
- `src/Simulation/Session/SessionCreation.cs` (lo pone en `Steps` y le da la sesión; `River = false` no asienta)
- `src/Simulation/Session/AbsentCreationSteps.cs` (se quita el neutro)
- `src/Simulation/Session/SessionPorts.cs` (se quita `settlement` de los ausentes)

Tests (no cuentan): `SessionSettlementCreationTests.cs` (nuevo, lento) y los de las notas: `SessionCreationTests`, `AbsentPortsTests`, `GameSessionTests`.

## Decisiones propias
- `SessionCreation.Steps(content, mounted, river)`: el paso recibe un `Func<GameSession>` y el valor de `River`; `Create` guarda la sesión que devuelve `mount` en una variable local que lee el cierre.
- `River = false` salta el asentamiento dentro del paso (no lo quita de la secuencia): la fase `Settlement` sigue existiendo, como exige el orquestador.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionSettlementCreationTests|FullyQualifiedName~SessionCreationTests|FullyQualifiedName~AbsentPortsTests|FullyQualifiedName~GameSessionTests"`, con `SettlementStep` sin comportamiento (firma) y el neutro aún en `Steps`:
```
ACreatedGame_HasAVisibleSheetOnEveryChannelCellAtStep0  Assert.Equal() Failure: Expected: 0  Actual: 3798  (celdas de cauce bajo el mínimo visible)
ACreatedGame_HasAVisibleSheetOnEveryPondCellAtStep0     Assert.Equal() Failure: Expected: 0  Actual: 598
ACreatedGame_HasItsChannelAndPondWetWithoutAStep        Assert.Equal() Failure: Expected: 0  Actual: 4396  (celdas que no están Wet)
TheSettlementIsNoLongerANeutral                         Assert.Null() Failure: Expected: null  Actual: typeof(AbsentSettlementStep)
Steps_AreOnePerPhaseInOrder_AndTheTwoWithNoSystemAreNeutrals  Collections differ: Expected SettlementStep  Actual AbsentSettlementStep
SessionCreationTests.AbsentSystems_ListsTheTwoStepsWithNoSystem  Assert.DoesNotContain() Failure: Item found in collection ("settlement")
AbsentPortsTests.AbsentSystems_WithTheDefaults_...      Collections differ at index 10: Expected "settler_transport"  Actual "settlement"
AbsentPortsTests.AbsentTypes_HaveNoStateNoHashAndNoInputs  Collections differ at index 17: Expected "AbsentSettlerMovement"  Actual "AbsentSettlementStep"
GameSessionTests.AbsentSystems_ListsEveryNeutralThatIsMounted  falla igual (lista sin "settlement")
```
Pasan ya, por ser invariantes de lo que el paso no debe tocar: sin río sin agua (`ACreatedGameWithoutItsRiver_HasNoWaterOnAnyCell`), mismo terreno, y cargar no asienta (`ALoadedGame_IsNotSettled`).
**Verde final** (lo rellena /dev-story): los 54 tests de las cuatro clases pasan; rápidas (`Category!=Slow`) 8496 pasan, 0 fallan; lentas de `Session` (30), `MapGeneration` (64) y `Water` (21) en verde. Build sin warnings, `dotnet format --verify-no-changes` limpio, `tools/comprobar-premisas.ps1` sin hallazgos.
**Hash y coste (SimCli, semilla 1, 1 día, `--per-system`, dos ejecuciones idénticas)**:

| Punto | Antes (021a = `main`) | Ahora |
|---|---|---|
| día 1 12:00, total | `6d3abf55e47410c0` | `b8dd4e089ab7259d` |
| día 1 12:00, `water` | (no medido, solo el total) | `dd1c84be0f5732bd` |
| día 1 24:00, total | `f7f59fff8f79e6dc` | `85298827815ebb70` |
| día 1 24:00, `water` | `56f4410dbbee2438` | `a45506bd1902b508` |

Los demás sistemas no divergen: a las 24:00 coinciden `commands`, `game.status`, `loop.clock`, `loop.deferred_day`, `resources`, `roads.network`, `settlers.*` y `world.*` (incluido `world.terrain` `1274227aa51cae1b`); solo cambia `water` y, con él, el total. Sin rechazos ni violaciones de conservación.
**Tiempo de un día con río lleno** (1080 pasos, `-c Release`, con otra sesión compilando): antes `total_ms=270371.6` (250,3 ms por paso); ahora `218170.4` y `220944.3` (202,0 y 204,6 ms por paso), con `create_ms` 4357–4487 (antes 4074). No se dispara: no sube. La diferencia hacia abajo es ruido de carga de la máquina, no una mejora; el soak no debería alargarse por esto.

## Dependencias
- Depende de: [021a](historia-021a-agua-asentada-en-la-raiz.md) (Lista, sin implementar).
- Desbloquea: [021c](historia-021c-dias-del-solver-en-el-asentamiento.md); ver el río lleno con render 026.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED · Archivos: `SessionCreationSteps.cs`, `SessionCreation.cs`, `AbsentCreationSteps.cs`, `SessionPorts.cs`
Filtro previo: build sin warnings, format limpio, rápidas y lentas de `Session`, `MapGeneration` y `Water` en verde, `comprobar-premisas.ps1` sin hallazgos. Arquitectura (sin Godot, sin azar ni reloj, orden de fases del orquestador respetado, sin valores de diseño) y TDD (test `aea673c3` antes de la implementación `248bd57c`) limpios; cada criterio tiene su test. Sin cambios obligatorios ni sugerencias.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo); bateria 2026-12-18 PASS
