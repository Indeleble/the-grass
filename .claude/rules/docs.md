---
paths:
  - "docs/**/*"
---
# Reglas: documentación

- Cabecera YAML obligatoria: `titulo`, `sistema`, `estado`, `fecha`, `relacionados`.
- `estado` puede ser `borrador`, `en-revision`, `aprobado` o `sustituido`. `sustituido` solo se usa en ADRs y va con `sustituido_por: <ruta>`; el contenido de un ADR sustituido no se toca.
- Todo lo que escribe un agente nace como `borrador`. Solo el usuario pasa un documento a `aprobado`.
- `docs/00-vision/descripcion-del-juego.md` es del usuario: los agentes y las skills solo lo leen. La sesión principal lo edita solo cuando el usuario lo pide explícitamente (cada edición pide confirmación).
- Nunca se edita un documento con `estado: aprobado` sin aprobación explícita. El camino es `/propagate-design-change`: en modo diario se propone el cambio y se aplica en modo admin.
- Nombres en español, kebab-case, sin tildes ni eñes. Prefijo numérico solo en las carpetas de primer nivel. Máximo 3 niveles bajo `10-sistemas/`.
- Cada carpeta tiene un `README.md` que enlaza a lo que contiene. Su bloque `<!-- indice:inicio -->`…`<!-- indice:fin -->` lo regenera `/indexar-docs`, y el resto del README es manual. Los README no llevan cabecera. [PREGUNTA: confirmar]
- Ante un hueco: `[PREGUNTA]`, sin inventar. Toda `[PREGUNTA]` se repite en la sección "Preguntas abiertas" del documento.
- Una especificación dice qué hace el sistema, no cómo se programa. Lo técnico va a "Pendiente de arquitectura (→ ADR)".
