---
name: quick-design
description: "Especificación ligera para cambios pequeños sobre un subsistema ya especificado: ajuste de valores en data/, retoque de comportamiento, mecánica pequeña. Si el cambio es grande, redirige a /design-system."
argument-hint: "[descripción breve del cambio]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, AskUserQuestion
model: sonnet
---

# Quick Design

Vía ligera para cambios de menos de una semana de trabajo. La vía completa es `/design-system`.

## Reglas del proyecto
- Lee `CLAUDE.md` antes de empezar.
- Nunca edites `docs/00-vision/descripcion-del-juego.md` ni un documento con `estado: aprobado`. Si el cambio modifica una especificación aprobada, no se parchea: `/propagate-design-change`.
- Lo que no esté claro se marca `[PREGUNTA]` y se pregunta. No se inventa.
- Antes de escribir cada archivo: "¿Puedo escribir `<ruta>`?". Sin un sí explícito, no se escribe.
- Todo valor nuevo va a `data/` con unidad en el nombre (`_m`, `_s`, `_kg`); nunca en el código.

## 1. Clasificar
- **Ajuste**: solo cambian valores de `data/`.
- **Retoque**: cambio pequeño de comportamiento sin estados ni sistemas nuevos.
- **Añadido**: mecánica pequeña con 1-2 estados o interacciones nuevas.
- **Sistema pequeño nuevo**: función independiente, sin especificación previa y de menos de una semana.
Si introduce dependencias fuertes entre sistemas, supera una semana o cambia las reglas centrales: **REDIRECTED** a `/design-system`.
Confirma la clasificación con el usuario.

## 2. Contexto
- Busca la especificación del subsistema en `docs/10-sistemas/<sistema>/<subsistema>/especificacion.md` y lee las secciones afectadas.
- Lee `docs/10-sistemas/mapa-de-sistemas.md` si existe (capa y prioridad).
- Revisa cambios rápidos anteriores del mismo subsistema (ver ruta abajo) y di si coinciden o chocan. Nómbralos aunque coincidan.
- Si es un ajuste, localiza el archivo de `data/` que guarda el valor.
- Lee los ADRs del subsistema que puedan verse afectados.

## 3. Borrador
Cabecera común:
```yaml
---
titulo: <título>
sistema: <sistema>/<subsistema>
estado: borrador
fecha: <AAAA-MM-DD>
relacionados: [<especificacion.md>, <ADRs>]
---
```
- **Ajuste**: tabla `Parámetro | Archivo de data/ | Valor actual | Valor nuevo | Unidad | Motivo`, rango documentado en la especificación (dentro, en el borde o fuera, y por qué) y criterios de aceptación ("`<clave>` vale X al cargar `data/...`", "la diferencia se observa en…", "sin regresión en…", "`/soak-test` sin regresiones no explicadas").
- **Retoque o Añadido**: resumen, motivo, **delta de diseño** (cita exacta de la especificación y texto nuevo, preciso para implementarlo sin preguntar), reglas o valores nuevos, sistemas afectados, criterios de aceptación comprobables, y si hace falta actualizar la especificación.
- **Sistema pequeño nuevo**: visión general, reglas, parámetros (todos en `data/`, con rango y unidad), criterios de aceptación y si debe entrar en el mapa de sistemas.

## 4. Aprobar y guardar
Muestra el borrador completo y pregunta: aprobar, revisar o redirigir a `/design-system`.
Ruta: **[PREGUNTA] dónde viven los cambios rápidos** (propuesta: `docs/10-sistemas/<sistema>/<subsistema>/cambios/<titulo>-<AAAA-MM-DD>.md`, que respeta el máximo de 3 niveles de §7b).
Si hay que actualizar la especificación y no está aprobada, pide permiso aparte mostrando el texto antiguo y el nuevo. Si está aprobada: `/propagate-design-change`.

## 5. Siguiente paso
El cambio no se implementa directamente: se convierte en historia (`/create-stories`), pasa `/story-readiness` y se implementa con `/dev-story` (TDD).
Verdict: **COMPLETE** — especificación rápida escrita, o **REDIRECTED** — usa `/design-system`.
