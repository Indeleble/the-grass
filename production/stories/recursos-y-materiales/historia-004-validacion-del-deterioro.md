# Historia 004: Validación del deterioro en el catálogo

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/recursos-y-materiales-004-validacion-del-deterioro
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), reglas 2 y 11
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-24
**Requisitos**: TR-recur-004, TR-recur-003 (solo el esquema; el avance está fuera del MVP)
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: las validaciones cruzadas del catálogo rechazan datos incoherentes al arrancar.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar al arrancar y convertir a tipos.
- Prohibido: avance del deterioro (fuera del MVP).
- Límite: —

## Criterios de aceptación
- [ ] CA-24: se rechaza cada caso: vida útil 0; sin destino; destino `no_existe`; que caduca a sí mismo; ciclos A↔B y A→B→C→A; destino en piezas; destino con un atributo discreto sin valor. Con destino en m³ y todos sus discretos, se acepta.
- [ ] CA-REC004-2: vida útil negativa se rechaza.
- [ ] Determinismo: el ciclo se informa en orden estable.
- [ ] Rendimiento: lineal en el catálogo.

## Notas de implementación
- La vida útil es tasa lenta en días naturales (regla 11).

## Fuera de alcance
- Aplicar el deterioro.

## Archivos
- data/schemas/recurso.schema.json
- src/Content/DecayValidator.cs
- tests/Simulation.Tests/Recursos/DecayValidationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: test de validación escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): 2026-12-11, 9 de 14 con error: el esquema rechaza `decay` como propiedad desconocida, así que fallan la aceptación y todos los casos que miran la clave del error (los otros 5 pasan todavía por ese mismo motivo).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-002-esquema-y-validacion-del-catalogo.md
- Desbloquea: ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
