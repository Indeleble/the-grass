# Plantilla de especificacion.md

Se crean todas las secciones con `[Por diseñar]`. "Fantasía del jugador" y "Requisitos visuales y sonoros" se pueden cerrar con una línea ("No aplica: subsistema interno; el jugador nota sus efectos en …"), pero nunca se dejan vacías.

```markdown
---
titulo: <Nombre del subsistema>
sistema: <sistema>/<subsistema>
estado: borrador
fecha: <AAAA-MM-DD>
relacionados: [docs/00-vision/descripcion-del-juego.md, <especificaciones de dependencias>, <ADRs>]
---

# <Nombre del subsistema>

## Resumen
[Por diseñar]

> **Referencia rápida** — Capa: `Base | Núcleo | Funcionalidad | Presentación | Pulido` · Prioridad: `MVP | Vertical slice | Alpha | Visión completa` · Depende de: `<subsistemas o Ninguno>` · Pilares: `<nombres>`

## Origen en la descripción
[Por diseñar]
<!-- Citas o referencias a las secciones de descripcion-del-juego.md de las que sale este subsistema. -->

## Visión general
[Por diseñar]

## Fantasía del jugador
[Por diseñar]

## Diseño detallado
### Reglas
[Por diseñar]
### Estados y transiciones
[Por diseñar]
### Interacción con otros sistemas
[Por diseñar]

## Fórmulas
[Por diseñar]

## Casos límite
[Por diseñar]

## Dependencias
[Por diseñar]

## Parámetros (van a data/)
[Por diseñar]

## Requisitos visuales y sonoros
[Por diseñar]

## Requisitos de interfaz
[Por diseñar]

## Referencias cruzadas
[Por diseñar]

## Pendiente de arquitectura (→ ADR)
[Por diseñar]

## Preguntas abiertas
[Por diseñar]
```

# Plantilla de pruebas.md

```markdown
---
titulo: Pruebas — <Nombre del subsistema>
sistema: <sistema>/<subsistema>
estado: borrador
fecha: <AAAA-MM-DD>
relacionados: [./especificacion.md]
---

# Pruebas — <Nombre del subsistema>

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN … WHEN … THEN … | Regla 1 | automático |
```
