# Historia 003: Recursos del MVP en `data/`

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/recursos-y-materiales-003-recursos-del-mvp
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), regla 12 y Parámetros
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-08d, CA-10
**Requisitos**: TR-recur-004
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: el contenido y sus parámetros viven en `data/` con esquema validado e IDs estables.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: IDs ASCII; un ID nunca se renombra ni se reutiliza.
- Prohibido: valores en el código.
- Límite: —

## Criterios de aceptación
- [ ] CA-10: existen `tierra`, `piedra`, `madera`, `lena` y `residuos_vegetales` en m³ con sus etiquetas y atributos; ninguno tiene deterioro.
- [ ] CA-08d: `ceniza` tiene `enmienda`; `tierra` declara `mo_pct` y `ph` con el rango de `mundo/suelo`; un valor fuera se rechaza.
- [ ] CA-REC003-3: existen `comida` (kg, masa 1, `alimento`), `ceniza` (masa 600 kg/m³ provisional), `serrin` y `compost` según la tabla de la regla 12.
- [ ] Determinismo: hash de `data/` estable.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- Masas y rangos, tal como están en Parámetros de la especificación; lo que no esté se marca `[PREGUNTA]`, no se inventa.
- Los sustratos salen del catálogo de generación; si no existe aún en `data/`, se para y se consulta.

## Fuera de alcance
- Nombres traducidos y aspecto.

## Archivos
- data/recursos/recursos_base.jsonc
- tests/Simulation.Tests/Recursos/MvpResourcesDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-002-esquema-y-validacion-del-catalogo.md
- Condición previa: sustratos de generación disponibles como datos
- Desbloquea: sistemas que usan recursos

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
