# Historia 031: Medida de la carga con varios mods

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/registro-de-contenido-031-medida-con-varios-mods
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado)
**Pruebas**: criterios de ADR-0007 (M9)
**Requisitos**: TR-datos-001, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: 2 s para el juego base y 500 ms por mod.
**Versión del ADR**: 2026-11-30
**Ensamblado**: tests
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: medir en `Release`, con el equipo libre, y anotar máquina y cifras.
- Prohibido: meter las medidas en la batería normal; optimizar sin consultar.
- Límite: 500 ms por mod (a confirmar), juzgado con la primera carga.

## Criterios de aceptación
- [ ] CA-RC022-2 (decisión 6, 2026-12-05): el test juzga los 500 ms con la primera carga y se cumple; se marca en la historia 022.
- [ ] TD-120: se mide lo que añade cada mod con 2, 5 y 10 mods, con y sin ramas, y se anota.

## Archivos
- tests/Simulation.Tests/Datos/ContentLoaderPerformanceTests.cs

## Casos de prueba
N/A — medida

## Evidencias
**Tipo**: Integración · **Exigido**: cifras anotadas.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 022 y 029 de esta épica
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
