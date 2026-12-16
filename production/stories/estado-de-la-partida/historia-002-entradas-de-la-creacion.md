# Historia 002: Entradas de la creación: semilla y tamaño

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r46-partida
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), reglas 2 y 3; casos 1 y 2
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-03, CA-05
**Requisitos**: TR-partida-??? (ninguna fila cubre solo la validación de entradas)
**ADR**: ADR-0009 — Generación del mapa (D7, aprobado); ADR-0005 (aprobado)
**Resumen del ADR**: la semilla llega ya recortada y normalizada a NFC por la capa de entrada; `Simulation` no la toca.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: parámetros y tamaños válidos de `data/`.
- Prohibido: `Simulation` normaliza o recorta la semilla; `DateTime` o `Random`.
- Límite: —

## Criterios de aceptación
- [x] CA-03 (dominio): GIVEN semilla vacía WHEN se intenta crear THEN se rechaza, no se usa semilla oculta y no cambia el estado. — `Validate_BlankSeed_IsRejectedWithTheBlankSeedReason` (el validador es puro; el extremo a extremo, historias 004 y 005)
- [x] CA-05: tamaño 6000 m se rechaza; 4000 m se admite. — `Validate_WithTheSizeOfTheBaseGame_AdmitsOnlyFourKilometres`, `Validate_SizeNotOffered_IsRejectedWithTheSizeReason`
- [x] CA-EST002-3: nula lanza `ArgumentNullException`; vacía o solo espacios, rechazo con código estable (resultado, no excepción); «abc» y «ABC» son distintas; el texto se guarda tal cual; `default` de las entradas no es válido (confirmado por el usuario, 2026-12-05: tratar el texto de solo espacios como vacío sin recortarlo). — `Constructor_NullSeed_Throws`, `Validate_DefaultRequest_Throws`, `Request_SeedsDifferingOnlyInCase_AreDifferent`, `Seed_IsKeptAsReceived`, `RejectionReasons_AreStableOwnerIds`
- [x] Determinismo: sin azar. — código sin RNG ni reloj
- [x] Rendimiento: sin impacto. — validación única al crear

## Notas de implementación
- CA-02 (espacios) es de la capa de entrada (Presentación y SimCli, ADR-0009 D7). El sorteo de la semilla propuesta es de `src/Game`.
- El tamaño válido del MVP es dato.

## Fuera de alcance
- Pantalla de creación.

## Archivos
- src/Simulation/GameStatus/CreationRequest.cs
- src/Simulation/GameStatus/CreationValidator.cs
- tests/Simulation.Tests/Partida/CreationRequestTests.cs

## Decisiones propias
- No se crean `data/game/setup/creation.jsonc` ni su esquema: el tamaño válido ya es dato (`map_size_m` de `map_generation`, su dueño) y repetirlo rompe «un parámetro, un dueño» (ADR-0007, D8). `CreationValidator` recibe el tamaño ofrecido en el constructor. Sin binding nuevo ni cambios en `BaseGameContent`. `[PREGUNTA: aplicada la recomendada: no crear el archivo hasta que la creación tenga un parámetro propio (colonos, edades o campamento)]`
- Motivos de rechazo: `CreationValidator.BlankSeed` = 1 y `MapSizeNotOffered` = 2, como `ReasonCode` propios (positivos).
- «Solo espacios» es cualquier texto en blanco (`string.IsNullOrWhiteSpace`): incluye tabuladores y saltos de línea.
- `CreationRequest` es un `record` de clase: `default` es `null` y el validador lanza `ArgumentNullException`.

## Desviaciones
- La lista de archivos de la historia incluía `data/game/setup/` (ver Decisiones propias).
- Sin `/soak-test` (indicado por el usuario; la historia no toca el paso de simulación).
- `/story-readiness` no consta ejecutado. El espacio de nombres es `TheGrass.Simulation.Session`, el de la historia 001 en la misma carpeta.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Partida/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~CreationRequestTests"` → `Con error: 22, Superado: 0, Total: 22`; todos con `System.NotImplementedException` en `CreationRequest..ctor` o en los miembros de `CreationValidator`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Presentation.Tests 1119 superadas; Simulation.Tests 7036 superadas, 1 omitida, 0 fallos. `dotnet build` sin warnings y `dotnet format --verify-no-changes` en verde. Commits: test `b587b88a` → feat `18db4d38`.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CreationRequest.cs, CreationValidator.cs, CreationRequestTests.cs (revisión en la misma sesión, sin especialistas)
1. CA-03 «no se crea partida ni cambia el estado» solo está cubierto en el validador, que es puro; nada obliga todavía a usarlo, y `MapGenerator` solo rechaza la semilla vacía, no la de solo espacios. — Consecuencia: si el orquestador no llama al validador, una semilla en blanco crea partida. — Propuesta: historias 004 y 005 (paso `validacion`, ADR-0024 D1, con test de extremo a extremo).

## Dependencias
- Depende de: production/stories/estado-de-la-partida/historia-001-maquina-de-estados.md; production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Carpeta `data/game/setup/`: autorizada (D22 del 2026-12-12).
- Desbloquea: historia 004

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
