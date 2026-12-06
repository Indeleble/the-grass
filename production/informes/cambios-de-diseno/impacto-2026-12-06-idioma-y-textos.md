# Impacto del cambio de diseño: idioma y textos

Origen: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (subsistema nuevo, aprobado el 2026-12-06). Entrada de `/propagate-design-change`: `<especificación>`. Decisión del usuario: «Propaga lo que se pueda» (2026-12-06). Aplicado por una sesión admin (`0e9c769`).

## Resumen del cambio
Subsistema nuevo de Presentación: elección de idioma, texto que falta, estilo de inglés (británico) y español (neutro, tuteo), concordancia con colonos por sexo, formato de números, fecha y hora, glosario del jugador y margen de +40 % de texto. La mecánica es de ADR-0027.

## Revisados
Denominador: 36 especificaciones aprobadas, 3 afectadas por referencia directa; 23 ADR (ADR-0027 con nota); 1 registro TR.

### Aplicado (🔴 → hecho)
| Documento | Cambio |
|---|---|
| `partida/opciones-y-mods` (especificación y pruebas) | Fila Idioma en Juego (regla 27), «Restablecer» (regla 5), marca de advertencia de textos en el gestor de mods (regla 22), dependencias y referencias; CA-68 y CA-69 remiten a CA-01, CA-32, CA-09 y CA-10 de idioma-y-textos |
| `interfaz/avisos` | Textos por clave en el idioma activo, historial recompuesto al cambiar de idioma, plantilla de grupo sin concordancia; dependencias y referencias |
| `partida/tiempo` | Dependencia débil: idioma-y-textos formatea fecha y hora y traduce estaciones |
| `adr-0027-traduccion.md` | Nota posterior del 2026-12-06 con el resultado del spike del motor |

### ⚠️ Pendiente
- **Especificación del ux-designer** de la fila del selector y de la marca de advertencia (`docs/10-sistemas/interfaz/`), antes de las historias de interfaz.
- **`partida/guardado`**: no se propaga (el idioma es un ajuste del jugador, no de la partida).
- **Registro TR:** sin entradas nuevas necesarias (TR-idioma-002 a 005 ya cubren).
- **Medición de la librería ICU** (`spike-icu-messageformat`, en curso): puede añadir una segunda nota a ADR-0027.

### ✅ Sigue valiendo
`colonos/ciclo-de-vida` (ya nombraba este subsistema), `panel-del-colono` (ya muestra el sexo), `ciclo-de-luz`, `camara-y-controles`, `herramientas-de-trazado` y `capas-de-informacion` (sus textos ya eran traducibles).

## Revisión técnica
No se lanzó `technical-director` (ahorro de tokens): el único ADR afectado, ADR-0027, solo recibe una nota que remite al spike.
