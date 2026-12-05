# Historia 010: Referencias entre tablas y validaciones cruzadas en orden

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-010
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (puestos contra atributos practicables)
**Pruebas**: criterios de ADR-0007 (Decisión 6, «Criterios de validación»)
**Requisitos**: TR-datos-003
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: tres pasos (esquema, referencias, cruzadas); cada validador cruzado declara las tablas que lee y corren en orden topológico.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar al arrancar en tres pasos, cruzadas en orden topológico.
- Prohibido: resolver por el orden de registro.
- Límite: ver historia 011.

## Criterios de aceptación
- [ ] CA-RC010-1: GIVEN una referencia a un ID que no existe en la tabla destino THEN error con archivo, línea, clave e ID.
- [ ] CA-RC010-2: GIVEN validadores registrados en cualquier orden THEN corren en el mismo orden topológico, con desempate ordinal por su ID.
- [ ] CA-RC010-3: GIVEN un ciclo entre validadores, o uno que declara una tabla inexistente THEN falla al arrancar nombrándolos.
- [ ] CA-RC010-4: GIVEN errores de esquema en un archivo THEN no corren las referencias ni las cruzadas que leen esa tabla, y las demás sí.
- [ ] Determinismo: mismo orden y mismos errores en cada ejecución.
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- Un validador es código del sistema dueño; aquí solo el mecanismo, probado con validadores de prueba.
- CA-RC010-4: [decisión del usuario, 2026-12-03: confirmada la recomendada: saltar lo que depende de una tabla con errores; ADR-0007 no lo dice]

## Fuera de alcance
- Las validaciones de cada sistema (TR-nec-004, TR-atrib-004).

## Archivos
- src/Content/ICrossValidator.cs
- src/Content/ReferenceValidator.cs
- src/Content/ValidationPipeline.cs
- tests/Simulation.Tests/Datos/ValidationPipelineTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Datos.ValidationPipelineTests"`, con `ValidationPipeline.Validate` solo como firma. Fallan los 31 casos; líneas que lo muestran:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Content.ValidationPipeline.Validate(...) in src\Content\ValidationPipeline.cs:line 24
Assert.Throws() Failure ... Expected: typeof(System.InvalidOperationException)  Actual: typeof(System.NotImplementedException)
Con error! - Con error:    31, Superado:     0, Omitido:     0, Total:    31
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-004-validacion-por-esquema.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
