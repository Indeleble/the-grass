# Historia 028: `$ref` entre archivos de esquema

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/registro-de-contenido-028-referencias-entre-esquemas
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007
**Requisitos**: TR-datos-001, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: cada archivo de datos tiene su JSON Schema 2020-12; JsonSchema.Net solo en `Content`.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo fallo es un `ContentError` con su archivo; nada se resuelve por red.
- Prohibido: dependencias nuevas.
- Límite: 2 s para cargar el juego base (a confirmar).

## Criterios de aceptación
- [ ] CA-RC028-1 (decisión 4, 2026-12-05): un `$ref` puede apuntar a una definición de otro archivo de esquema de la misma carpeta de contenido, con ruta relativa, y los datos se validan contra ella.
- [ ] CA-RC028-2: un archivo o puntero inexistente, una ruta que salga de la carpeta, una dirección de red o un ciclo entre archivos dan un `ContentError` con el archivo del esquema, sin excepción.
- [ ] CA-RC028-3: las comprobaciones de unidades, dueño y referencias (`x-clase`, `x-cita`, `x-ref`) se aplican también a lo traído de otro archivo.
- [ ] Determinismo: el resultado no depende del orden de lectura.

## Notas de implementación
- Lo que ADR-0007 no fije (dónde van las definiciones compartidas, cómo se declaran), aplicar la recomendada y marcar `[PREGUNTA]`. No crear archivos en `data/`.
- Si hacen falta más de 6 archivos sin contar tests, parar y consultar.

## Archivos
- src/Content/SchemaValidator.cs
- src/Content/SchemaTree.cs
- src/Content/ContentLoader.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Datos/

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-027-validadores-de-parametros-y-reglas-de-raiz.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
