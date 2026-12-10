# Historia 001: Lector canónico: rechazos y valores límite

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: En curso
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
- [ ] CA-GUA001-1: GIVEN valores límite de cada tipo (`long`, `int`, `byte`, `bool`, `Int128`, `double`, texto, bytes, contador) escritos con el escritor canónico WHEN se leen THEN son idénticos bit a bit.
- [ ] CA-GUA001-2: `NaN` o infinito al leer un `double`, un `bool` distinto de 0/1, un contador negativo, un texto que no es UTF-8 válido o un final prematuro lanzan `InvalidDataException` (confirmado por el usuario, 2026-12-05: el tipo de excepción; ADR-0012 no lo fija).
- [ ] CA-GUA001-3: un contador mayor que los bytes restantes se rechaza antes de reservar memoria.
- [ ] CA-GUA001-4: texto vacío es válido y distinto de ausente; no hay nulos.
- [ ] Determinismo: la lectura no depende de la cultura ni del equipo.
- [ ] Rendimiento: sin asignaciones en los tipos escalares.

## Notas de implementación
- `ICanonicalReader` y `CanonicalReader` los crea comandos 013 en `src/Simulation/Hashing/`: aquí no se crea otro, se endurece. Primer rojo: los criterios que el lector de la 013 aún no cumpla.
- Interfaz de ADR-0012 «Interfaces». El formato de cada tipo es el que ya fija el escritor canónico (ADR-0002 D11): no se cambia.

## Fuera de alcance
- Historia 002: `ISavableState`. Cabecera y bloques: historias 006 a 008.

## Archivos
- src/Simulation/Hashing/ICanonicalReader.cs
- src/Simulation/Hashing/CanonicalReader.cs
- tests/Simulation.Tests/Guardado/CanonicalReaderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): 2026-12-10, `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~Guardado.CanonicalReaderTests"` → `Pruebas totales: 44 · Correcto: 30 · Incorrecto: 14`. Los 14, «Assert.Throws() Failure: No exception was thrown · Expected: InvalidDataException»: `ReadDouble_NotFinite_IsInvalidData` (5), `ReadBoolean_OtherThanZeroOrOne_IsInvalidData` (2), `ReadCount_AboveTheBytesLeft_IsInvalidData` (2) y `ReadString_NotValidUtf8_IsInvalidData` (5). Los otros 30 caracterizan lo que el lector de comandos 013 ya cumplía.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-013-codecs-y-hash-de-la-cola.md; production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md
- Condición previa (permiso del usuario, no concedido todavía): crear `tests/Simulation.Tests/Guardado/`.
- Desbloquea: historia 002

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
