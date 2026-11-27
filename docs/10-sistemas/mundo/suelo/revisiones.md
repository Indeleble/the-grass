---
titulo: Revisiones — Suelo
sistema: mundo/suelo
estado: borrador
fecha: 2026-11-27
relacionados:
  - docs/10-sistemas/mundo/suelo/especificacion.md
  - docs/10-sistemas/mundo/suelo/pruebas.md
---

# Revisiones — Suelo

## Redacción inicial — 2026-11-27 (sesión en paralelo «suelo»)

Primera versión de la especificación y de `pruebas.md`, en borrador, con 13 `[PREGUNTA]` abiertas. Todavía no hay `/design-review` independiente: se hace en una sesión nueva.

Se redactó en un solo paso, a petición del usuario («en borrador y con [PREGUNTA] para lo que no esté decidido»), y no sección a sección con aprobación como describe la skill `/design-system`. Por eso las decisiones de diseño son propuestas del autor, no elecciones del usuario, y están en las preguntas abiertas.

### Contexto respetado (no se reabrió)
- Hidrología (aprobada): la humedad la fija hidrología y suelo la lee. Suelo adopta con los mismos valores las propiedades hidráulicas por sustrato que hidrología tenía como provisionales.
- Vegetación publica cobertura y aporte de materia orgánica; suelo y clima solo leen la cobertura (ciclo 3). La lectura lleva un día de retraso.
- Generación da el catálogo de sustratos con `tipo`; suelo usa la marca de suelo de la columna y no el nombre.
- R-05: materia orgánica y pH, además de la humedad; humedad y evapotranspiración por paso diario (fase 3).
- Principios del usuario: el agua no es una entidad, la única limitación es la física, el mundo puede sorprender, sin avisos de lo que podría pasar (la regla 13 prohíbe los avisos de suelo).

### Revisión de pilares (autorrevisión del autor): CONCERNS
- **Pilar 1** (`Reglas 7, 11`; `F3`): sirve (estado local, sin indicador global; la vegetación y el desnudo cambian el suelo). Preocupación: el ejemplo del pilar «talar la ladera aumenta la erosión justo debajo» no tiene soporte en el MVP porque hidrología no erosiona; solo se cubre el empobrecimiento por mineralización (pregunta 4).
- **Pilar 2** (`Reglas 8, 13`): sirve; el jugador pone causas (plantar, cubrir, enmendar); no hay acción «fertilizar el mapa». Las enmiendas las aplican los colonos y su política es de zonas y agricultura.
- **Pilar 3** (`Reglas 8, 9; F4`): sirve; la materia orgánica total se conserva al mover tierra, y lo no aplicado de una enmienda no se consume. Preocupación menor: la mineralización «pierde» materia orgánica sin destino visible; se acepta porque su consecuencia es la salud y el rendimiento (pregunta 11 para calibrar).
- **Principio transversal** (`Requisitos visuales`): el suelo se lee en el tono y la textura; no hay avisos. La señal sin color es la textura.
- **Anti-pilares:** sin indicadores globales (la salud es por sitio; la zona es una consulta, D3); la tecnología no cierra el balance de suelo (D34): una enmienda sube la materia orgánica con un tope y la salud con tope, y el exceso de ceniza la baja.

### Cobertura de borradores
Propuesta de estado para `trazabilidad-borradores.md` (el índice lo actualiza la sesión principal):

| Borrador | Sección | Estado propuesto | Detalle |
|---|---|---|---|
| agriculture.md | Gestión del Suelo | parcial | Enmiendas: incluido (regla 8, F4, fichas; los números de «salud» se convirtieron a materia orgánica). Rotación, monocultivo y barbecho: aplazado a `agricultura/cultivos` (publican su aporte, regla 7) |
| agriculture.md | Ganadería Regenerativa | aplazado | Estiércol como enmienda: incluido (fichas). Compactación por pastoreo, −3 y +3–5 de salud, y la humedad que baja: aplazado a `agricultura/ganaderia` (regla 12; pregunta 3) |
| ecology.md | 3. Humedad del Suelo (0–100) | incluido | Dato de hidrología que suelo lee y publica (reglas 7 y 11). Los tramos y sus efectos son de vegetación y cultivos (aplazado) |
| ecology.md | 4. Salud del Suelo (0–100) | incluido | F2 (derivada de materia orgánica y pH). Los tramos de efecto en rendimiento y reforestación: aplazado a cultivos y vegetación. Los factores que dañan y recuperan: por el aporte de F3 y las enmiendas (calibración, pregunta 11) |
| ecology.md | Plantas Especiales: Fijadoras de Nitrógeno | aplazado | Actúan por un aporte mayor de materia orgánica de vegetación (pregunta 2); la especie es de vegetación |
| ecology.md | Compostaje | parcial | Fichas de compost, humus, estiércol y ceniza: incluido (F4). El proceso y la vermicultura: `produccion/procesos-y-subproductos` |
| water.md | Agua → Humedad → Bioma → Vegetación | parcial | Humedad: incluido. Bioma: aplazado (pregunta 13); viabilidad: vegetación |
| water.md | Efectos sobre la Ecología | aplazado | Los efectos sobre infiltración y evaporación son de hidrología (aprobada) y vegetación; sin cambio en suelo (regla 11) |
| zone-system.md | Ejemplo de red: del serrín al compost | parcial | La aplicación del compost al campo: incluido (regla 8); el resto de la red: procesos |
| zone-system.md | Ciclos ecológicos | aplazado | Compost y humus como recursos: procesos; suelo define su efecto |
| lore.md | 6.2. Procesos fundamentales | parcial | Suelo: composición (sustrato), materia orgánica, fertilidad (salud), humedad y retención (hidráulica): incluido. Erosión y compactación: aplazado (regla 12). Actividad biológica: aplazada |
| lore.md | 12.3. Criterios de aceptación del diseño ecológico | pendiente | Se comprueban con el soak al implementar (CA-11) |

Ningún punto de los borradores asignados se omite en silencio.

### Propagaciones propuestas (para la sesión principal; no se editó nada aprobado)
- `agua/hidrologia` (aprobada): sus propiedades «provisional, de suelo» pasan a «de suelo»; `humedad_campo_pct` pasa a ser por sustrato (o se queda global; pregunta 12).
- `produccion/recursos-y-materiales` (aprobada): su «atributo `suelo`» pasa a dos atributos continuos, `mo_pct` y `ph`, con el rango de suelo (pregunta 5); añade la etiqueta `enmienda` a `ceniza`.
- `mundo/terraformacion` (aprobada): su regla 6 cita «propiedades que define suelo»; ahora son `mo_pct` y `ph`.
- `mundo/clima` (aprobada): su Dependencias da a suelo como consumidor fuerte de temperatura, viento y humedad locales; el MVP de suelo no lee nada de clima (pregunta 8).
- `partida/tiempo` (aprobado): declarar el orden hidrología → suelo → vegetación en la fase 3 (pregunta 9).
- `docs/10-sistemas/mundo/suelo/README.md`, `mapa-de-sistemas.md`, `trazabilidad-borradores.md`, `requisitos-tecnicos.md` y los índices de `docs/`: los regenera la sesión principal.
