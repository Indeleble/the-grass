# Historia 021: Secciones de la ficha que consultan la simulación (caminos, escalón y clima)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: **Bloqueada** (falta un ADR: cómo llega a la ficha una consulta de la simulación)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114 (ficha de consulta).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 16: velocidad relativa en cada sentido con el desglose de sus factores, motivo si no se puede pasar, uso frente a `umbral_sendero`, escalón abierto con su causa, superficies bajo una pasarela y clima de hoy del sitio. «Todo sale de una consulta de la simulación».
**Requisitos**: TR-trazado-008
**ADR**: ninguno lo decide. ADR-0016 D7 cubre la consulta de un **plano** (evaluador puro sobre una captura); ADR-0010 publica lo que ve la vista, pero no el desglose de velocidad, el uso por celda, los escalones abiertos ni el microclima por celda. ADR-0003 dice cómo entran las órdenes, no las consultas.

## Por qué está bloqueada
Falta decidir, en un ADR (o en una nota a ADR-0010 o ADR-0016 aprobada por el usuario):
1. si la ficha de un sitio se llena con **datos publicados** (y cuáles: uso, barro, escalones, microclima, a qué cadencia) o con una **consulta pura sobre la captura** como la de D7 (funciones de lectura de cada dueño: velocidad por sentido, motivo de paso);
2. en qué hilo corre y cómo vuelve al fotograma;
3. qué parte de cada dueño es «consulta» y su prueba contra el estado.

Recomendación para el ADR: reutilizar la captura de ADR-0016 D7 (015) con funciones de consulta puras de cada dueño, en el mismo hilo de trabajo, para no publicar cada fotograma datos que solo mira una ficha abierta.

## Criterios de aceptación (provisionales, se fijan al desbloquear)
- [ ] La ficha de un sitio sobre un camino da la velocidad relativa en cada sentido y su desglose en texto («×0,6 barro, ×0,7 pendiente 10 %»), o el motivo si no se puede pasar.
- [ ] Da el uso como barra y como fracción de `umbral_sendero`.
- [ ] En el borde de un escalón abierto, su causa y su borde resaltado.
- [ ] La sección de clima sigue las horas de `hora_muestra_minima` y `hora_muestra_maxima` y muestra «—» antes.

## Archivos
Por decidir con el ADR.

## Dependencias
- Depende de: el ADR que falta; 019 y 015; caminos 012, 014 y 015 (velocidad, uso, barro) y clima.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
