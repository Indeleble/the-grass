# Historia 005: Convenciones de esquema: unidades, `_mundo` y un solo dueño

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-005
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 4 (k se aplica a los flujos); revisión cruzada 2026-11-30b, N-A1 y N-A3
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b; criterios de ADR-0007 (Decisión 7 y 8, «Criterios de validación»)
**Requisitos**: TR-datos-004, TR-datos-005
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: cada campo numérico declara `x-clase` (`natural` o `mundo`) y, si es flujo, `x-flujo`; el nombre acaba en `_mundo`, tras la unidad, si y solo si es `mundo`; cada parámetro tiene un dueño (`x-duena`) y se cita por clave.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `x-clase` en cada campo numérico; `_mundo` si y solo si es `mundo`; un dueño por parámetro, citado por clave.
- Prohibido: copiar un valor en dos archivos.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC005-1: GIVEN un esquema con un campo numérico sin `x-clase`, uno `mundo` sin `_mundo`, uno `natural` con `_mundo` y uno con `_mundo` antes de la unidad THEN la comprobación nombra los cuatro.
- [ ] CA-RC005-2: GIVEN la misma clave de parámetro en dos esquemas o dos archivos THEN falla nombrando la clave y los dos sitios; GIVEN un esquema sin `x-duena` THEN falla.
- [ ] CA-RC005-3: GIVEN un archivo que cita `necesidades.jornada_max_h` por clave y la clave existe THEN pasa; si no existe, error con archivo y clave.
- [ ] CA-RC005-4: GIVEN un conjunto de esquemas correcto THEN la comprobación pasa y dice cuántos esquemas recorrió.
- [ ] Determinismo: errores en orden estable de archivo y clave.
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- La clave citada de CA-RC005-3 es solo un ejemplo de prueba en memoria.
- La forma exacta de la cita por clave en un archivo: [decisión del usuario, 2026-12-03: confirmada la recomendada: una cadena `<sistema>.<clave>` en un campo que su esquema marca con `x-cita`; ADR-0007 solo dice «por clave»]
- La prueba «cada esquema describe su registro tipado» (pregunta 4) la escribe la historia de cada esquema.

## Fuera de alcance
- Esquemas de cada sistema.

## Archivos
- src/Content/SchemaConventions.cs
- src/Content/ParameterOwnership.cs
- tests/Simulation.Tests/Datos/SchemaConventionsTests.cs
- tests/Simulation.Tests/Datos/ParameterOwnershipTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

```
dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SchemaConventionsTests|FullyQualifiedName~ParameterOwnershipTests"
  System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Content.SchemaConventions.Check(IReadOnlyList`1 schemas)
  System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Content.ParameterOwnership.Check(IReadOnlyList`1 schemas, IReadOnlyList`1 data)
Con error! - Con error: 41, Superado: 0, Omitido: 0, Total: 41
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
