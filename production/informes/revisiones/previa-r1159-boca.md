# Revisión previa: r1159-boca (obras 037, la boca en F1 y en la gemela)

Sesión r1162-revisar-boca, independiente y de solo lectura, 2026-12-30. Diff `main...sesion/r1159-boca`, commit `8002c9504`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-30, commit `913c459bd`; los arreglos son solo tests y fichas): los 2 hallazgos están cerrados y `comprobar-antes-de-revisar.ps1` da 0 avisos. Queda una línea de test de más de 120 caracteres, que se parte al integrar. Lo que sigue es la primera revisión.

Serios 0 · medios 1 · menores 1. La deuda solucionable son esos mismos dos hallazgos. **El código de producción está bien:** los dos arreglos son de tests, comentarios y ficha.

## El llenado en seco: qué es y qué se hace
**El desborde es un defecto real del planificador de subpasos, no de la boca, y no se puede solucionar en esta rama.** Lo que sí se arregla aquí es la medida y su explicación (hallazgo 1).

Sonda temporal con el montaje de la rama (60 s, resumen de 8 pasos atrás, 50 caras, zanja a ras de suelo, 30 min). «Zanja llena» son los subpasos que daría la mitigación del ADR-0020:

| Ancho × hondo | Cara | Hoy: Courant / litros fuera | Zanja llena | 316 subpasos | 400 |
|---|---|---|---|---|---|
| 1 × 0,9 | 2 m | 1,12 / 366 | igual (158) | 0,57 / 44 | sin medir |
| 1 × 0,9 | 1,41 m (45°) | 1,59 / 412 | 1,38 / 353 (187) | 0,81 / 87 | 0,64 / 32 |
| 1 × 0,9 | 1 m (mínimo) | 2,17 / **11.460** | 1,38 / 197 (263) | 1,15 / 135 | 0,90 / 76 |
| 0,5 × 0,5 | 2 m | 0,84 / 49 | igual (158) | 0,42 / 4 | sin medir |
| 0,5 × 0,5 | 1,41 m | 1,20 / 88 | 1,02 / 58 (187) | 0,60 / 5 | 0,47 / 4 |
| 0,5 × 0,5 | 1 m | 1,74 / 112 | 1,02 / 41 (263) | 0,85 / 23 | 0,67 / 8 |

- **Con caras de 2 m no es el retardo.** Forzar 158 subpasos, los de la zanja llena, da los mismos 366 L. Es la velocidad del agua al entrar, que el planificador no cuenta (ADR-0020, nota del 2026-12-04: «no lleva la velocidad ni ve la edición»).
- **Con caras cortas se suma el retardo.** Durante 8 pasos el resumen aún no trae la zanja y no se cuenta la cara corta. En el caso de 1 m sale agua en cada uno de esos pasos (573 L en el primero, 11.460 en el octavo) y después para. Es un extremo: las 50 caras de 1 m. El de 45° es normal.
- **Por qué no en la rama:** el arreglo toca D4 del ADR-0020 (aprobado) y sube los subpasos de todo el mapa. Hoy no afecta a nadie: ninguna partida puede tener bocas hasta la 040.
- **La aceptación del ADR no basta como destino:** su riesgo habla de llegar un 20 % tarde, no de agua fuera.

## Hallazgos

### 1. Medio: la medida del llenado en seco se queda corta y da una causa que no es
- **Ficha**, «Medidas» y su `[PREGUNTA]`: acepta 366 L como dato de OH12 sin haber medido caras cortas. El usuario decidiría sin saber que a 45° son 412 L y que con caras de 1 m llegan a 11,5 m³.
- **`ChannelMouthTests.cs`**, comentario de `ADryDitchFilledFromItsMouth_IsMeasured`: lo explica por el retardo y dice que está aceptado en el ADR.
- **`ChannelNarrowTests.cs:102` y `:114`**, textos de `Skip`: «Far milder with a real mouth» no siempre es verdad. Una acequia de 0,2 × 1 que sale de un hueco de 0,5 m con 5 cm de agua da Courant 2,44 (0 L fuera).

**Arreglo:** que `MouthRig` admita el largo de cara (fila, planificador y `Watch`) y añadir los casos de 1,41 y 1 m; corregir los tres textos; en la ficha, poner la tabla y la causa, y cambiar «aceptado, sin mitigación» por el destino de abajo.

### 2. Menor: ningún test tiene una acequia más honda que el hueco
`MouthRig` y `DitchBedTests` usan siempre un hueco de 1 m, así que la fila de la boca siempre es negativa. El ADR-0020 (nota del 2026-12-29) y la 044 citan el otro caso: hueco de 0,5 m y acequia de 0,6, con fila positiva. Es lo normal en un cauce poco hondo.

Lo he medido y **funciona**: balance exacto, ninguna celda negativa y 0 L fuera.

| Ancho × hondo | Agua en el hueco de 0,5 m | Pendiente | Courant |
|---|---|---|---|
| 0,5 × 0,6 | 5 cm | 0 | 1,32 |
| 1 × 1 | 5 cm | 0 / 0,003 | 1,08 / 1,70 |
| 1 × 1 | 50 cm | 0 | 1,06 |
| 0,2 × 1 | 5 cm | 0 | 2,44 |

**Arreglo:** un caso de F1 (primera fila +1.000 con hueco de 0,5 y hondo 0,6) y uno con agua en `ChannelMouthTests`.

## Comprobado
- **Sin bocas no cambia nada:** el tope de caída solo actúa con fila negativa y el fondo nuevo solo difiere en ese caso. No he repetido el hash con río; me apoyo en esto y en el `53c88b320adbd892` de la ficha.
- **F1, fondo, caída y remanso** cumplen CA-49, CA-51 y CA-54, y salen solo de las cotas. La tierra y el tope se miden desde la orilla.
- **Caudal en régimen:** 3,999 L/s con los subpasos del planificador y también con 32 por paso de 2 s (8 veces más). La 049 no mueve este criterio.
- **TDD:** `ea0d5fd58` (test, con la firma provisional) va antes que `44d8f6333`; los fallos iniciales son aserciones.
- **Filtro:** premisas, `comprobar-historia`, `validar-docs` y `dotnet format` limpios. Deuda: 0 EXACTA; 3 CARPETA, sin disparador cumplido.
- **Tests en Release** de canal, zanja, boca y registros de GPU, lentos incluidos: 213 pasan (9 eran sondas mías), 5 omitidos (los conocidos), 0 fallan.
- **No pasado:** la solución entera, SimCli y las lentas de otras carpetas.

## Queda apuntado (no se puede solucionar en la rama)
- **Subpasos al abrir una boca.** Destino: historia nueva, antes de la 040, que decide el usuario. Recomendada: contar la zanja y la cara corta desde el paso de la edición (11.460 → 197 L) y medir un margen por velocidad solo durante esos pasos. Criterio propuesto: caras de 1,41 y 1 m, con un tope de litros fuera.
- **La cara de la boca con fila negativa no cuenta paredes** (`SurfaceFlux.ChannelFlow`), aunque del lado de tierra las tiene. Es una cara por boca y el caudal queda a +3 % de la curva: no es hallazgo.

## Para la principal
- La 049 y J6 dicen que la 049 va antes que la 037, y la 037 se ha hecho sin ella. No bloquea (J6 es medio y el caudal no cambia), pero hay que corregir ese orden.
- 038: sus casos del arnés también usan solo un hueco de 1 m; conviene añadir el de fila positiva.
