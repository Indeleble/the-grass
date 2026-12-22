# Auditoría de diseño

Encargo del usuario: [encargo.md](encargo.md). Plan aprobado el 2026-12-22. Lo que sigue manda sobre el encargo si chocan.

## Sesiones

| Sesión | Fases del encargo | Documentos |
|---|---|---|
| A, por dentro | 1, 2, la parte de proyecto de 3 y 7 | `analisis-del-juego-actual.md`, `auditoria-de-jugabilidad.md`, `interacciones-entre-sistemas.md`, `riesgos-y-problemas.md`, `ecologia-en-el-proyecto.md` |
| B, por fuera | 4 y la base científica de 3 | `juegos-de-referencia.md`, `base-cientifica-de-la-ecologia.md` |
| C, síntesis (después de que el usuario lea A y B) | 3, 5, 6, 8, 9 y preguntas | `auditoria-de-simulacion-ecologica.md`, `oportunidades-de-diseno.md`, `rejugabilidad.md`, `direccion-de-diseno-propuesta.md`, `hoja-de-ruta-de-diseno.md`, `preguntas-abiertas.md`, `resumen-ejecutivo.md` |

## Reglas
- Todo en español, cabecera YAML y `estado: borrador`. Nombres sin tildes ni eñes, sin prefijos numéricos.
- Solo se escribe en esta carpeta. No se tocan la visión, documentos aprobados, ADR, historias, código ni datos. Nada se convierte en ADR, épica ni historia sin aprobación del usuario.
- Etiquetas del encargo: [FACT], [PROJECT], [ANALYSIS], [HYPOTHESIS], [PROPOSAL], [UNKNOWN].
- Cada afirmación sobre el proyecto cita su archivo; cada una sobre otro juego o sobre ciencia, su fuente (URL, título, autor, fecha, fecha de consulta). Lo que no se encuentre se dice.
- Las búsquedas en internet no llevan textos del proyecto ni datos personales.
- Una funcionalidad no está terminada porque exista una clase: se mira si el jugador puede usarla en el juego.
- La pregunta central: qué decisiones interesantes toma el jugador durante 50 horas y por qué quiere seguir tomándolas.
