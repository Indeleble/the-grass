---
titulo: Impacto del cambio — el sentido del agua en las acequias
sistema: agua/obras-hidraulicas
estado: borrador
fecha: 2026-12-31
relacionados:
  - production/informes/sentido-del-agua-2026-12-31.md
  - production/epics/obras-hidraulicas.md
  - docs/10-sistemas/agua/obras-hidraulicas/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
---

# Impacto del cambio de diseño

Sesión `r1240-sentido` (admin, sin subagentes: la revisión de `technical-director` queda **NOT ASSESSED**). El usuario aprobó el 2026-12-31 los cambios de `sentido-del-agua-2026-12-31.md`, con las preguntas 1 y 2 en A. No se ha compilado nada.

## Aplicado

| Documento | Qué cambia |
|---|---|
| Obras hidráulicas | Reglas 3, 6 y 8; F1; casos 1, 20 y 21; la descripción inicial |
| `pruebas.md` de obras | CA-04, CA-20, CA-38, CA-56 y CA-62; nuevos CA-69 (A→B igual que B→A), CA-70 (dos balsas) y CA-71 (río a campo más alto) |
| Extensión de trazado | Reglas 28, 32, 35 y 36; tabla de causas; E2; casos límite; requisitos visuales; pregunta 3 cerrada |
| `pruebas-extension.md` | CE-16, CE-17, CE-18, CE-26, CE-40, CE-92 y CE-102; CE-20 retirado; nuevos CE-103 (a nivel) y CE-104 (continuar una construida) |
| Cámara y controles | Regla 19; CA-53d y CA-60 |
| ADR-0020 | Nota posterior en D2 |
| Historias | Nuevas 015g, 015h y 015i; 015e reescrita; 016 y 015 al día; tabla de la épica |

**No estaba en el informe y se ha cambiado porque decía lo contrario:** E2, caso 21, CE-92, la nota de la regla 32 sobre la solera y el agua de arranque, y el ejemplo de F1. CE-16 y CE-17 usaban además valores anteriores al 2026-12-29 (hondo 0,3, pendiente 0,003 y tope 1,2 m): llevan los de hoy.

Las cifras de CA-56, CA-69 a CA-71 y CE-103 y CE-104 las ha redactado esta sesión. Los 2 cm de CA-70 salen del vaivén medido de ±7 mm.

## Contraste con lo aplicado hoy (pared, compuerta y muros)

| Qué | Resultado |
|---|---|
| Pared con el lado alto | Encaja: el fondo parte de la punta alta y solo baja con la pendiente |
| Pared con «a nivel» | **Choca**: S1 |
| Compuerta de borde y media | Encaja, con «aguas arriba» definido como el lado con el agua más alta |
| Paso por muros y correr por encima | Encaja: dependen de la cota del fondo, no del sentido |
| Excepción de la 015e | Encaja, dicha con el punto compartido |

## Decisiones que hacen falta

| Id | Qué choca | Recomendada |
|---|---|---|
| S1 | «A nivel» baja el fondo hasta debajo de la hondonada más honda. Con pared, la acequia debería cruzarla en alto: con el texto aprobado, la pared no serviría de nada | Con pared, «a nivel» toma la más baja de las **dos puntas** y la pared salva lo de en medio. Se decide antes de AR6; hoy no bloquea nada. **Resuelta** el 2026-12-31 con la recomendada: `impacto-2026-12-31-quitar-compuerta-y-nivel-con-pared.md` |
| S2 | Continuar una acequia **del mismo plano** no está decidido: el resultado cambia según se confirme antes o después | Que valga igual que con una construida (015i) |
| S3 | Si la nueva es más honda que la vieja y se unen por el lado bajo de la nueva, no se pueden igualar: el fondo tendría que subir | Dejar el escalón (aplicado en la 015i) |

Las demás decisiones menores están aplicadas con la recomendada en las fichas 015h y 015i.

## Para la principal
- **031:** el informe le añadía las dos balsas (CA-70). No tocada: la tiene otra sesión.
- **016:** contada de nuevo, son al menos 7 archivos: hay que partirla antes de darla por `Lista`.
- **015g:** toca `BuildDitchHandler.cs`, que tiene reclamado `r1238-031-032`; espera a que se integre.
- **Alcance:** la épica suma tres historias más. El `/scope-check` que pide su texto sigue pendiente.

## Sin efecto
- `data/`, código, guardado y hash: nada cambia hoy.
- Investigación, `revisiones*.md` y el texto original de los ADR: son registro y no se tocan.

Verdict: **COMPLETE**, con S1 a S3 por confirmar.
