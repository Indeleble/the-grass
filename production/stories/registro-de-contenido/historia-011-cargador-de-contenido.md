# Historia 011: `ContentLoader`: de la carpeta de datos al `ContentSet`

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/registro-de-contenido-011-cargador-de-contenido
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b; criterios de ADR-0007 («Criterios de validación»)
**Requisitos**: TR-datos-001, TR-datos-002, TR-datos-003
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: `ContentLoader` implementa `IContentSource`: lee, migra, valida, compone y construye el `ContentSet` tipado con su hash, antes de crear la partida.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content (y el contrato en Simulation)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entregar un `ContentSet` tipado e inmutable; validar al arrancar.
- Prohibido: hash sobre el texto; que `Simulation` referencie `Content`.
- Límite: 2 s para cargar y validar el juego base y 500 ms por mod (a confirmar).

## Criterios de aceptación
- [ ] CA-RC011-1: GIVEN una carpeta temporal de prueba con dos tablas, sus esquemas y una referencia entre ellas WHEN se carga THEN salen las tablas tipadas y el hash.
- [ ] CA-RC011-2: GIVEN los mismos archivos con comentarios añadidos o quitados y en dos ejecuciones THEN el hash es el mismo.
- [ ] CA-RC011-3: GIVEN errores en dos archivos THEN no hay `ContentSet` y la excepción reúne los errores de los dos.
- [ ] CA-RC011-4: GIVEN 1.000 entradas sintéticas WHEN se mide en la máquina de referencia THEN la carga queda por debajo de 2 s (medida anotada; fuera de la batería normal).
- [ ] CA-RC011-5: GIVEN el juego base de CA-RC011-4 y la capa de un mod sintético con 1.000 cambios WHEN se mide en la máquina de referencia THEN el mod añade menos de 500 ms a la carga (límite de ADR-0007, a confirmar; medida anotada, fuera de la batería normal). `[PREGUNTA: aplicada la recomendada: 1.000 cambios y medir lo que añade el mod sobre la carga sin él]`
- [ ] Determinismo: el orden de enumeración del disco no afecta al resultado.

## Notas de implementación
- La ruta de la carpeta la recibe el cargador; la pone `Game` o SimCli.
- De la revisión de la 007 (2026-12-04): el cargador llama a `SchemaMigrations.TryMigrate` antes de validar cada archivo y la historia resuelve TD-073 (el error de un archivo migrado debe indicar que se migró desde la versión N). TD-072 pasa a la historia 018 (triaje 2026-12-04). Si TD-073 y TD-094 la llevan por encima de 6 archivos, la deuda sale a otra historia.
- De la revisión de la 008 (2026-12-04, TD-094): un cambio de capa sin `id` de texto da un error con clave `$`, que no distingue cuál de varias entradas es; el error debe llevar la posición o la línea de la entrada.
- De la revisión de la 009 (2026-12-05):
  - `LayeredTable.Build` corre al final y no devuelve errores: una cantidad que no sea múltiplo de la unidad mínima o un ID mal formado lanza una excepción y tumba la carga entera, en vez de dejar «Con error» solo al mod.
  - Cada capa recompone las aceptadas y revalida enteras las tablas que toca: el coste puede superar los 500 ms por mod (medirlo con CA-RC011-5).
  - `ContentSet.Create(tables)` sigue siendo público y da un hash sin orden de carga: el cargador no debe usarlo para el contenido final.
  - Si con esto la historia pasa de 6 archivos, se parte.
- Del cierre de la 019 (2026-12-05): el cargador pasa a `SchemaValidator` el nombre del archivo del esquema; sin él, el error de un esquema no válido nombra el `$schema` del archivo de datos. `LayerValidator` tampoco lo pasa, así que en una tabla con capas el error nombra la tabla.
- De la revisión de la 010 (2026-12-05):
  - `ValidationPipeline.Validate` trabaja sobre un archivo por tabla (`TableSource`) y `LayerValidator` no ejecuta referencias ni cruzadas: la 011 tiene que unirlos.
  - Las entradas compuestas de capas no tienen línea y las referencias esperan un documento con líneas.
  - El mod que rompa una referencia debe quedar «Con error», y el mecanismo no sabe de capas.
- Dónde está cada esquema: [decisión del usuario, 2026-12-03: confirmada la recomendada: `<nombre>.schema.json` junto a `<nombre>.jsonc`; ADR-0007 no fija la disposición]
- No se crea ningún archivo en `data/`: el primero lo crea la historia de su sistema, que añade el test que valida la carpeta real entera (`.claude/rules/data.md`).

## Fuera de alcance
- Historia 013: Godot. Imprimir el hash en SimCli.

## Archivos
- src/Simulation/Content/IContentSource.cs
- src/Content/ContentLoader.cs
- src/Content/TableBinding.cs
- tests/Simulation.Tests/Datos/ContentLoaderTests.cs
- tests/Simulation.Tests/Datos/ContentLoaderPerformanceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 002, 005, 006, 007, 009, 010 y 018 de esta épica (production/stories/registro-de-contenido/)
- Desbloquea: historias 012 y 013 de esta épica; los esquemas de cada sistema

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
