# Historia 014: Acequias: caras, trazo libre y uniones

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Bloqueada — ADR-0020 en curso (sin aprobar): resolución a caras de acequias con trazado libre
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L (se dividirá al aprobarse ADR-0020)
> **Rama**: historia/geometria-compartida-014-acequias-caras-y-uniones
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md` (estado: aprobado), regla 32 (trazado libre de acequias)
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas-extension.md` (casos de acequias, a seleccionar al aprobarse ADR-0020); `docs/30-investigacion/spike-acequias-libres.md` (S-7c, no es criterio)
**Requisitos**: TR-trazado-009 (E2), TR-trazado-012 (acequias)
**ADR**: ADR-0016 — Geometría compartida (aprobado), D3, D4, D5 y nota del 2026-12-03; ADR-0020 (en borrador, en curso)
**Resumen del ADR**: la acequia usa los modos de trazado de caminos (decisión del usuario, 2026-12-03); la resolución a caras con el largo real del trazo y lo que llevan comando y estado son de ADR-0020; el enlace en diagonal sigue apagado.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: formas a caras solo con `GridResolve` (E2 4-conexa; diagonal apagada hasta ADR-0020).
- Prohibido: `float`.
- Límite: —

## Criterios de aceptación
- [ ] Se redactan al aprobarse ADR-0020: cadena de caras de un trazo (recta, arco y libre), largo real por celda, ida y vuelta, causas `cara_ocupada` y `cara_con_canal`, unión acequia–acequia derivada de las caras.
- [ ] Determinismo: mismo trazo, misma cadena.
- [ ] Rendimiento: a fijar.

## Notas de implementación
- No implementar nada de la cadena E2 antes de ADR-0020.

## Fuera de alcance
- Hidráulica y forma visible: ADR-0020 y ADR-0017.

## Archivos
- src/Simulation/Geometry/GridResolve.cs (previsto)
- tests/Simulation.Tests/Geometria/ChannelFacesTests.cs (previsto)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometria/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ADR-0020; production/stories/geometria-compartida/historia-006-ajuste-del-trazo-libre-de-caminos.md
- Desbloquea: comandos de acequias

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
