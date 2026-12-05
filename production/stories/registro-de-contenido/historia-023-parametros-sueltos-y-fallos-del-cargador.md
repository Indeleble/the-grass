# Historia 023: Archivos de parámetros sueltos y fallos que quedan en el cargador

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-contenido-023
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007
**Requisitos**: TR-datos-001, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: todo `data/` se valida al arrancar y se convierte a estructuras tipadas, con todos los errores juntos.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo fallo es un `ContentError` con su archivo.
- Prohibido: ignorar un archivo en silencio.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC023-1: un archivo de parámetros sueltos (claves en la raíz, sin lista) se lee, se migra, se valida y se entrega tipado, y entra en el hash.
- [ ] CA-RC023-2: un `.jsonc` de la carpeta que ningún cargador reclama da un error que lo nombra.
- [ ] CA-RC023-3: un esquema con un `$ref` que no se puede resolver da un `ContentError` con el archivo del esquema, sin excepción.

## Notas de implementación
- Origen: revisión y cierre de la 011 (2026-12-05).

## Fuera de alcance
- Capas de mods (historia 021). Crear archivos en `data/`.

## Archivos
- src/Content/ContentLoader.cs
- src/Content/ParameterBinding.cs
- src/Content/SchemaValidator.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Datos/ContentLoaderTests.cs
- tests/Simulation.Tests/Datos/ParameterLoadingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ParameterLoadingTests"` (23 casos, con solo las firmas):

```
Load_ParameterFile_EntersTheCompoundHash [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
Load_SchemaWithAReferenceThatLeadsNowhere_IsAnErrorOfItsFile(reference: "#/$defs/ausente") [FAIL]
  Expected: typeof(TheGrass.Content.ContentLoadException)
  Actual:   typeof(System.NotImplementedException)
Con error! - Con error: 23, Superado: 0, Omitido: 0, Total: 23
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Desbloquea: production/stories/bucle-y-hash/historia-004-datos-de-tiempo-del-mundo.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
