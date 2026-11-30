---
titulo: Revisiones — Herramientas de trazado, extensión (acequias, zonas y edificios)
sistema: interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas-extension.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/revisiones.md
---

# Revisiones — Herramientas de trazado, extensión

Registro de revisiones de `extension.md` y `pruebas-extension.md`. La base tiene el suyo en `revisiones.md`.

## Redacción inicial — 2026-11-30 — sesión en paralelo `trazado-ext` (sin usuario)

Sin `/design-review` (no pedido a esta sesión). Redactada en borrador por la sesión `trazado-ext` sin nadie delante, con las **opciones recomendadas aplicadas** y cada una marcada `[PREGUNTA: aplicada la recomendada …]` en `extension.md` y repetida en sus «Preguntas abiertas» (16). Decisión del usuario previa (2026-11-30): extensión en documento aparte y en borrador; la base aprobada no se edita.

Decisiones aplicadas que la revisión debe confirmar o cambiar:
1. Un plano de acequias o de zonas = un comando atómico; un plano de edificios = N comandos independientes en el mismo paso (regla 27).
2. Imán de la base con objetivos nuevos; sin guías de ángulo (regla 30).
3. Acequias, compuertas, pozos y shadufs: una sola herramienta con cuatro subherramientas y un plano compartido (regla 31).
4. Acequia: el jugador marca puntos y la herramienta los resuelve a caras, con sentido (arranque aguas arriba) e «invertir sentido» (regla 32).
5. Nivel del acuífero, lámina de la toma del shaduf y altura de elevación: **datos de hoy sin clase ni aviso** (reglas 29, 34 y 35).
6. Toma y descarga de un shaduf, 4-vecinas mientras obras hidráulicas no fije otra cosa (regla 35).
7. Banda de humedad lateral con los dos tipos de acequia (regla 36).
8. Forma libre de una zona = polígono (celdas con centro dentro), no pincel (regla 37).
9. Celdas inválidas de una zona: marcadas y parte no construible, sin recorte automático (regla 38).
10. Casillas y prioridad de una zona de explotación: en su panel, no en la herramienta (regla 40).
11. Herramienta de edificios muestra los contornos de las zonas urbanas al abrirse (regla 44; propuesta 2).
12. Demoler y continuar un edificio: desde su ficha (regla 46).
13. Zonas: sin «cancelar último plano confirmado»; la marca «en cola» solo con herramienta o capa de zonas (regla 42).
14. Cambiar el tipo de una zona urbana con trabajadores: «construible con aviso» con el efecto seguro (regla 38).
15. Desagüe de fondo válido con la solera bajo la coronación; `conducto_no_admitido` si el solver no lo admite (ADR S-7).

Huecos que dependen de otros documentos (en «Propuestas a especificaciones aprobadas»): separación toma–descarga del shaduf (obras hidráulicas), acciones nuevas en cámara y controles, contornos de zonas al abrir edificios (capas), aviso de columna bloqueada en la herramienta de terreno, y cambios menores de la base al aprobar la extensión.

Próximo paso: `/design-review` de la extensión por una sesión distinta; si no hay bloqueos, el usuario puede aprobarla y la principal propaga a la base, al mapa y a los README.
