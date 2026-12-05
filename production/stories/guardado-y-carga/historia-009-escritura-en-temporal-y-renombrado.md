# Historia 009: Escritura en temporal y renombrado

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada — TR-guardado-007: carpeta, nombre de archivo y limpieza sin ADR; y `[PREGUNTA]` en qué ensamblado vive (lo usan `Game` y SimCli). El usuario ha decidido redactar un ADR en borrador para TR-guardado-007 (2026-12-05)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/guardado-y-carga-009-escritura-en-temporal-y-renombrado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 24 y caso 10
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-32, CA-36
**Requisitos**: TR-guardado-007
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D7
**Resumen del ADR**: el archivo se escribe en un temporal junto al destino y se renombra al terminar; las rutas son de `Game` y SimCli.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Game o tools `[PREGUNTA: ensamblado compartido]`
**APIs de Godot**: Ruta de la carpeta de datos del jugador, sin verificar
**Reglas del manifiesto (esta capa)**:
- Obligatorio: temporal y renombrado; `Simulation` recibe un `Stream`.
- Prohibido: rutas o carpetas en `Simulation`.
- Límite: —

## Criterios de aceptación
- [ ] CA-36: GIVEN la escritura interrumpida a la mitad WHEN se vuelve a arrancar THEN el guardado anterior carga y el archivo a medias no aparece.
- [ ] CA-32 (parte de archivo): GIVEN un destino que falla por falta de espacio THEN no se borra ningún archivo y el anterior sigue intacto.
- [ ] Determinismo: no toca la simulación.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- La causa del fallo para el mensaje (TR-guardado-011) y `partida_id` (TR-guardado-009) son de la épica de Presentación del guardado.

## Fuera de alcance
- Lista de partidas, rotación y nombres visibles: Presentación.

## Archivos
- (por decidir al resolver el ensamblado) escritor atómico y su test

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: decisión sobre TR-guardado-007 y el ensamblado
- Desbloquea: guardado mínimo en el juego (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
