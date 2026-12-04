# Historia 002: Hash SHA-256 del modelo tipado canónico

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/registro-de-contenido-002-hash-del-contenido
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (guardado)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01; criterios de ADR-0007 («Criterios de validación»: mismo hash en dos ejecuciones)
**Requisitos**: TR-datos-002 (hash)
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: el hash es SHA-256 sobre el modelo tipado en forma canónica (orden por ID de texto, decimales normalizados), independiente del formato y de los comentarios.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: hash SHA-256 del modelo tipado canónico, en `Simulation`.
- Prohibido: hash sobre el texto de los archivos; orden de un contenedor no estable.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC002-1: GIVEN el mismo contenido en dos ejecuciones y con las entradas en otro orden THEN el hash es el mismo (y coincide con un vector dorado).
- [ ] CA-RC002-2: GIVEN el cambio de un valor, de un ID o de la tabla de una entrada THEN el hash cambia.
- [ ] CA-RC002-3: GIVEN los decimales `1.50` y `1.5` convertidos a `Ratio` o `double` THEN el hash es el mismo; la cultura actual no influye.
- [ ] CA-RC002-4: GIVEN dos campos de texto adyacentes («ab» + «c» frente a «a» + «bc») THEN los hashes difieren.
- [ ] Determinismo: el hash depende solo del modelo tipado.
- [ ] Rendimiento: dentro de los 2 s de carga del juego base (se mide en la historia 011).

## Notas de implementación
- Cada tipo de entrada escribe sus campos en un escritor canónico propio del contenido (`System.Security.Cryptography`, BCL). El escritor canónico del estado (ADR-0002) es de la épica del bucle.
- El orden de carga de los mods entra en el hash compuesto (historia 009).
- `IContentTable<T>` no permite todavía contar ni recorrer las entradas, y esta historia lo necesitará (sugerencia 2 de la revisión de la 001).

## Fuera de alcance
- Guardar el hash en la cabecera e imprimirlo en SimCli.

## Archivos
- src/Simulation/Content/ContentHashWriter.cs
- src/Simulation/Content/ContentSet.cs
- src/Simulation/Content/ContentTable.cs
- tests/Simulation.Tests/Datos/ContentHashTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-001-registro-por-id.md; production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Desbloquea: historias 009 y 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
