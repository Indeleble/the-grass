# Historia 002: Entradas de la creación: semilla y tamaño

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: En curso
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
- [ ] CA-03 (dominio): GIVEN semilla vacía WHEN se intenta crear THEN se rechaza, no se usa semilla oculta y no cambia el estado.
- [ ] CA-05: tamaño 6000 m se rechaza; 4000 m se admite.
- [ ] CA-EST002-3: nula lanza `ArgumentNullException`; vacía o solo espacios, rechazo con código estable (resultado, no excepción); «abc» y «ABC» son distintas; el texto se guarda tal cual; `default` de las entradas no es válido (confirmado por el usuario, 2026-12-05: tratar el texto de solo espacios como vacío sin recortarlo).
- [ ] Determinismo: sin azar.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- CA-02 (espacios) es de la capa de entrada (Presentación y SimCli, ADR-0009 D7). El sorteo de la semilla propuesta es de `src/Game`.
- El tamaño válido del MVP es dato.

## Fuera de alcance
- Pantalla de creación.

## Archivos
- src/Simulation/GameStatus/CreationRequest.cs
- src/Simulation/GameStatus/CreationValidator.cs
- data/game/setup/creation.jsonc
- data/game/setup/creation.schema.json
- tests/Simulation.Tests/Partida/CreationRequestTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Partida/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~CreationRequestTests"` → `Con error: 22, Superado: 0, Total: 22`; todos con `System.NotImplementedException` en `CreationRequest..ctor` o en los miembros de `CreationValidator`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/estado-de-la-partida/historia-001-maquina-de-estados.md; production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Carpeta `data/game/setup/`: autorizada (D22 del 2026-12-12).
- Desbloquea: historia 004

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
