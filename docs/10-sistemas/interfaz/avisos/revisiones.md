---
titulo: Revisiones — Avisos
sistema: interfaz/avisos
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/10-sistemas/interfaz/avisos/especificacion.md
  - docs/10-sistemas/interfaz/avisos/pruebas.md
---

# Revisiones — Avisos

## Cambios sin revisión — 2026-11-26 (respuestas del usuario)
Sesión avisos-d1. Aplica las respuestas del usuario del 2026-11-26 a las 10 preguntas abiertas de la redacción (decisiones cerradas). No hay revisión de diseño todavía y no cambia el estado del documento.
- Pregunta 1 (opción b): solo es crítico, y solo pausa, el `camino_cortado` de un vado o una pasarela que deja colonos aislados. Reglas 6 y 21, Casos límite. Pruebas: CA-07 sin diferir.
- Pregunta 2 (opción a): `destino_inalcanzable` informativo. Regla 6. Pruebas: CA-08 lo incluye.
- Pregunta 3 (opción b): `inundacion` crítica solo si cubre algo de la colonia (camino, obra, acopio o colono). Reglas 6 y 21, Casos límite. Pruebas: CA-66 sin diferir, CA-66c nuevo.
- Pregunta 4 (cambio del usuario): un cauce cortado no se avisa nunca (el cauce no es una entidad; cortarlo puede ser una presa o el agua que se acumula al principio). Se quita `cauce_cortado` del catálogo. Las inundaciones se avisan como mucho una vez por estación: la que comparte algún sitio con otra ya avisada esa estación no se avisa; la lista se borra al cambiar de estación. Reglas 1, 6 y 13, Cadencias, Interacción, Casos límite, Dependencias, Requisitos visuales, Referencias cruzadas, Pendiente de arquitectura. Pruebas: CA-04 ampliado, CA-67 reescrito (sin aviso), CA-66a y CA-66b nuevos.
- Pregunta 5 (cambio del usuario): la isla que crea un Cortado no lleva contorno ni iconos «atrapado»; solo la señal de Cortado. Fantasía del jugador (momento de prueba), reglas 6 y 14, Casos límite. Pruebas: CA-55 reescrito y sin diferir.
- Pregunta 6 (opción a): Mayús+Tab es siempre «siguiente aviso de la colonia», también con herramienta; no cambia nada aprobado. Regla 17. Pruebas: CA-43a nuevo.
- Pregunta 7 (opción a): el historial (últimos 200) y la lista se guardan con la partida. Regla 20, Interacción, Casos límite, Dependencias, Parámetros, Pendiente de arquitectura (queda el formato, los Resueltos en espera y las inundaciones avisadas de la estación). Pruebas: CA-13a nuevo (diferido: `partida/guardado`).
- Pregunta 8 (opción a): un aviso crítico activo se puede descartar; pasa al historial, la marca sigue y no vuelve a la lista si reaparece dentro de su histéresis. Regla 18, Estados, Casos límite. Pruebas: CA-30 y CA-31 reescritos, CA-31 sin diferir.
- Pregunta 9 (opción a): los efectos seguros del plan se quedan en el plano de herramientas; no dan aviso de la colonia. Visión general, Interacción, Casos límite. Pruebas: CA-67a nuevo.
- Pregunta 10 (opción a): un mod puede declarar avisos críticos con la misma validación (señal en el mundo e histéresis). Regla 3, Pendiente de arquitectura. Pruebas: CA-01a nuevo.
- Preguntas abiertas: las diez quedan cerradas con la decisión y la fecha; no queda ninguna `[PREGUNTA]`.

Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/avisos/especificacion.md: 863597b4d12d34d9867bed3e13e50128a0d292e0
- docs/10-sistemas/interfaz/avisos/pruebas.md: a041915c0c1518b46c975fcccd06e9a3780b5347

## Cambios sin revisión — 2026-11-26 (decisiones del usuario sobre los puntos de interpretación de avisos-d1)
Sesión avisos-d2. Aplica dos decisiones cerradas del usuario sobre los puntos que dejó avisos-d1. No hay revisión de diseño y no cambia el estado del documento.
- **Cortado que no aislaba y aísla más tarde.** La isla del agua que publica caminos cuando un colono queda aislado más tarde, mientras el tramo sigue Cortado, se trata como la isla que crea un Cortado: sin contorno ni iconos «atrapado», solo la señal de Cortado. Criterio: isla del agua con algún tramo Cortado en su borde. El aviso `isla` sigue crítico y pausa por su cuenta; su punto de vista es el centro de ese tramo (el de menor identificador si hay varios). La isla del agua sin tramo Cortado sigue con contorno e iconos. Regla 6 (fila `isla`: punto de vista y señal), regla 14 (reescrita en dos puntos), regla 21 (tercer punto, desdoblado), Requisitos visuales («Lo que necesita la vista»), Casos límite (reescrito el del Cortado que aísla más tarde; nuevos: varios tramos Cortados, isla del agua sin Cortado), Preguntas abiertas (nota en la 5). Pruebas: CA-50 acotado, CA-50a, CA-55a y CA-55b nuevos.
- **Inundación que pasa a cubrir algo de la colonia.** Una inundación avisada esa estación (o activa) que solo cubría terreno y pasa a cubrir un camino, una obra, un acopio o un colono se vuelve a avisar como crítica, una sola vez por inundación y estación. Se define la identidad: registro de inundaciones avisadas de la estación, cada una con la unión de sus sitios y la marca «avisada con colonia»; «la misma» si comparte algún sitio con la unión; las que se unen se funden (unión y marca). El aviso informativo anterior termina con «pasó a crítico» y lo sustituye el crítico. Regla 6 (fila `inundacion`: cadencia, identidad y gravedad fijada en la aparición), regla 8 (excepción), regla 13 (punto de la inundación reescrito), regla 21 (tercer punto), Estados (fila nueva), Cadencias, Casos límite (reescritos los dos de la inundación; nuevos: deja de cubrir y vuelve, fusión, agua sobre terreno vacío, crítica que deja de cubrir), Pendiente de arquitectura (identidad y guardado del registro), Preguntas abiertas (nota en la 3). Pruebas: CA-66a y CA-66c reescritos; CA-66d a CA-66j nuevos (CA-66i diferido: `partida/guardado`).
- Interpretaciones propias, para que las confirme el usuario: la gravedad de una `inundacion` se fija en su aparición (la crítica que deja de cubrir algo de la colonia sigue crítica hasta su fin); el aviso informativo anterior pasa al historial con «pasó a crítico» en vez de convivir con el crítico; la isla del agua cuyo tramo Cortado vuelve a Construido pero sigue siendo isla por otro borde pasa a llevar contorno e iconos desde ese paso.

Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/avisos/especificacion.md: 31b7907a7a787f1f01b29555d4c1a010cb10a80e
- docs/10-sistemas/interfaz/avisos/pruebas.md: f04cd662e0a6875f5397cbffde83cf5109e9b2fc
