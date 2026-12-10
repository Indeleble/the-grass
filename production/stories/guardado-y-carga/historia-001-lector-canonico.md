# Historia 001: Lector canónico: rechazos y valores límite

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/cadena-guardado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»
**Pruebas**: criterios de ADR-0012 (D1 importación; validación 3 y 5)
**Requisitos**: TR-guardado-002
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D1; ADR-0002 (D11, aprobado)
**Resumen del ADR**: la importación lee con el reverso del escritor canónico del hash, valida y rechaza como corrupto lo que no cumple.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: escritor canónico; `ImportState` valida y rechaza.
- Prohibido: `NaN` o infinito en el estado; estado de azar guardado; un segundo lector canónico.
- Límite: —

## Criterios de aceptación
- [x] CA-GUA001-1: GIVEN valores límite de cada tipo (`long`, `int`, `byte`, `bool`, `Int128`, `double`, texto, bytes, contador) escritos con el escritor canónico WHEN se leen THEN son idénticos bit a bit.
- [x] CA-GUA001-2: `NaN` o infinito al leer un `double`, un `bool` distinto de 0/1, un contador negativo, un texto que no es UTF-8 válido o un final prematuro lanzan `InvalidDataException` (confirmado por el usuario, 2026-12-05: el tipo de excepción; ADR-0012 no lo fija).
- [x] CA-GUA001-3: un contador mayor que los bytes restantes se rechaza antes de reservar memoria.
- [x] CA-GUA001-4: texto vacío es válido y distinto de ausente; no hay nulos.
- [x] Determinismo: la lectura no depende de la cultura ni del equipo.
- [x] Rendimiento: sin asignaciones en los tipos escalares.

## Notas de implementación
- `ICanonicalReader` y `CanonicalReader` los crea comandos 013 en `src/Simulation/Hashing/`: aquí no se crea otro, se endurece. Primer rojo: los criterios que el lector de la 013 aún no cumpla.
- Interfaz de ADR-0012 «Interfaces». El formato de cada tipo es el que ya fija el escritor canónico (ADR-0002 D11): no se cambia.

## Fuera de alcance
- Historia 002: `ISavableState`. Cabecera y bloques: historias 006 a 008.

## Archivos
- src/Simulation/Hashing/ICanonicalReader.cs
- src/Simulation/Hashing/CanonicalReader.cs
- src/Simulation/Hashing/CanonicalWriter.cs (añadido: el codificador UTF-8 estricto pasa a `internal` para que lo use el lector)
- tests/Simulation.Tests/Guardado/CanonicalReaderTests.cs
- tests/Simulation.Tests/Hashing/CanonicalReaderTests.cs (datos de un test de la 013)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): 2026-12-10, `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~Guardado.CanonicalReaderTests"` → `Pruebas totales: 44 · Correcto: 30 · Incorrecto: 14`. Los 14, «Assert.Throws() Failure: No exception was thrown · Expected: InvalidDataException»: `ReadDouble_NotFinite_IsInvalidData` (5), `ReadBoolean_OtherThanZeroOrOne_IsInvalidData` (2), `ReadCount_AboveTheBytesLeft_IsInvalidData` (2) y `ReadString_NotValidUtf8_IsInvalidData` (5). Los otros 30 caracterizan lo que el lector de comandos 013 ya cumplía.
**Verde final** (lo rellena /dev-story): 2026-12-10, `dotnet test TheGrass.sln` → 4.351 de Simulation y 605 de Presentation, 0 fallos (los medidores de rendimiento, omitidos como siempre); build sin avisos; `dotnet format --verify-no-changes` limpio.
**Criterios → tests** (`Guardado/CanonicalReaderTests`): GUA001-1 `*_OfALimitValue_*`, `*_OfALimitText_*`, `ReadString_OfALongText_*`, `ReadBytes_OfAnyLength_*`, `ReadCount_NotAboveTheBytesLeft_*` · GUA001-2 `*_IsInvalidData*` (el contador negativo, en `Hashing/CanonicalReaderTests.ReadCount_Negative_IsInvalidData`) · GUA001-3 `ReadCount_AboveTheBytesLeft_IsInvalidData` · GUA001-4 `ReadString_OfALimitText_GivesItBack("")`, `Read_FromNoData_*` · Determinismo `Read_UnderAnotherCulture_*` · Rendimiento `Read_OfTheScalarTypes_AllocatesNothing`.

## Desviaciones
- `/soak-test` aplazado: no existe SimCli (decisión del usuario).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-08b (la vigente).
- Dependencia comandos 013 en estado `Implementada`, no `Hecha` (cadena autorizada por el usuario, 2026-12-10). Misma rama que ella: `sesion/cadena-guardado`.
- Implementada y revisada por la misma sesión, sin subagentes (petición del usuario).
- Un archivo de código más que los de la lista (`CanonicalWriter.cs`); son 3, dentro de 6.
- Un segundo commit de test antes del `feat`: un test de la 013 escribía un contador 2 sin elementos detrás, que CA-GUA001-3 obliga a rechazar. Solo cambian sus datos.

## Decisiones propias
- Decidido (2026-12-10): «contador mayor que los bytes restantes» se aplica en `ReadCount`: cada elemento de una colección ocupa al menos un byte; un elemento de cero bytes no se podría leer.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: `CanonicalReader.cs`, `CanonicalWriter.cs`, `ICanonicalReader.cs`
Comprobaciones OK; ADR-0012 y ADR-0002 D11 conformes (el formato no cambia); simulación sin Godot y determinista; TDD en orden (test, test, feat). Sin cambios obligatorios.
1. Hay dos `CanonicalReaderTests` (`Hashing/`, de la 013, y `Guardado/`) que se solapan en la ida y vuelta y en el final prematuro — Consecuencia: un cambio del lector obliga a mirar dos sitios — Propuesta: deuda (disparador: siguiente historia que toque el lector).
2. `ReadCount` acota el contador por bytes, no por el tamaño del elemento: quien reserve memoria para elementos grandes puede pedir varias veces el tamaño de los datos antes de fallar — Consecuencia: ninguna con los tamaños actuales — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/comandos/historia-013-codecs-y-hash-de-la-cola.md; production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md
- Condición previa (permiso del usuario, no concedido todavía): crear `tests/Simulation.Tests/Guardado/`.
- Desbloquea: historia 002

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado: no existe SimCli)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (no cambia nada visible)
- [ ] /revisar-codigo aprobado. (no ejecutado: autorrevisión sin contexto limpio, APPROVED WITH SUGGESTIONS)

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: `/soak-test` NOT ASSESSED (no existe SimCli, aceptada); sin `/revisar-codigo` (autorrevisión); `CanonicalWriter.cs` añadido (3 de código); un segundo commit de test antes del `feat` · **Evidencias**: `Guardado/CanonicalReaderTests`, `Hashing/CanonicalReaderTests`; en el cierre, build sin avisos, `dotnet test TheGrass.sln` 4.623 + 605 sin fallos y formato limpio
**Revisión**: autorrevisión, APPROVED WITH SUGGESTIONS (1 en deuda: TD-317; 2 descartada) · **Captura revisada por**: N/A
**Verdict**: COMPLETE WITH NOTES (cierre autorizado por el usuario el 2026-12-10)

## Decisiones fuera del diseño
- Cada elemento de una colección ocupa al menos un byte (`CanonicalReader.ReadCount`) · se queda, 2026-12-10
