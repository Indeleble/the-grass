# Historia 001: xxHash64 propio y hash estable de textos

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/azar-determinista-001-hash-estable
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), regla 1 (la semilla es un texto); criterios de ADR-0005 («Criterios de validación» 1)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01 (mismo resultado en cada ejecución)
**Requisitos**: TR-determinismo-001, TR-determinismo-002
**ADR**: ADR-0005 — Azar determinista por clave (estado: aprobado); ADR-0009 D7 — Generación del mapa (estado: aprobado), normalización de la semilla
**Resumen del ADR**: xxHash64 implementado en `Simulation` solo con `ulong`; el mismo hash, con semilla 0, es el hash estable de los textos sobre sus bytes UTF-8, sin normalizar.
**Versión del ADR**: ADR-0005 2026-11-30; ADR-0009 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: xxHash64 propio, solo `ulong`, con vectores oficiales.
- Prohibido: `string.GetHashCode`; `Simulation` no normaliza ni recorta el texto de la semilla.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-AZ001-1: GIVEN los vectores oficiales de xxHash64 (entrada vacía, entradas cortas, de más de 32 bytes, con semilla 0 y distinta de 0) THEN coinciden bit a bit.
- [ ] CA-AZ001-2: GIVEN el mismo texto WHEN se llama a `StableHash.OfText` THEN es el xxHash64 con semilla 0 de sus bytes UTF-8, igual en cualquier cultura.
- [ ] CA-AZ001-3: GIVEN un mismo carácter en forma NFC y en NFD THEN los hashes son distintos; GIVEN un texto con espacios al borde THEN no se recortan.
- [ ] Determinismo: el resultado no depende del orden de bytes de la máquina ni usa intrínsecos.
- [ ] Rendimiento: sin impacto esperado — se anota el coste medido por hash.

## Notas de implementación
- Namespace `TheGrass.Simulation.Randomness`. Sin el paquete `System.IO.Hashing`: implementación propia (unas 60 líneas).
- Lectura little-endian explícita (`BinaryPrimitives`).

## Fuera de alcance
- Historia 002: claves e índice. La normalización NFC es de la capa de entrada (`Presentation`).

## Archivos
- src/Simulation/Randomness/XxHash64.cs
- src/Simulation/Randomness/StableHash.cs
- tests/Simulation.Tests/Randomness/XxHash64Tests.cs
- tests/Simulation.Tests/Randomness/StableHashTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Randomness/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md (piloto del flujo)
- Condición previa (permiso del usuario, no concedido todavía): crear las carpetas nuevas `src/Simulation/Randomness/` y `tests/Simulation.Tests/Randomness/`.
- Desbloquea: historias 002 y 005 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
